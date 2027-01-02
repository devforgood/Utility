using Utility.Core.Models;
using Xunit;

namespace Utility.Core.Tests.Models;

public sealed class FileSearchCriteriaTests
{
    private static DirectoryFileEntry CreateFile(
        string name = "Report.PDF", long size = 1024, DateTime? modified = null) =>
        new(@"C:\\files\\Report.PDF", name, Path.GetExtension(name), size,
            modified ?? new DateTime(2026, 6, 15, 12, 0, 0));

    [Fact]
    public void Matches_AppliesNameAndExtensionCaseInsensitively()
    {
        var criteria = new FileSearchCriteria("report", "*.pdf", null, null, null, null, false);
        Assert.True(criteria.Matches(CreateFile()));
    }

    [Fact]
    public void Matches_AppliesInclusiveSizeAndDateBounds()
    {
        var criteria = new FileSearchCriteria("", "", 1024, 1024,
            new DateTime(2026, 6, 15), new DateTime(2026, 6, 15), false);
        Assert.True(criteria.Matches(CreateFile()));
    }

    [Fact]
    public void Matches_RejectsFilesOutsideSizeRange()
    {
        var criteria = new FileSearchCriteria("", ".pdf", 2048, null, null, null, false);
        Assert.False(criteria.Matches(CreateFile()));
    }

    [Fact]
    public void Matches_RejectsDifferentExtensions()
    {
        var criteria = new FileSearchCriteria("", ".txt", null, null, null, null, false);
        Assert.False(criteria.Matches(CreateFile()));
    }
}
