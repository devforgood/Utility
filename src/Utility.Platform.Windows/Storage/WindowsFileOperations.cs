using Microsoft.VisualBasic.FileIO;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Platform.Windows.Storage;

public sealed class WindowsFileOperations : IFileOperations
{
    public FilePropertiesSummary GetProperties(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var info = new FileInfo(filePath);
        info.Refresh();

        if (!info.Exists)
            throw new FileNotFoundException("The selected file no longer exists.", filePath);

        return new FilePropertiesSummary(
            info.Name,
            info.FullName,
            info.Extension,
            info.Length,
            info.CreationTime,
            info.LastWriteTime,
            info.LastAccessTime,
            info.Attributes.ToString());
    }

    public void MoveToRecycleBin(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var info = new FileInfo(filePath);
        info.Refresh();

        if (!info.Exists)
            throw new FileNotFoundException("The selected file no longer exists.", filePath);

        FileSystem.DeleteFile(
            info.FullName,
            UIOption.OnlyErrorDialogs,
            RecycleOption.SendToRecycleBin,
            UICancelOption.ThrowException);
    }
}
