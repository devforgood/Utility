using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Utility.Core.Models;
using Utility.Core.Storage;

namespace Utility.Modules.DiskAnalyzer.ViewModels;

public sealed partial class DiskAnalyzerViewModel : ObservableObject
{
    private const int FilesPerPage = 100;
    private readonly IDriveCatalog _driveCatalog;
    private readonly IDirectoryScanner _directoryScanner;
    private readonly IDirectoryFileBrowser _directoryFileBrowser;
    private readonly IFileExplorer _fileExplorer;
    private readonly IFileOperations _fileOperations;
    private readonly IDuplicateFileFinder _duplicateFileFinder;
    private readonly IDirectoryFileSearcher _directoryFileSearcher;
    private CancellationTokenSource? _duplicateScanCancellation;
    private bool _isFindingDuplicates;
    private string _duplicateProgressMessage = "Duplicate scan has not been run.";
    private bool _isLoading;
    private bool _isLoadingFiles;
    private bool _isScanning;
    private bool _isFileSortDescending = true;
    private bool _isRecursiveFileSearch;
    private bool _isFileSearchActive;
    private bool _isSearchingFiles;
    private string _fileSearchName = string.Empty;
    private string _fileSearchExtension = string.Empty;
    private string _fileSearchMinSize = string.Empty;
    private string _fileSearchMaxSize = string.Empty;
    private string _fileSearchModifiedAfter = string.Empty;
    private string _fileSearchModifiedBefore = string.Empty;
    private int _selectedFileSortIndex = 0;
    private int _currentFilePage;
    private int _filePageCount;
    private int _fileTotalCount;
    private int _selectedScanIssueFilterIndex;
    private string _statusMessage = "Ready";
    private string _progressMessage = string.Empty;
    private string _filePageStatus = "No folder selected";
    private string _currentFolderPath = string.Empty;
    private DriveSnapshot? _selectedDrive;
    private DirectoryScanResult? _scanResult;
    private CancellationTokenSource? _scanCancellation;
    private CancellationTokenSource? _fileQueryCancellation;

    public ObservableCollection<DriveSnapshot> Drives { get; } = [];
    public ObservableCollection<DirectoryFileEntry> CurrentFiles { get; } = [];
    public ObservableCollection<DuplicateFileGroup> DuplicateGroups { get; } = [];
    public ObservableCollection<ScanIssue> VisibleScanIssues { get; } = [];

    public int SelectedScanIssueFilterIndex
    {
        get => _selectedScanIssueFilterIndex;
        set
        {
            if (SetProperty(ref _selectedScanIssueFilterIndex, value))
                RefreshVisibleScanIssues();
        }
    }

    public string FileSearchName { get => _fileSearchName; set => SetProperty(ref _fileSearchName, value); }
    public string FileSearchExtension { get => _fileSearchExtension; set => SetProperty(ref _fileSearchExtension, value); }
    public string FileSearchMinSize { get => _fileSearchMinSize; set => SetProperty(ref _fileSearchMinSize, value); }
    public string FileSearchMaxSize { get => _fileSearchMaxSize; set => SetProperty(ref _fileSearchMaxSize, value); }
    public string FileSearchModifiedAfter { get => _fileSearchModifiedAfter; set => SetProperty(ref _fileSearchModifiedAfter, value); }
    public string FileSearchModifiedBefore { get => _fileSearchModifiedBefore; set => SetProperty(ref _fileSearchModifiedBefore, value); }
    public bool IsRecursiveFileSearch { get => _isRecursiveFileSearch; set => SetProperty(ref _isRecursiveFileSearch, value); }
    public bool IsFileSearchActive { get => _isFileSearchActive; private set => SetProperty(ref _isFileSearchActive, value); }
    public bool IsSearchingFiles
    {
        get => _isSearchingFiles;
        private set
        {
            if (SetProperty(ref _isSearchingFiles, value))
                CancelFileSearchCommand.NotifyCanExecuteChanged();
        }
    }

