using Microsoft.Extensions.DependencyInjection;
using Utility.Contracts.Modules;
using Utility.Modules.DiskAnalyzer.ViewModels;
using Utility.Modules.DiskAnalyzer.Views;

namespace Utility.Modules.DiskAnalyzer;

public sealed class DiskAnalyzerModule : IUtilityModule
{
    public ModuleDescriptor Descriptor { get; } =
        new(
            "disk-analyzer",
            "Disk Analyzer",
            "\uE7F8",
            100,
            typeof(DiskAnalyzerPage),
            typeof(DiskAnalyzerViewModel));

    public void RegisterServices(IServiceCollection services)
    {
        services.AddTransient<DiskAnalyzerViewModel>();
    }
}
