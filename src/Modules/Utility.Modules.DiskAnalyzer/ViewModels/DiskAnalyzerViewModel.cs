using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Modules.DiskAnalyzer.ViewModels;

public sealed partial class DiskAnalyzerViewModel : ObservableObject
{
    private readonly IDriveCatalog _driveCatalog;

    public ObservableCollection<DriveSnapshot> Drives { get; } = [];

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = "Ready";

    public DiskAnalyzerViewModel(IDriveCatalog driveCatalog)
    {
        _driveCatalog = driveCatalog;
    }

    [RelayCommand]
    private async Task LoadDrivesAsync(CancellationToken cancellationToken)
    {
        IsLoading = true;
        StatusMessage = "Loading available drives...";

        try
        {
            var drives = await _driveCatalog.GetAvailableDrivesAsync(cancellationToken);
            Drives.Clear();

            foreach (var drive in drives)
            {
                Drives.Add(drive);
            }

            StatusMessage = $"Found {Drives.Count} available drive(s).";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Drive enumeration canceled.";
        }
        catch (IOException exception)
        {
            StatusMessage = $"Unable to enumerate drives: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
