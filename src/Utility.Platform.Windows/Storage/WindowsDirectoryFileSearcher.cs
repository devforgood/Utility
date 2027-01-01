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

            var matches = new List<DirectoryFileEntry>();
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
                                continue;

                            var entry = new DirectoryFileEntry(
                                info.FullName, info.Name, info.Extension, info.Length, info.LastWriteTime);
                            if (criteria.Matches(entry))
                                matches.Add(entry);
                        }
                        catch (FileNotFoundException) { }
                        catch (DirectoryNotFoundException) { }
                        catch (UnauthorizedAccessException) { }
                        catch (IOException) { }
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
                        catch (DirectoryNotFoundException) { }
                        catch (UnauthorizedAccessException) { }
                        catch (IOException) { }
                    }
                }
                catch (DirectoryNotFoundException) { }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
            }

            IOrderedEnumerable<DirectoryFileEntry> ordered = sortBy switch
            {
                DirectoryFileSort.Size => descending
                    ? matches.OrderByDescending(file => file.SizeBytes).ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
                    : matches.OrderBy(file => file.SizeBytes).ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase),
                DirectoryFileSort.LastModified => descending
                    ? matches.OrderByDescending(file => file.LastModified).ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
                    : matches.OrderBy(file => file.LastModified).ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase),
                _ => descending
                    ? matches.OrderByDescending(file => file.Name, StringComparer.OrdinalIgnoreCase)
                    : matches.OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
            };

            var total = matches.Count;
            var items = ordered.Skip(checked(pageIndex * pageSize)).Take(pageSize).ToArray();
            return new DirectoryFilePage(items, pageIndex, pageSize, total);
        }, cancellationToken);
    }
}
