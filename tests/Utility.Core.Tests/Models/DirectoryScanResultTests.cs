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

    [Fact]
    public void ScanProgress_ReportsCounters()
    {
        var progress = new ScanProgress(@"C:\Data", 10, 4, 500, 1);
        Assert.Equal(10, progress.FilesScanned);
        Assert.Equal(4, progress.DirectoriesScanned);
        Assert.Equal(500, progress.TotalBytes);
        Assert.Equal(1, progress.ErrorCount);
    }
}
