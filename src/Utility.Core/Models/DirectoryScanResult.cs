namespace Utility.Core.Models;

public sealed record FileTypeSummary(string Extension, long FileCount, long TotalBytes);

public sealed record ScanIssue(string Path, string Message);

public sealed record DirectoryScanResult(
    string RootPath,
    long FilesScanned,
    long DirectoriesScanned,
    long TotalBytes,
    IReadOnlyList<FileTypeSummary> FileTypes,
    IReadOnlyList<ScanIssue> Issues,
    long ErrorCount,
    TimeSpan Duration);

public sealed record ScanProgress(
    string CurrentPath,
    long FilesScanned,
    long DirectoriesScanned,
    long TotalBytes,
    long ErrorCount);
