using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Platform.Windows.Storage;

public sealed class WindowsDirectoryFileBrowser : IDirectoryFileBrowser
{
    public Task<DirectoryFilePage> GetFilesAsync(
        string directoryPath,
        DirectoryFileSort sortBy,
        bool descending,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        ArgumentOutOfRangeException.ThrowIfNegative(pageIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fullPath = Path.GetFullPath(directoryPath);
            if (!Directory.Exists(fullPath))
                throw new DirectoryNotFoundException($"Directory not found: {fullPath}");

            var files = new List<DirectoryFileEntry>();
            foreach (var path in Directory.EnumerateFiles(fullPath, "*", SearchOption.TopDirectoryOnly))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var info = new FileInfo(path);
                    files.Add(new DirectoryFileEntry(
                        info.FullName,
                        info.Name,
                        info.Extension,
                        info.Length,
                        info.LastWriteTime));
                }
                catch (FileNotFoundException)
                {
                    // The file may have been removed while the folder was being listed.
                }
                catch (DirectoryNotFoundException)
                {
                    // The parent folder may have changed while the query was running.
                }
            }

            IEnumerable<DirectoryFileEntry> ordered = sortBy switch
            {
                DirectoryFileSort.Size => descending
                    ? files.OrderByDescending(file => file.SizeBytes)
                    : files.OrderBy(file => file.SizeBytes),
                DirectoryFileSort.LastModified => descending
                    ? files.OrderByDescending(file => file.LastModified)
                    : files.OrderBy(file => file.LastModified),
                _ => descending
                    ? files.OrderByDescending(file => file.Name, StringComparer.OrdinalIgnoreCase)
                    : files.OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
            };

            var totalCount = files.Count;
            var items = ordered
                .Skip(checked(pageIndex * pageSize))
                .Take(pageSize)
                .ToArray();

            return new DirectoryFilePage(items, pageIndex, pageSize, totalCount);
        }, cancellationToken);
    }
}
