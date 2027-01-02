using Utility.Core.Models;

namespace Utility.Core.Storage;

public interface IDirectoryFileSearcher
{
    Task<DirectoryFilePage> SearchFilesAsync(
        string rootPath,
        FileSearchCriteria criteria,
        DirectoryFileSort sortBy,
        bool descending,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
