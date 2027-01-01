using Utility.Core.Models;

namespace Utility.Core.Storage;

public interface IDirectoryScanner
{
    Task<DirectoryScanResult> ScanAsync(
        string rootPath,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
