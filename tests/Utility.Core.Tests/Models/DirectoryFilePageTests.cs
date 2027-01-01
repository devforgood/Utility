using Utility.Core.Models;
using Xunit;

namespace Utility.Core.Tests.Models;

public sealed class DirectoryFilePageTests
{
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
