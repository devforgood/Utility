namespace Utility.Core.Models;

public enum DirectoryFileSort
{
    Name,
    Size,
    LastModified
}

public sealed record DirectoryFileEntry(
    string Path,
    string Name,
    string Extension,
    long SizeBytes,
    DateTime LastModified);

public sealed record DirectoryFilePage(
    IReadOnlyList<DirectoryFileEntry> Items,
    int PageIndex,
    int PageSize,
    int TotalCount,
    int SkippedFileCount = 0,
    int SkippedDirectoryCount = 0)
{
    public int PageCount => TotalCount == 0
        ? 0
        : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
