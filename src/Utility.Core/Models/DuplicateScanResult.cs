namespace Utility.Core.Models;

public sealed record DuplicateScanResult(
    IReadOnlyList<DuplicateFileGroup> Groups,
    int CandidateFileCount,
    int HashedFileCount,
    int ErrorCount,
    TimeSpan Duration)
{
    public int DuplicateGroupCount => Groups.Count;
    public int DuplicateFileCount => Groups.Sum(group => group.DuplicateCount);
    public long ReclaimableBytes => Groups.Sum(group => group.ReclaimableBytes);
}
