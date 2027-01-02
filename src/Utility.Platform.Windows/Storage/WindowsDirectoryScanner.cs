using System.Diagnostics;
using System.Security;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Platform.Windows.Storage;

public sealed class WindowsDirectoryScanner : IDirectoryScanner
{
    private const int MaxStoredIssues = 1_000;
    private const int MaxLargestFiles = 100;

    public Task<DirectoryScanResult> ScanAsync(
        string rootPath,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        return Task.Run(() => Scan(rootPath, progress, cancellationToken), cancellationToken);
    }

    private static DirectoryScanResult Scan(
        string rootPath,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var fullRootPath = Path.GetFullPath(rootPath);
        if (!Directory.Exists(fullRootPath))
            throw new DirectoryNotFoundException($"Directory not found: {fullRootPath}");

        // Reparse points are excluded from traversal. Apply the same rule to the
        // selected root so a symbolic link or junction cannot bypass that policy.
        var rootAttributes = File.GetAttributes(fullRootPath);
        if ((rootAttributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException($"Cannot scan a reparse-point root directory: {fullRootPath}");

        var stopwatch = Stopwatch.StartNew();
        var pendingDirectories = new Stack<string>();
        var directoryNodes = new Dictionary<string, DirectoryNode>(StringComparer.OrdinalIgnoreCase);
        var extensionTotals = new Dictionary<string, (long Count, long Bytes)>(
            StringComparer.OrdinalIgnoreCase);
        var largestFiles = new PriorityQueue<LargeFileSummary, long>();
        var issues = new List<ScanIssue>();
        directoryNodes.Add(fullRootPath, new DirectoryNode(fullRootPath, null));

        long filesScanned = 0;
        long directoriesScanned = 0;
        long totalBytes = 0;
        long errorCount = 0;
        pendingDirectories.Push(fullRootPath);

        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDirectory = pendingDirectories.Pop();
            var currentNode = directoryNodes[currentDirectory];
            directoriesScanned++;

            try
            {
                foreach (var entryPath in Directory.EnumerateFileSystemEntries(currentDirectory))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var attributes = File.GetAttributes(entryPath);
                        if ((attributes & FileAttributes.ReparsePoint) != 0)
                            continue;

                        if ((attributes & FileAttributes.Directory) != 0)
                        {
                            var childNode = new DirectoryNode(entryPath, currentDirectory);
                            if (directoryNodes.TryAdd(entryPath, childNode))
                            {
                                currentNode.SubdirectoryCount++;
                                pendingDirectories.Push(entryPath);
                            }
                            continue;
                        }

                        var fileInfo = new FileInfo(entryPath);
                        var fileLength = fileInfo.Length;
                        filesScanned++;
                        totalBytes += fileLength;
                        currentNode.DirectBytes += fileLength;
                        currentNode.FileCount++;

                        var extension = fileInfo.Extension;
                        if (string.IsNullOrWhiteSpace(extension))
                            extension = "(no extension)";

                        var current = extensionTotals.GetValueOrDefault(extension);
                        extensionTotals[extension] = (current.Count + 1, current.Bytes + fileLength);

                        var largeFile = new LargeFileSummary(
                            entryPath, fileInfo.Name, fileLength, extension);
                        if (largestFiles.Count < MaxLargestFiles)
                            largestFiles.Enqueue(largeFile, fileLength);
                        else if (largestFiles.TryPeek(out _, out var smallestSize) &&
                                 fileLength > smallestSize)
                        {
                            largestFiles.Dequeue();
                            largestFiles.Enqueue(largeFile, fileLength);
                        }
                    }
                    catch (Exception exception) when (IsRecoverable(exception))
                    {
                        RecordIssue(entryPath, exception, issues, ref errorCount);
                    }
                }
            }
            catch (Exception exception) when (IsRecoverable(exception))
            {
                // Enumeration can fail after yielding some entries. Keep the
                // entries already observed and record the directory-level failure.
                RecordIssue(currentDirectory, exception, issues, ref errorCount);
            }

            progress?.Report(new ScanProgress(
                currentDirectory, filesScanned, directoriesScanned, totalBytes, errorCount));
        }

        foreach (var node in directoryNodes.Values)
            node.TotalBytes = node.DirectBytes;

        foreach (var node in directoryNodes.Values
                     .OrderByDescending(node => GetDepth(node.Path, fullRootPath)))
        {
            if (node.ParentPath is not null &&
                directoryNodes.TryGetValue(node.ParentPath, out var parent))
            {
                parent.TotalBytes += node.TotalBytes;
                parent.FileCount += node.FileCount;
                parent.SubdirectoryCount += node.SubdirectoryCount;
            }
        }

        stopwatch.Stop();
        var fileTypes = extensionTotals
            .Select(pair => new FileTypeSummary(pair.Key, pair.Value.Count, pair.Value.Bytes))
            .OrderByDescending(item => item.TotalBytes)
            .ToArray();

        var directories = directoryNodes.Values
            .Select(node => new DirectoryUsageSummary(
                node.Path,
                node.ParentPath is null
                    ? Path.GetFileName(node.Path.TrimEnd(Path.DirectorySeparatorChar))
                    : Path.GetFileName(node.Path),
                node.ParentPath,
                node.DirectBytes,
                node.TotalBytes,
                node.FileCount,
                node.SubdirectoryCount))
            .OrderByDescending(node => node.TotalBytes)
            .ToArray();

        var topFiles = largestFiles.UnorderedItems
            .Select(item => item.Element)
            .OrderByDescending(file => file.SizeBytes)
            .ToArray();

        return new DirectoryScanResult(
            fullRootPath, filesScanned, directoriesScanned, totalBytes,
            fileTypes, directories, topFiles, issues, errorCount, stopwatch.Elapsed);
    }

    private static int GetDepth(string path, string rootPath)
    {
        if (string.Equals(path, rootPath, StringComparison.OrdinalIgnoreCase))
            return 0;

        var relative = Path.GetRelativePath(rootPath, path);
        return relative.Count(character => character == Path.DirectorySeparatorChar) + 1;
    }

    private static bool IsRecoverable(Exception exception) =>
        exception is UnauthorizedAccessException or IOException or SecurityException;

    private static ScanIssueKind ClassifyIssue(Exception exception) => exception switch
    {
        UnauthorizedAccessException => ScanIssueKind.AccessDenied,
        FileNotFoundException or DirectoryNotFoundException => ScanIssueKind.NotFound,
        SecurityException => ScanIssueKind.Security,
        IOException => ScanIssueKind.Io,
        _ => ScanIssueKind.Other
    };

    private static void RecordIssue(
        string path,
        Exception exception,
        List<ScanIssue> issues,
        ref long errorCount)
    {
        errorCount++;
        if (issues.Count < MaxStoredIssues)
            issues.Add(new ScanIssue(path, exception.Message, ClassifyIssue(exception)));
    }

    private sealed class DirectoryNode(string path, string? parentPath)
    {
        public string Path { get; } = path;
        public string? ParentPath { get; } = parentPath;
        public long DirectBytes { get; set; }
        public long TotalBytes { get; set; }
        public long FileCount { get; set; }
        public long SubdirectoryCount { get; set; }
    }
}
