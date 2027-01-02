using System.Diagnostics;
using System.Security.Cryptography;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Platform.Windows.Storage;

public sealed class WindowsDuplicateFileFinder : IDuplicateFileFinder
{
    public async Task<DuplicateScanResult> FindDuplicatesAsync(
        string rootPath,
        IProgress<DuplicateScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        var stopwatch = Stopwatch.StartNew();
        var fullRoot = Path.GetFullPath(rootPath);
        if (!Directory.Exists(fullRoot))
            throw new DirectoryNotFoundException($"Directory not found: {fullRoot}");

        var filesBySize = new Dictionary<long, List<string>>();
        var pending = new Stack<string>();
        pending.Push(fullRoot);
        var discovered = 0;
        var potentialCandidates = 0;
        var errors = 0;

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var directoryPath = pending.Pop();
            try
            {
                var directory = new DirectoryInfo(directoryPath);
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                    continue;

                foreach (var childPath in directory.EnumerateDirectories())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        if ((childPath.Attributes & FileAttributes.ReparsePoint) == 0)
                            pending.Push(childPath.FullName);
                    }
                    catch (Exception exception) when (IsRecoverable(exception))
                    {
                        errors++;
                    }
                }

                foreach (var filePath in directory.EnumerateFiles())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    discovered++;
                    try
                    {
                        var info = filePath;
                        if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
                            continue;

                        var size = info.Length;
                        if (!filesBySize.TryGetValue(size, out var paths))
                            filesBySize[size] = paths = [];
                        if (paths.Count == 1)
                            potentialCandidates += 2;
                        else if (paths.Count > 1)
                            potentialCandidates++;
                        paths.Add(info.FullName);
                    }
                    catch (Exception exception) when (IsRecoverable(exception))
                    {
                        errors++;
                    }
                }
            }
            catch (Exception exception) when (IsRecoverable(exception))
            {
                errors++;
            }

            progress?.Report(new DuplicateScanProgress(
                discovered,
                potentialCandidates,
                0,
                errors,
                directoryPath));
        }

        var candidates = filesBySize.Values
            .Where(paths => paths.Count > 1)
            .SelectMany(paths => paths)
            .ToArray();
        var hashGroups = new Dictionary<(long SizeBytes, string Sha256), List<string>>();
        var hashed = 0;

        foreach (var sizeGroup in filesBySize.Where(pair => pair.Value.Count > 1))
        {
            var expectedSize = sizeGroup.Key;
            foreach (var path in sizeGroup.Value)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await using var stream = new FileStream(
                        path, FileMode.Open, FileAccess.Read,
                        FileShare.Read,
                        bufferSize: 1024 * 128,
                        options: FileOptions.Asynchronous | FileOptions.SequentialScan);

                    // The file may have changed or been replaced after enumeration.
                    // Never publish a hash under a stale size bucket.
                    if (stream.Length != expectedSize)
                        throw new IOException("File size changed during duplicate scan.");

                    var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
                    if (stream.Length != expectedSize)
                        throw new IOException("File size changed while hashing.");

                    var key = (expectedSize, hash);
                    if (!hashGroups.TryGetValue(key, out var matchingPaths))
                        hashGroups[key] = matchingPaths = [];
                    matchingPaths.Add(path);
                    hashed++;
                }
                catch (Exception exception) when (IsRecoverable(exception))
                {
                    errors++;
                }

                progress?.Report(new DuplicateScanProgress(
                    discovered, candidates.Length, hashed, errors, path));
            }
        }

        var groups = hashGroups
            .Where(pair => pair.Value.Count > 1)
            .Select(pair => new DuplicateFileGroup(pair.Key.Sha256, pair.Key.SizeBytes,
                pair.Value.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray()))
            .OrderByDescending(group => group.ReclaimableBytes)
            .ToArray();

        stopwatch.Stop();
        return new DuplicateScanResult(groups, candidates.Length, hashed, errors, stopwatch.Elapsed);
    }

    private static bool IsRecoverable(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or System.Security.SecurityException;
}
