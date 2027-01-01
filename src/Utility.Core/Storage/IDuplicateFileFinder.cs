using Utility.Core.Models;

namespace Utility.Core.Storage;

public interface IDuplicateFileFinder
{
    Task<DuplicateScanResult> FindDuplicatesAsync(
        string rootPath,
        IProgress<DuplicateScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
