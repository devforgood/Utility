using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Utility.Contracts.Modules;
using Utility.Core.Storage;
using Utility.Modules.DiskAnalyzer;
using Utility.Platform.Windows.Storage;

namespace Utility.App;

public partial class App : Application
{
    private readonly ServiceProvider _serviceProvider;
    private Window? _mainWindow;

    public App()
    {
        InitializeComponent();
        _serviceProvider = ConfigureServices();
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDriveCatalog, WindowsDriveCatalog>();
        services.AddSingleton<IDirectoryScanner, WindowsDirectoryScanner>();
        services.AddSingleton<IDirectoryFileBrowser, WindowsDirectoryFileBrowser>();
        services.AddSingleton<IFileExplorer, WindowsFileExplorer>();
        services.AddSingleton<IFileOperations, WindowsFileOperations>();
        services.AddSingleton<IDuplicateFileFinder, WindowsDuplicateFileFinder>();
        services.AddSingleton<IDirectoryFileSearcher, WindowsDirectoryFileSearcher>();

        IUtilityModule[] modules =
        [
            new DiskAnalyzerModule()
        ];

        foreach (var module in modules.OrderBy(module => module.Descriptor.Order))
        {
            module.RegisterServices(services);
            services.AddSingleton<IUtilityModule>(module);
        }

        services.AddSingleton<MainWindow>();
        return services.BuildServiceProvider();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        _mainWindow.Activate();
    }
}