    public IReadOnlyList<DirectoryUsageSummary> VisibleFolders =>
        ScanResult?.Directories
            .Where(directory => string.Equals(
                directory.ParentPath, CurrentFolderPath, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(directory => directory.TotalBytes)
            .ToArray() ?? [];

    public string CurrentFolderPath
    {
        get => _currentFolderPath;
        private set
        {
            if (SetProperty(ref _currentFolderPath, value))
            {
                OnPropertyChanged(nameof(VisibleFolders));
                OnPropertyChanged(nameof(CanNavigateUp));
                OnPropertyChanged(nameof(BreadcrumbText));
                NavigateUpCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string BreadcrumbText => CurrentFolderPath;
    public bool CanNavigateUp => ScanResult is not null &&
        !string.Equals(CurrentFolderPath, ScanResult.RootPath, StringComparison.OrdinalIgnoreCase);

    public DirectoryScanResult? ScanResult
    {
        get => _scanResult;
        private set
        {
            if (SetProperty(ref _scanResult, value))
            {
                CurrentFolderPath = value?.RootPath ?? string.Empty;
                OnPropertyChanged(nameof(VisibleFolders));
                OnPropertyChanged(nameof(CanNavigateUp));
                RefreshVisibleScanIssues();
            }
        }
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

    public bool IsLoadingFiles
    {
        get => _isLoadingFiles;
        private set => SetProperty(ref _isLoadingFiles, value);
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
                FindDuplicatesCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsFindingDuplicates
    {
        get => _isFindingDuplicates;
        private set
        {
            if (SetProperty(ref _isFindingDuplicates, value))
            {
                ScanCommand.NotifyCanExecuteChanged();
                FindDuplicatesCommand.NotifyCanExecuteChanged();
                CancelDuplicateScanCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsFileSortDescending
    {
        get => _isFileSortDescending;
        private set
        {
            if (SetProperty(ref _isFileSortDescending, value))
                OnPropertyChanged(nameof(FileSortDirectionLabel));
        }
    }

    public string FileSortDirectionLabel =>
        IsFileSortDescending ? "Descending" : "Ascending";

    public int SelectedFileSortIndex
    {
        get => _selectedFileSortIndex;
        set
        {
            if (SetProperty(ref _selectedFileSortIndex, value) && ScanResult is not null)
            {
                _currentFilePage = 0;
                OnPropertyChanged(nameof(CurrentFilePage));
                LoadFilesCommand.Execute(null);
            }
        }
    }

    public int CurrentFilePage
    {
        get => _currentFilePage;
        private set
        {
            if (SetProperty(ref _currentFilePage, value))
            {
                OnPropertyChanged(nameof(FilePageStatus));
                PreviousFilePageCommand.NotifyCanExecuteChanged();
                NextFilePageCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public int FilePageCount
    {
        get => _filePageCount;
        private set
        {
            if (SetProperty(ref _filePageCount, value))
            {
                OnPropertyChanged(nameof(FilePageStatus));
                NextFilePageCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public int FileTotalCount
    {
        get => _fileTotalCount;
        private set
        {
            if (SetProperty(ref _fileTotalCount, value))
                OnPropertyChanged(nameof(FilePageStatus));
        }
    }

    public string FilePageStatus
    {
        get => _filePageStatus;
        private set => SetProperty(ref _filePageStatus, value);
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

    public string DuplicateProgressMessage
    {
        get => _duplicateProgressMessage;
        private set => SetProperty(ref _duplicateProgressMessage, value);
    }

    public DiskAnalyzerViewModel(
        IDriveCatalog driveCatalog,
        IDirectoryScanner directoryScanner,
        IDirectoryFileBrowser directoryFileBrowser,
        IFileExplorer fileExplorer,
        IFileOperations fileOperations,
        IDuplicateFileFinder duplicateFileFinder,
        IDirectoryFileSearcher directoryFileSearcher)
    {
        _driveCatalog = driveCatalog;
        _directoryScanner = directoryScanner;
        _directoryFileBrowser = directoryFileBrowser;
        _fileExplorer = fileExplorer;
        _fileOperations = fileOperations;
        _duplicateFileFinder = duplicateFileFinder;
        _directoryFileSearcher = directoryFileSearcher;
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

    private void RefreshVisibleScanIssues()
    {
        VisibleScanIssues.Clear();
        if (ScanResult is null)
            return;

        var issues = ScanResult.Issues.AsEnumerable();
        issues = SelectedScanIssueFilterIndex switch
        {
            1 => issues.Where(issue => issue.Kind == ScanIssueKind.AccessDenied),
            2 => issues.Where(issue => issue.Kind == ScanIssueKind.NotFound),
            3 => issues.Where(issue => issue.Kind == ScanIssueKind.Security),
            4 => issues.Where(issue => issue.Kind == ScanIssueKind.Io),
            5 => issues.Where(issue => issue.Kind == ScanIssueKind.Other),
            _ => issues
        };

        foreach (var issue in issues
                     .OrderBy(issue => issue.Kind)
                     .ThenBy(issue => issue.Path, StringComparer.OrdinalIgnoreCase))
        {
            VisibleScanIssues.Add(issue);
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
        CurrentFiles.Clear();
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
            StatusMessage = ScanResult.ErrorCount == 0
                ? $"Scan completed in {ScanResult.Duration.TotalSeconds:N1}s."
                : $"Scan completed in {ScanResult.Duration.TotalSeconds:N1}s · {ScanResult.ErrorCount:N0} filesystem error(s).";
            await LoadFilesAsync();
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

    [RelayCommand]
    private async Task LoadFilesAsync()
    {
        if (ScanResult is null || string.IsNullOrWhiteSpace(CurrentFolderPath))
            return;

        _fileQueryCancellation?.Cancel();
        _fileQueryCancellation?.Dispose();
        var queryCancellation = new CancellationTokenSource();
        _fileQueryCancellation = queryCancellation;
        var cancellationToken = queryCancellation.Token;
        var requestedPath = CurrentFolderPath;
        IsLoadingFiles = true;
        FilePageStatus = "Loading files...";

        try
        {
            var sortBy = SelectedFileSortIndex switch
            {
                1 => DirectoryFileSort.Size,
                2 => DirectoryFileSort.LastModified,
                _ => DirectoryFileSort.Name
            };

            IsSearchingFiles = IsFileSearchActive;
            DirectoryFilePage result;
            if (IsFileSearchActive)
            {
                var criteria = CreateFileSearchCriteria();
                result = await _directoryFileSearcher.SearchFilesAsync(
                    requestedPath, criteria, sortBy, IsFileSortDescending,
                    CurrentFilePage, FilesPerPage, cancellationToken);
            }
            else
            {
                result = await _directoryFileBrowser.GetFilesAsync(
                    requestedPath, sortBy, IsFileSortDescending,
                    CurrentFilePage, FilesPerPage, cancellationToken);
            }

            if (cancellationToken.IsCancellationRequested ||
                !string.Equals(requestedPath, CurrentFolderPath, StringComparison.OrdinalIgnoreCase))
                return;

            CurrentFiles.Clear();
            foreach (var file in result.Items)
                CurrentFiles.Add(file);

            FileTotalCount = result.TotalCount;
            FilePageCount = result.PageCount;
            if (FilePageCount == 0)
                CurrentFilePage = 0;
            else if (CurrentFilePage >= FilePageCount)
            {
                CurrentFilePage = FilePageCount - 1;
                await LoadFilesAsync();
                return;
            }

            var pageSummary = result.TotalCount == 0
                ? (IsFileSearchActive ? "No matching files found" : "No files in this folder")
                : $"{result.TotalCount:N0} files · Page {CurrentFilePage + 1:N0} of {FilePageCount:N0}";

            var skippedSummary = new List<string>(2);
            if (result.SkippedFileCount > 0)
                skippedSummary.Add($"{result.SkippedFileCount:N0} file(s)");
            if (result.SkippedDirectoryCount > 0)
                skippedSummary.Add($"{result.SkippedDirectoryCount:N0} folder(s)");

            FilePageStatus = skippedSummary.Count == 0
                ? pageSummary
                : $"{pageSummary} · Skipped: {string.Join(", ", skippedSummary)} (access or I/O errors)";
        }
        catch (OperationCanceledException)
        {
            // A newer folder or sort request superseded this query.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            FilePageStatus = $"Unable to list files: {exception.Message}";
            CurrentFiles.Clear();
        }
        finally
        {
            if (ReferenceEquals(_fileQueryCancellation, queryCancellation))
            {
                IsLoadingFiles = false;
                IsSearchingFiles = false;
            }
        }
    }

    [RelayCommand]
    private async Task SearchFilesAsync()
    {
        try
        {
            _ = CreateFileSearchCriteria();
            IsFileSearchActive = true;
            CurrentFilePage = 0;
            await LoadFilesAsync();
        }
        catch (ArgumentException exception)
        {
            FilePageStatus = exception.Message;
        }
    }

    [RelayCommand]
    private async Task ClearFileSearchAsync()
    {
        FileSearchName = string.Empty;
        FileSearchExtension = string.Empty;
        FileSearchMinSize = string.Empty;
        FileSearchMaxSize = string.Empty;
        FileSearchModifiedAfter = string.Empty;
        FileSearchModifiedBefore = string.Empty;
        IsRecursiveFileSearch = false;
        IsFileSearchActive = false;
        CurrentFilePage = 0;
        await LoadFilesAsync();
    }

    [RelayCommand(CanExecute = nameof(IsSearchingFiles))]
    private void CancelFileSearch() => _fileQueryCancellation?.Cancel();

    private FileSearchCriteria CreateFileSearchCriteria()
    {
        static long? ParseSize(string value, string label)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;
            if (!long.TryParse(value, System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out var size) || size < 0)
                throw new ArgumentException($"{label} must be a non-negative number of bytes.");
            return size;
        }

        static DateTime? ParseDate(string value, string label)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;
            if (!DateTime.TryParse(value, System.Globalization.CultureInfo.CurrentCulture,
                    System.Globalization.DateTimeStyles.AssumeLocal, out var date))
                throw new ArgumentException($"{label} must be a valid date.");
            return date.Date;
        }

        var min = ParseSize(FileSearchMinSize, "Minimum size");
        var max = ParseSize(FileSearchMaxSize, "Maximum size");
        if (min.HasValue && max.HasValue && min.Value > max.Value)
            throw new ArgumentException("Minimum size cannot exceed maximum size.");

        var after = ParseDate(FileSearchModifiedAfter, "Modified from");
        var before = ParseDate(FileSearchModifiedBefore, "Modified to");
        if (after.HasValue && before.HasValue && after.Value > before.Value)
            throw new ArgumentException("Modified from date cannot be later than modified to date.");

        return new FileSearchCriteria(
            FileSearchName.Trim(), FileSearchExtension.Trim(), min, max, after, before,
            IsRecursiveFileSearch);
    }

    [RelayCommand]
    private void ToggleFileSortDirection()
    {
        IsFileSortDescending = !IsFileSortDescending;
        CurrentFilePage = 0;
        LoadFilesCommand.Execute(null);
    }

    [RelayCommand(CanExecute = nameof(CanGoToPreviousFilePage))]
    private void PreviousFilePage()
    {
        if (CurrentFilePage <= 0)
            return;
        CurrentFilePage--;
        LoadFilesCommand.Execute(null);
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextFilePage))]
    private void NextFilePage()
    {
        if (CurrentFilePage + 1 >= FilePageCount)
            return;
        CurrentFilePage++;
        LoadFilesCommand.Execute(null);
    }

    [RelayCommand(CanExecute = nameof(CanNavigateUp))]
    private void NavigateUp()
    {
        if (ScanResult is null || !CanNavigateUp)
            return;

        var parent = ScanResult.Directories.FirstOrDefault(directory =>
            string.Equals(directory.Path, CurrentFolderPath, StringComparison.OrdinalIgnoreCase))?.ParentPath;
        if (parent is not null)
        {
            CurrentFolderPath = parent;
            CurrentFilePage = 0;
            LoadFilesCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void NavigateToFolder(string? path)
    {
        if (ScanResult is null || string.IsNullOrWhiteSpace(path))
            return;

        if (ScanResult.Directories.Any(directory =>
                string.Equals(directory.Path, path, StringComparison.OrdinalIgnoreCase)))
        {
            CurrentFolderPath = path;
            CurrentFilePage = 0;
            LoadFilesCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void NavigateToRoot()
    {
        if (ScanResult is not null)
        {
            CurrentFolderPath = ScanResult.RootPath;
            CurrentFilePage = 0;
            LoadFilesCommand.Execute(null);
        }
    }

    [RelayCommand(CanExecute = nameof(CanStartDuplicateScan))]
    private async Task FindDuplicatesAsync()
    {
        if (SelectedDrive is null || IsFindingDuplicates)
            return;

        _duplicateScanCancellation = new CancellationTokenSource();
        var cancellationToken = _duplicateScanCancellation.Token;
        IsFindingDuplicates = true;
        DuplicateGroups.Clear();
        DuplicateProgressMessage = "Preparing duplicate scan...";
        StatusMessage = $"Finding duplicate files in {SelectedDrive.RootPath}";
        var progress = new Progress<DuplicateScanProgress>(update =>
        {
            DuplicateProgressMessage = $"{update.FilesDiscovered:N0} files discovered · " +
                $"{update.CandidateFiles:N0} candidates · {update.FilesHashed:N0} hashed · " +
                $"{update.ErrorCount:N0} errors";
        });

        try
        {
            var result = await Task.Run(
                () => _duplicateFileFinder.FindDuplicatesAsync(SelectedDrive.RootPath, progress, cancellationToken),
                cancellationToken);
            if (cancellationToken.IsCancellationRequested)
                return;

            foreach (var group in result.Groups)
                DuplicateGroups.Add(group);
            DuplicateProgressMessage = result.Groups.Count == 0
                ? $"No duplicates found · {result.CandidateFileCount:N0} candidates checked · {result.ErrorCount:N0} errors"
                : $"{result.DuplicateGroupCount:N0} groups · {result.DuplicateFileCount:N0} extra copies · " +
                  $"{FormatBytes(result.ReclaimableBytes)} reclaimable · {result.ErrorCount:N0} errors · " +
                  $"{result.Duration.TotalSeconds:N1}s";
            StatusMessage = "Duplicate scan completed.";
        }
        catch (OperationCanceledException)
        {
            DuplicateProgressMessage = "Duplicate scan canceled.";
            StatusMessage = "Duplicate scan canceled.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            DuplicateProgressMessage = $"Duplicate scan failed: {exception.Message}";
            StatusMessage = DuplicateProgressMessage;
        }
        finally
        {
            _duplicateScanCancellation?.Dispose();
            _duplicateScanCancellation = null;
            IsFindingDuplicates = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsFindingDuplicates))]
    private void CancelDuplicateScan() => _duplicateScanCancellation?.Cancel();

    public FilePropertiesSummary GetFileProperties(string path) =>
        _fileOperations.GetProperties(path);

    [RelayCommand]
    private void DeleteFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            _fileOperations.MoveToRecycleBin(path);
            RemoveDuplicatePath(path);
            var existing = CurrentFiles.FirstOrDefault(file =>
                string.Equals(file.Path, path, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
                CurrentFiles.Remove(existing);

            FileTotalCount = Math.Max(0, FileTotalCount - 1);
            FilePageStatus = $"Moved to Recycle Bin: {Path.GetFileName(path)}";
            StatusMessage = "File moved to the Windows Recycle Bin.";
            LoadFilesCommand.Execute(null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                          System.Security.SecurityException or InvalidOperationException)
        {
            StatusMessage = $"Unable to move file to Recycle Bin: {exception.Message}";
        }
    }

    [RelayCommand]
    private void OpenFolder(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            _fileExplorer.OpenPath(path);
    }

    [RelayCommand]
    private void OpenFileLocation(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            _fileExplorer.OpenPath(path);
    }

    [RelayCommand(CanExecute = nameof(IsScanning))]
    private void CancelScan() => _scanCancellation?.Cancel();

    private void RemoveDuplicatePath(string path)
    {
        var group = DuplicateGroups.FirstOrDefault(item => item.FilePaths.Contains(path, StringComparer.OrdinalIgnoreCase));
        if (group is null)
            return;

        DuplicateGroups.Remove(group);
        var remaining = group.FilePaths.Where(item =>
            !string.Equals(item, path, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (remaining.Length > 1)
            DuplicateGroups.Add(group with { FilePaths = remaining });
        else if (remaining.Length == 1)
            DuplicateProgressMessage = "One copy remains; no duplicate is left in this group.";
    }

    private bool CanStartScan() => SelectedDrive is not null && !IsScanning && !IsFindingDuplicates;
    private bool CanStartDuplicateScan() => SelectedDrive is not null && !IsFindingDuplicates && !IsScanning;
    private bool CanGoToPreviousFilePage() => CurrentFilePage > 0;
    private bool CanGoToNextFilePage() => CurrentFilePage + 1 < FilePageCount;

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
