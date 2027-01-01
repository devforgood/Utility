using Microsoft.Extensions.DependencyInjection;

namespace Utility.Contracts.Modules;

public interface IUtilityModule
{
    ModuleDescriptor Descriptor { get; }
    void RegisterServices(IServiceCollection services);
}
