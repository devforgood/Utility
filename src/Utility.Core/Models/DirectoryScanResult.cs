namespace Utility.Core.Models;

public sealed record FileTypeSummary(string Extension, long FileCount, long TotalBytes);

public sealed record LargeFileSummary(string Path, string Name, long SizeBytes, string Extension);

public sealed record DirectoryUsageSummary(
    string Path,
    string Name,
    string? ParentPath,
    long DirectBytes,
    long TotalBytes,
    long FileCount,
    long SubdirectoryCount);

public sealed record ScanIssue(string Path, string Message);

public sealed record DirectoryScanResult(
    string RootPath,
    long FilesScanned,
    long DirectoriesScanned,
    long TotalBytes,
    IReadOnlyList<FileTypeSummary> FileTypes,
    IReadOnlyList<DirectoryUsageSummary> Directories,
    IReadOnlyList<LargeFileSummary> LargestFiles,
    IReadOnlyList<ScanIssue> Issues,
    long ErrorCount,
    TimeSpan Duration)
{
    public IReadOnlyList<DirectoryUsageSummary> TopDirectories =>
        Directories
            .Where(directory => string.Equals(
                directory.ParentPath, RootPath, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(directory => directory.TotalBytes)
            .Take(40)
            .ToArray();
}

public sealed record ScanProgress(
    string CurrentPath,
    long FilesScanned,
    long DirectoriesScanned,
    long TotalBytes,
    long ErrorCount);
