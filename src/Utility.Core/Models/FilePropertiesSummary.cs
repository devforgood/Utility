namespace Utility.Core.Models;

public sealed record FilePropertiesSummary(
    string Name,
    string FullPath,
    string Extension,
    long SizeBytes,
    DateTime Created,
    DateTime LastModified,
    DateTime LastAccessed,
    string Attributes);
