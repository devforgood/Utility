using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Utility.Modules.DiskAnalyzer.ViewModels;

namespace Utility.Modules.DiskAnalyzer.Views;

public sealed partial class DiskAnalyzerPage : Page
{
    private FolderTreemap _folderMap = null!;
    public DiskAnalyzerPage()
    {
        InitializeComponent();
        _folderMap = new FolderTreemap { Height = 300 };
        FolderMapHost.Children.Add(_folderMap);
        _folderMap.FolderInvoked += folder =>
        {
            if (DataContext is DiskAnalyzerViewModel viewModel)
                viewModel.NavigateToFolderCommand.Execute(folder.Path);
        };
        DataContextChanged += (_, _) =>
        {
            if (DataContext is DiskAnalyzerViewModel viewModel)
                _folderMap.Items = viewModel.VisibleFolders;
        };
    }

    private void OnNavigateFolderClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string path } &&
            DataContext is DiskAnalyzerViewModel viewModel)
            viewModel.NavigateToFolderCommand.Execute(path);
    }

    private void OnShowInExplorerClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string path } &&
            DataContext is DiskAnalyzerViewModel viewModel)
            viewModel.OpenFileLocationCommand.Execute(path);
    }

    private async void OnDeleteFileClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string path } ||
            DataContext is not DiskAnalyzerViewModel viewModel)
            return;

        var fileName = System.IO.Path.GetFileName(path);
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Move file to Recycle Bin?",
            Content = $"'{fileName}' will be moved to the Windows Recycle Bin. You can restore it later from there.",
            PrimaryButtonText = "Move to Recycle Bin",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            viewModel.DeleteFileCommand.Execute(path);
    }

    private async void OnShowFilePropertiesClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string path } ||
            DataContext is not DiskAnalyzerViewModel viewModel)
            return;

        try
        {
            var properties = viewModel.GetFileProperties(path);
            var content = new StackPanel { Spacing = 8 };
            content.Children.Add(new TextBlock { Text = $"Name: {properties.Name}", TextWrapping = TextWrapping.Wrap });
            content.Children.Add(new TextBlock { Text = $"Location: {System.IO.Path.GetDirectoryName(properties.FullPath)}", TextWrapping = TextWrapping.Wrap });
            content.Children.Add(new TextBlock { Text = $"Type: {(string.IsNullOrEmpty(properties.Extension) ? "File" : properties.Extension)}" });
            content.Children.Add(new TextBlock { Text = $"Size: {properties.SizeBytes:N0} bytes" });
            content.Children.Add(new TextBlock { Text = $"Created: {properties.Created:G}" });
            content.Children.Add(new TextBlock { Text = $"Modified: {properties.LastModified:G}" });
            content.Children.Add(new TextBlock { Text = $"Accessed: {properties.LastAccessed:G}" });
            content.Children.Add(new TextBlock { Text = $"Attributes: {properties.Attributes}" });

            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "File properties",
                Content = content,
                CloseButtonText = "Close",
                DefaultButton = ContentDialogButton.Close
            };
            await dialog.ShowAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "Unable to read file properties",
                Content = exception.Message,
                CloseButtonText = "Close"
            };
            await dialog.ShowAsync();
        }
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is DiskAnalyzerViewModel viewModel)
        {
            DataContext = viewModel;
            _folderMap.Items = viewModel.VisibleFolders;
            viewModel.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(DiskAnalyzerViewModel.VisibleFolders))
                    _folderMap.Items = viewModel.VisibleFolders;
            };
            viewModel.LoadDrivesCommand.Execute(null);
        }
    }
}
