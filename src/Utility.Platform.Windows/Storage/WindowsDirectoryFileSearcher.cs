using System.Security;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Platform.Windows.Storage;

public sealed class WindowsDirectoryFileSearcher : IDirectoryFileSearcher
{
    public Task<DirectoryFilePage> SearchFilesAsync(
        string rootPath,
        FileSearchCriteria criteria,
        DirectoryFileSort sortBy,
        bool descending,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentOutOfRangeException.ThrowIfNegative(pageIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fullRoot = Path.GetFullPath(rootPath);
            if (!Directory.Exists(fullRoot))
                throw new DirectoryNotFoundException($"Directory not found: {fullRoot}");

            var pageOffset = checked(pageIndex * pageSize);
            var retainedLimit = checked(pageOffset + pageSize);
            var comparer = new FileEntryComparer(sortBy, descending);
            var matches = new SortedSet<DirectoryFileEntry>(comparer);
            var totalMatches = 0;
            var skippedFiles = 0;
            var skippedDirectories = 0;
            var pending = new Stack<string>();
            pending.Push(fullRoot);

            while (pending.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var directory = pending.Pop();

                try
                {
                    foreach (var path in Directory.EnumerateFiles(directory))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            var info = new FileInfo(path);
                            if (!info.Exists)
                            {
                                skippedFiles++;
                                continue;
                            }

                            var entry = new DirectoryFileEntry(
                                info.FullName, info.Name, info.Extension, info.Length, info.LastWriteTime);
                            if (!criteria.Matches(entry))
                                continue;

                            totalMatches++;
                            matches.Add(entry);
                            if (matches.Count > retainedLimit)
                                matches.Remove(matches.Max!);
                        }
                        catch (FileNotFoundException) { skippedFiles++; }
                        catch (DirectoryNotFoundException) { skippedFiles++; }
                        catch (UnauthorizedAccessException) { skippedFiles++; }
                        catch (SecurityException) { skippedFiles++; }
                        catch (IOException) { skippedFiles++; }
                    }

                    if (!criteria.IncludeSubdirectories)
                        continue;

                    foreach (var path in Directory.EnumerateDirectories(directory))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            var attributes = File.GetAttributes(path);
                            if ((attributes & FileAttributes.ReparsePoint) == 0)
                                pending.Push(path);
                        }
                        catch (DirectoryNotFoundException) { skippedDirectories++; }
                        catch (UnauthorizedAccessException) { skippedDirectories++; }
                        catch (SecurityException) { skippedDirectories++; }
                        catch (IOException) { skippedDirectories++; }
                    }
                }
                catch (DirectoryNotFoundException) { skippedDirectories++; }
                catch (UnauthorizedAccessException) { skippedDirectories++; }
                catch (SecurityException) { skippedDirectories++; }
                catch (IOException) { skippedDirectories++; }
            }

            var items = matches.Skip(pageOffset).Take(pageSize).ToArray();
            return new DirectoryFilePage(
                items, pageIndex, pageSize, totalMatches, skippedFiles, skippedDirectories);
        }, cancellationToken);
    }

    private sealed class FileEntryComparer(DirectoryFileSort sortBy, bool descending)
        : IComparer<DirectoryFileEntry>
    {
        public int Compare(DirectoryFileEntry? left, DirectoryFileEntry? right)
        {
            if (ReferenceEquals(left, right))
                return 0;
            if (left is null)
                return -1;
            if (right is null)
                return 1;

            var comparison = sortBy switch
            {
                DirectoryFileSort.Size => left.SizeBytes.CompareTo(right.SizeBytes),
                DirectoryFileSort.LastModified => left.LastModified.CompareTo(right.LastModified),
                _ => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name)
            };

            if (descending)
                comparison = -comparison;

            if (comparison != 0)
                return comparison;

            comparison = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
            return comparison != 0
                ? comparison
                : StringComparer.Ordinal.Compare(left.Path, right.Path);
        }
    }
}
