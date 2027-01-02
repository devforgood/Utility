namespace Utility.Core.Models;

public sealed record FileSearchCriteria(
    string NameContains,
    string Extension,
    long? MinimumSizeBytes,
    long? MaximumSizeBytes,
    DateTime? ModifiedFrom,
    DateTime? ModifiedTo,
    bool IncludeSubdirectories)
{
    public bool Matches(DirectoryFileEntry file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (!string.IsNullOrWhiteSpace(NameContains) &&
            !file.Name.Contains(NameContains, StringComparison.OrdinalIgnoreCase))
            return false;

        var extension = Extension.Trim();
        if (extension.StartsWith("*.", StringComparison.Ordinal))
            extension = extension[1..];
        if (!string.IsNullOrEmpty(extension) && !extension.StartsWith(".", StringComparison.Ordinal))
            extension = "." + extension;
        if (!string.IsNullOrEmpty(extension) &&
            !string.Equals(file.Extension, extension, StringComparison.OrdinalIgnoreCase))
            return false;

        if (MinimumSizeBytes.HasValue && file.SizeBytes < MinimumSizeBytes.Value)
            return false;
        if (MaximumSizeBytes.HasValue && file.SizeBytes > MaximumSizeBytes.Value)
            return false;
        if (ModifiedFrom.HasValue && file.LastModified.Date < ModifiedFrom.Value.Date)
            return false;
        if (ModifiedTo.HasValue && file.LastModified.Date > ModifiedTo.Value.Date)
            return false;
        return true;
    }
}
