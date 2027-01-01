namespace Utility.Core.Models;

public sealed record DriveSnapshot(
    string Name,
    string RootPath,
    string Format,
    long TotalSizeBytes,
    long AvailableFreeSpaceBytes)
{
    public long UsedSpaceBytes => Math.Max(0, TotalSizeBytes - AvailableFreeSpaceBytes);
}
