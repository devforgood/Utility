using System.Diagnostics;
using Utility.Core.Storage;

namespace Utility.Platform.Windows.Storage;

public sealed class WindowsFileExplorer : IFileExplorer
{
    public void OpenPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var target = File.Exists(path) ? $"/select,\"{path}\"" : $"\"{path}\"";
        Process.Start(new ProcessStartInfo("explorer.exe", target)
        {
            UseShellExecute = true
        });
    }
}
