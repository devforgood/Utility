using Utility.Core.Models;
using Xunit;

namespace Utility.Core.Tests.Models;

public sealed class DirectoryScanResultTests
{
    [Fact]
    public void FileTypeSummary_PreservesExtensionAndTotals()
    {
        var summary = new FileTypeSummary(".txt", 3, 1_024);
        Assert.Equal(".txt", summary.Extension);
        Assert.Equal(3, summary.FileCount);
        Assert.Equal(1_024, summary.TotalBytes);
    }

    [Theory]
    [InlineData(ScanIssueKind.AccessDenied, "Access denied")]
    [InlineData(ScanIssueKind.NotFound, "File or folder not found")]
    [InlineData(ScanIssueKind.Security, "Security")]
    [InlineData(ScanIssueKind.Io, "I/O error")]
    [InlineData(ScanIssueKind.Other, "Other")]
    public void ScanIssue_ExposesReadableCategory(ScanIssueKind kind, string expectedCategory)
    {
        var issue = new ScanIssue(@"C:\\Data\\blocked", "Access denied", kind);

        Assert.Equal(expectedCategory, issue.Category);
    }

    [Fact]
    public void ScanProgress_ReportsCounters()
    {
        var progress = new ScanProgress(@"C:\Data", 10, 4, 500, 1);
        Assert.Equal(10, progress.FilesScanned);
        Assert.Equal(4, progress.DirectoriesScanned);
        Assert.Equal(500, progress.TotalBytes);
        Assert.Equal(1, progress.ErrorCount);
    }

    [Fact]
    public void TopDirectories_ReturnsOnlyRootChildrenOrderedByTotalBytes()
    {
        var directories = new[]
        {
            new DirectoryUsageSummary(@"C:\Data\Small", "Small", @"C:\Data", 100, 100, 1, 0),
            new DirectoryUsageSummary(@"C:\Data\Large", "Large", @"C:\Data", 900, 900, 5, 2),
            new DirectoryUsageSummary(@"C:\Data\Large\Nested", "Nested", @"C:\Data\Large", 500, 500, 2, 0)
        };
        var result = new DirectoryScanResult(
            @"C:\Data", 8, 3, 1_500, [], directories, [], [], 0, TimeSpan.Zero);

        var top = result.TopDirectories;

        Assert.Equal(2, top.Count);
        Assert.Equal("Large", top[0].Name);
        Assert.Equal("Small", top[1].Name);
    }
}
