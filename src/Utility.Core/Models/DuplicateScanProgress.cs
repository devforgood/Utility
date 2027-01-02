namespace Utility.Core.Models;

public sealed record DuplicateScanProgress(
    int FilesDiscovered,
    int CandidateFiles,
    int FilesHashed,
    int ErrorCount,
    string CurrentPath);
