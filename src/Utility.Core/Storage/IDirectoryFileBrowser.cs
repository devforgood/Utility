using Utility.Core.Models;

namespace Utility.Core.Storage;

public interface IDirectoryFileBrowser
{
    Task<DirectoryFilePage> GetFilesAsync(
        string directoryPath,
        DirectoryFileSort sortBy,
        bool descending,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
