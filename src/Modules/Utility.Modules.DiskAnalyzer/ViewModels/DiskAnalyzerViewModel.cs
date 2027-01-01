using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Modules.DiskAnalyzer.ViewModels;

public sealed partial class DiskAnalyzerViewModel : ObservableObject
{
    private readonly IDriveCatalog _driveCatalog;
    private bool _isLoading;
    private string _statusMessage = "Ready";

    public ObservableCollection<DriveSnapshot> Drives { get; } = [];

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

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
