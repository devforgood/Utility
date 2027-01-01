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
