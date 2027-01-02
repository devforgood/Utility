using Utility.Platform.Windows.Storage;
using Xunit;

namespace Utility.Platform.Windows.Tests.Storage;

public sealed class WindowsDirectoryScannerTests
{
    [Fact]
    public async Task ScanAsync_AggregatesFilesAndDirectoriesFromObservedEntries()
    {
        using var directory = new TemporaryDirectory();
        directory.WriteFile("root.txt", 10);
        directory.WriteFile("nested\\child.bin", 20);
        directory.WriteFile("nested\\deeper\\leaf.txt", 30);

        var result = await new WindowsDirectoryScanner().ScanAsync(directory.Path);

        Assert.Equal(3, result.FilesScanned);
        Assert.Equal(3, result.DirectoriesScanned);
        Assert.Equal(60, result.TotalBytes);
        Assert.Equal(0, result.ErrorCount);

        var root = Assert.Single(result.Directories, item => item.ParentPath is null);
        Assert.Equal(60, root.TotalBytes);
        Assert.Equal(3, root.FileCount);
        Assert.Equal(2, root.SubdirectoryCount);

        var nested = Assert.Single(result.Directories, item => item.Name == "nested");
        Assert.Equal(50, nested.TotalBytes);
        Assert.Equal(2, nested.FileCount);
        Assert.Equal(1, nested.SubdirectoryCount);

        var deeper = Assert.Single(result.Directories, item => item.Name == "deeper");
        Assert.Equal(30, deeper.DirectBytes);
        Assert.Equal(30, deeper.TotalBytes);
        Assert.Equal(1, deeper.FileCount);
    }

    [Fact]
    public async Task ScanAsync_ThrowsWhenRootDirectoryDoesNotExist()
    {
        using var directory = new TemporaryDirectory();
        var missing = Path.Combine(directory.Path, "missing");

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            new WindowsDirectoryScanner().ScanAsync(missing));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "UtilityDiskScanTests", Guid.NewGuid().ToString("N"));

        public TemporaryDirectory() => Directory.CreateDirectory(Path);

        public void WriteFile(string relativePath, int size)
        {
            var fullPath = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath)!);
            File.WriteAllBytes(fullPath, new byte[size]);
        }

        public void Dispose()
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, recursive: true);
        }
    }
}
