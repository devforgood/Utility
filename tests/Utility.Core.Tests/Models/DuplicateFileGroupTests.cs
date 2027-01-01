using Xunit;
using Utility.Core.Models;

namespace Utility.Core.Tests.Models;

public sealed class DuplicateFileGroupTests
{
    [Fact]
    public void ReclaimableBytes_ExcludesOneOriginalCopy()
    {
        var group = new DuplicateFileGroup("ABC", 1024, ["a.bin", "b.bin", "c.bin"]);

        Assert.Equal(2, group.DuplicateCount);
        Assert.Equal(2048, group.ReclaimableBytes);
    }

    [Fact]
    public void SingleFileGroup_HasNoReclaimableBytes()
    {
        var group = new DuplicateFileGroup("ABC", 2048, ["a.bin"]);

        Assert.Equal(0, group.DuplicateCount);
        Assert.Equal(0, group.ReclaimableBytes);
    }
}
