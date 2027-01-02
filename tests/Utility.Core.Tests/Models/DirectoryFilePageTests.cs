using Utility.Core.Models;
using Xunit;

namespace Utility.Core.Tests.Models;

public sealed class DirectoryFilePageTests
{
    [Fact]
    public void SkippedCounts_ArePreserved()
    {
        var page = new DirectoryFilePage([], 0, 100, 0,
            SkippedFileCount: 3, SkippedDirectoryCount: 2);

        Assert.Equal(3, page.SkippedFileCount);
        Assert.Equal(2, page.SkippedDirectoryCount);
    }

    [Theory]
    [InlineData(0, 100, 0)]
    [InlineData(1, 100, 1)]
    [InlineData(100, 100, 1)]
    [InlineData(101, 100, 2)]
    [InlineData(250, 100, 3)]
    public void PageCount_CalculatesRequiredPages(int totalCount, int pageSize, int expected)
    {
        var page = new DirectoryFilePage([], 0, pageSize, totalCount);

        Assert.Equal(expected, page.PageCount);
    }
}
