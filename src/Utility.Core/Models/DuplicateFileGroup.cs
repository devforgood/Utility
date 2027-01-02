namespace Utility.Core.Models;

public sealed record DuplicateFileGroup(
    string Sha256,
    long SizeBytes,
    IReadOnlyList<string> FilePaths)
{
    public int DuplicateCount => Math.Max(0, FilePaths.Count - 1);
    public long ReclaimableBytes => SizeBytes * DuplicateCount;
}
