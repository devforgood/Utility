using Utility.Core.Models;
using Utility.Platform.Windows.Storage;
using Xunit;

namespace Utility.Platform.Windows.Tests.Storage;

public sealed class WindowsDirectoryFileSearcherTests
{
    private readonly WindowsDirectoryFileSearcher _searcher = new();

    [Fact]
    public async Task SearchFilesAsync_ExcludesSubdirectoriesWhenNotRecursive()
    {
        using var directory = new TemporaryDirectory();
        directory.WriteFile("root.txt", 10);
        directory.WriteFile("nested\\child.txt", 20);

        var result = await _searcher.SearchFilesAsync(
            directory.Path, Criteria(recursive: false), DirectoryFileSort.Name,
            descending: false, pageIndex: 0, pageSize: 10);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("root.txt", Assert.Single(result.Items).Name);
        Assert.Equal(0, result.SkippedFileCount);
        Assert.Equal(0, result.SkippedDirectoryCount);
    }

    [Fact]
    public async Task SearchFilesAsync_RecursivelyFiltersSortsAndPagesResults()
    {
        using var directory = new TemporaryDirectory();
        directory.WriteFile("Alpha.txt", 10);
        directory.WriteFile("Bravo.txt", 20);
        directory.WriteFile("nested\\Charlie.txt", 30);
        directory.WriteFile("ignored.bin", 40);

        var criteria = new FileSearchCriteria(
            NameContains: "", Extension: ".txt", MinimumSizeBytes: 10,
            MaximumSizeBytes: 30, ModifiedFrom: null, ModifiedTo: null,
            IncludeSubdirectories: true);

        var result = await _searcher.SearchFilesAsync(
            directory.Path, criteria, DirectoryFileSort.Size,
            descending: true, pageIndex: 1, pageSize: 1);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(3, result.PageCount);
        Assert.Equal("Bravo.txt", Assert.Single(result.Items).Name);
    }

    [Fact]
    public async Task SearchFilesAsync_ReturnsEmptyPageBeyondLastPage()
    {
        using var directory = new TemporaryDirectory();
        directory.WriteFile("one.txt", 1);
        directory.WriteFile("two.txt", 2);

        var result = await _searcher.SearchFilesAsync(
            directory.Path, Criteria(recursive: false), DirectoryFileSort.Name,
            descending: false, pageIndex: 5, pageSize: 1);

        Assert.Equal(2, result.TotalCount);
        Assert.Empty(result.Items);
        Assert.Equal(2, result.PageCount);
    }

    [Fact]
    public async Task SearchFilesAsync_ThrowsWhenRootDirectoryDoesNotExist()
    {
        using var directory = new TemporaryDirectory();
        var missing = System.IO.Path.Combine(directory.Path, "missing");

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            _searcher.SearchFilesAsync(
                missing, Criteria(recursive: true), DirectoryFileSort.Name,
                descending: false, pageIndex: 0, pageSize: 10));
    }

    [Fact]
    public async Task SearchFilesAsync_HonorsCancellationBeforeStarting()
    {
        using var directory = new TemporaryDirectory();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _searcher.SearchFilesAsync(
                directory.Path, Criteria(recursive: true), DirectoryFileSort.Name,
                descending: false, pageIndex: 0, pageSize: 10,
                cancellation.Token));
    }

    private static FileSearchCriteria Criteria(bool recursive) =>
        new("", "", null, null, null, null, recursive);

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "UtilityFileSearchTests", Guid.NewGuid().ToString("N"));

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
