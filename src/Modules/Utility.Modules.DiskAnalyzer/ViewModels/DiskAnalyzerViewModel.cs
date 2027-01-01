using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Modules.DiskAnalyzer.ViewModels;

public sealed partial class DiskAnalyzerViewModel : ObservableObject
{
    private readonly IDriveCatalog _driveCatalog;
    private readonly IDirectoryScanner _directoryScanner;
    private bool _isLoading;
    private bool _isScanning;
    private string _statusMessage = "Ready";
    private string _progressMessage = string.Empty;
    private DriveSnapshot? _selectedDrive;
    private DirectoryScanResult? _scanResult;
    private CancellationTokenSource? _scanCancellation;

    public ObservableCollection<DriveSnapshot> Drives { get; } = [];
    public DirectoryScanResult? ScanResult
    {
        get => _scanResult;
        private set => SetProperty(ref _scanResult, value);
    }

    public DriveSnapshot? SelectedDrive
    {
        get => _selectedDrive;
        set
        {
            if (SetProperty(ref _selectedDrive, value))
                ScanCommand.NotifyCanExecuteChanged();
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            if (SetProperty(ref _isScanning, value))
            {
                ScanCommand.NotifyCanExecuteChanged();
                CancelScanCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string ProgressMessage
    {
        get => _progressMessage;
        set => SetProperty(ref _progressMessage, value);
    }

    public DiskAnalyzerViewModel(IDriveCatalog driveCatalog, IDirectoryScanner directoryScanner)
    {
        _driveCatalog = driveCatalog;
        _directoryScanner = directoryScanner;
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
                Drives.Add(drive);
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

    [RelayCommand(CanExecute = nameof(CanStartScan))]
    private async Task ScanAsync()
    {
        if (SelectedDrive is null)
            return;

        _scanCancellation = new CancellationTokenSource();
        IsScanning = true;
        ScanResult = null;
        ProgressMessage = "Preparing scan...";
        StatusMessage = $"Scanning {SelectedDrive.RootPath}";

        var progress = new Progress<ScanProgress>(update =>
        {
            ProgressMessage =
                $"{update.FilesScanned:N0} files · {update.DirectoriesScanned:N0} folders · " +
                $"{FormatBytes(update.TotalBytes)} · {update.ErrorCount:N0} errors";
        });

        try
        {
            ScanResult = await _directoryScanner.ScanAsync(
                SelectedDrive.RootPath, progress, _scanCancellation.Token);
            StatusMessage = $"Scan completed in {ScanResult.Duration.TotalSeconds:N1}s.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Scan canceled.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusMessage = $"Scan failed: {exception.Message}";
        }
        finally
        {
            _scanCancellation.Dispose();
            _scanCancellation = null;
            IsScanning = false;
        }
    }

    private bool CanStartScan() => SelectedDrive is not null && !IsScanning;

    [RelayCommand(CanExecute = nameof(IsScanning))]
    private void CancelScan() => _scanCancellation?.Cancel();

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value:N1} {units[unit]}";
    }
}
