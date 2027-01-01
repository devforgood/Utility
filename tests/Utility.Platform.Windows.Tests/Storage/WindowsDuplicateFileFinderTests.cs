using Utility.Platform.Windows.Storage;
using Xunit;

namespace Utility.Platform.Windows.Tests.Storage;

public sealed class WindowsDuplicateFileFinderTests
{
    private readonly WindowsDuplicateFileFinder _finder = new();

    [Fact]
    public async Task FindDuplicatesAsync_GroupsIdenticalContentAndCalculatesReclaimableBytes()
    {
        using var directory = new TemporaryDirectory();
        directory.WriteFile("original.bin", [1, 2, 3, 4]);
        directory.WriteFile("copy-a.bin", [1, 2, 3, 4]);
        directory.WriteFile("copy-b.bin", [1, 2, 3, 4]);

        var result = await _finder.FindDuplicatesAsync(directory.Path);

        var group = Assert.Single(result.Groups);
        Assert.Equal(3, group.FilePaths.Count);
        Assert.Equal(2, group.DuplicateCount);
        Assert.Equal(4, group.SizeBytes);
        Assert.Equal(8, group.ReclaimableBytes);
        Assert.Equal(3, result.CandidateFileCount);
        Assert.Equal(3, result.HashedFileCount);
        Assert.Equal(2, result.DuplicateFileCount);
        Assert.Equal(8, result.ReclaimableBytes);
        Assert.Equal(0, result.ErrorCount);
    }

    [Fact]
    public async Task FindDuplicatesAsync_DoesNotTreatSameSizeDifferentContentAsDuplicates()
    {
        using var directory = new TemporaryDirectory();
        directory.WriteFile("first.bin", [1, 2, 3, 4]);
        directory.WriteFile("second.bin", [4, 3, 2, 1]);

        var result = await _finder.FindDuplicatesAsync(directory.Path);

        Assert.Empty(result.Groups);
        Assert.Equal(2, result.CandidateFileCount);
        Assert.Equal(2, result.HashedFileCount);
        Assert.Equal(0, result.DuplicateFileCount);
        Assert.Equal(0, result.ReclaimableBytes);
    }

    [Fact]
    public async Task FindDuplicatesAsync_SeparatesDistinctDuplicateGroups()
    {
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a1.bin", [1, 1, 1]);
        directory.WriteFile("a2.bin", [1, 1, 1]);
        directory.WriteFile("b1.bin", [2, 2, 2, 2, 2]);
        directory.WriteFile("b2.bin", [2, 2, 2, 2, 2]);

        var result = await _finder.FindDuplicatesAsync(directory.Path);

        Assert.Equal(2, result.DuplicateGroupCount);
        Assert.Equal(2, result.DuplicateFileCount);
        Assert.Equal(8, result.ReclaimableBytes);
        Assert.Equal(5, result.Groups[0].SizeBytes);
    }

    [Fact]
    public async Task FindDuplicatesAsync_VisitsNestedDirectories()
    {
        using var directory = new TemporaryDirectory();
        directory.WriteFile("root.bin", [7, 8, 9]);
        directory.WriteFile("nested\\copy.bin", [7, 8, 9]);

        var result = await _finder.FindDuplicatesAsync(directory.Path);

        Assert.Single(result.Groups);
        Assert.Equal(2, result.Groups[0].FilePaths.Count);
    }

    [Fact]
    public async Task FindDuplicatesAsync_ThrowsWhenRootDirectoryDoesNotExist()
    {
        using var directory = new TemporaryDirectory();
        var missing = System.IO.Path.Combine(directory.Path, "missing");

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            _finder.FindDuplicatesAsync(missing));
    }

    [Fact]
    public async Task FindDuplicatesAsync_HonorsCancellationBeforeStarting()
    {
        using var directory = new TemporaryDirectory();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _finder.FindDuplicatesAsync(directory.Path, cancellationToken: cancellation.Token));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "UtilityDuplicateTests", Guid.NewGuid().ToString("N"));

        public TemporaryDirectory() => Directory.CreateDirectory(Path);

        public void WriteFile(string relativePath, byte[] content)
        {
            var fullPath = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath)!);
            File.WriteAllBytes(fullPath, content);
        }

        public void Dispose()
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, recursive: true);
        }
    }
}
