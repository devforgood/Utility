using System.Diagnostics;
using System.Security;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Platform.Windows.Storage;

public sealed class WindowsDirectoryScanner : IDirectoryScanner
{
    private const int MaxStoredIssues = 1_000;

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

        var stopwatch = Stopwatch.StartNew();
        var pendingDirectories = new Stack<string>();
        var extensionTotals = new Dictionary<string, (long Count, long Bytes)>(
            StringComparer.OrdinalIgnoreCase);
        var issues = new List<ScanIssue>();
        long filesScanned = 0;
        long directoriesScanned = 0;
        long totalBytes = 0;
        long errorCount = 0;

        pendingDirectories.Push(fullRootPath);

        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDirectory = pendingDirectories.Pop();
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
                            pendingDirectories.Push(entryPath);
                            continue;
                        }

                        var fileInfo = new FileInfo(entryPath);
                        var fileLength = fileInfo.Length;
                        filesScanned++;
                        totalBytes += fileLength;

                        var extension = fileInfo.Extension;
                        if (string.IsNullOrWhiteSpace(extension))
                            extension = "(no extension)";

                        var current = extensionTotals.GetValueOrDefault(extension);
                        extensionTotals[extension] = (current.Count + 1, current.Bytes + fileLength);
                    }
                    catch (Exception exception) when (IsRecoverable(exception))
                    {
                        RecordIssue(entryPath, exception, issues, ref errorCount);
                    }
                }
            }
            catch (Exception exception) when (IsRecoverable(exception))
            {
                RecordIssue(currentDirectory, exception, issues, ref errorCount);
            }

            progress?.Report(new ScanProgress(
                currentDirectory, filesScanned, directoriesScanned, totalBytes, errorCount));
        }

        stopwatch.Stop();
        var fileTypes = extensionTotals
            .Select(pair => new FileTypeSummary(pair.Key, pair.Value.Count, pair.Value.Bytes))
            .OrderByDescending(item => item.TotalBytes)
            .ToArray();

        return new DirectoryScanResult(
            fullRootPath, filesScanned, directoriesScanned, totalBytes,
            fileTypes, issues, errorCount, stopwatch.Elapsed);
    }

    private static bool IsRecoverable(Exception exception) =>
        exception is UnauthorizedAccessException or IOException or SecurityException;

    private static void RecordIssue(
        string path,
        Exception exception,
        List<ScanIssue> issues,
        ref long errorCount)
    {
        errorCount++;
        if (issues.Count < MaxStoredIssues)
            issues.Add(new ScanIssue(path, exception.Message));
    }
}
