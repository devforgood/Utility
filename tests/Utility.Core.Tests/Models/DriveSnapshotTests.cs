using Utility.Core.Models;
using Xunit;

namespace Utility.Core.Tests.Models;

public sealed class DriveSnapshotTests
{
    [Fact]
    public void UsedSpaceBytes_ReturnsTotalMinusAvailable()
    {
        var drive = new DriveSnapshot("C:", "C:\\", "NTFS", 1_000, 250);
        Assert.Equal(750, drive.UsedSpaceBytes);
    }

    [Fact]
    public void UsedSpaceBytes_DoesNotReturnNegativeValue()
    {
        var drive = new DriveSnapshot("C:", "C:\\", "NTFS", 100, 150);
        Assert.Equal(0, drive.UsedSpaceBytes);
    }
}
