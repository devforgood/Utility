using Utility.Core.Models;

namespace Utility.Core.Storage;

public interface IDriveCatalog
{
    Task<IReadOnlyList<DriveSnapshot>> GetAvailableDrivesAsync(
        CancellationToken cancellationToken = default);
}
