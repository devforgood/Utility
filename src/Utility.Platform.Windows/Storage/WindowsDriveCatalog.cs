using System.IO;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Platform.Windows.Storage;

public sealed class WindowsDriveCatalog : IDriveCatalog
{
    public Task<IReadOnlyList<DriveSnapshot>> GetAvailableDrivesAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<DriveSnapshot>>(() =>
        {
            var snapshots = new List<DriveSnapshot>();

            foreach (var drive in DriveInfo.GetDrives())
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (!drive.IsReady)
                    {
                        continue;
                    }

                    snapshots.Add(new DriveSnapshot(
                        drive.Name,
                        drive.RootDirectory.FullName,
                        drive.DriveFormat,
                        drive.TotalSize,
                        drive.AvailableFreeSpace));
                }
                catch (IOException)
                {
                    // A drive can become unavailable while it is being enumerated.
                }
                catch (UnauthorizedAccessException)
                {
                    // Drives without access are omitted from the available-drive list.
                }
            }

            return snapshots;
        }, cancellationToken);
    }
}
