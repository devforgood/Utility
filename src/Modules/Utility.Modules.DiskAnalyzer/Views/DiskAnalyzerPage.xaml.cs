using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Utility.Modules.DiskAnalyzer.ViewModels;

namespace Utility.Modules.DiskAnalyzer.Views;

public sealed partial class DiskAnalyzerPage : Page
{
    public DiskAnalyzerPage()
    {
        InitializeComponent();
        FolderMap.FolderInvoked += folder =>
        {
            if (DataContext is DiskAnalyzerViewModel viewModel)
                viewModel.NavigateToFolderCommand.Execute(folder.Path);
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

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is DiskAnalyzerViewModel viewModel)
        {
            DataContext = viewModel;
            viewModel.LoadDrivesCommand.Execute(null);
        }
    }
}
