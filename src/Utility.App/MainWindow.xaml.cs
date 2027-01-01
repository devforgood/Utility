using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Utility.Contracts.Modules;

namespace Utility.App;

public sealed partial class MainWindow : Window
{
    private readonly IServiceProvider _services;
    private readonly IReadOnlyDictionary<string, IUtilityModule> _modules;

    public MainWindow(IServiceProvider services, IEnumerable<IUtilityModule> modules)
    {
        InitializeComponent();
        _services = services;
        _modules = modules.ToDictionary(module => module.Descriptor.Id);

        foreach (var module in modules.OrderBy(module => module.Descriptor.Order))
        {
            Navigation.MenuItems.Add(new NavigationViewItem
            {
                Content = module.Descriptor.DisplayName,
                Tag = module.Descriptor.Id,
                Icon = new FontIcon { Glyph = module.Descriptor.IconGlyph }
            });
        }

        if (Navigation.MenuItems.FirstOrDefault() is NavigationViewItem firstItem)
        {
            Navigation.SelectedItem = firstItem;
            if (ContentFrame.Content is null)
            {
                NavigateToModule(firstItem.Tag as string);
            }
        }
    }

    private void OnNavigationSelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItemContainer?.Tag is string moduleId)
        {
            NavigateToModule(moduleId);
        }
    }

    private void NavigateToModule(string? moduleId)
    {
        if (moduleId is null || !_modules.TryGetValue(moduleId, out var module))
        {
            return;
        }

        var viewModel = _services.GetRequiredService(module.Descriptor.ViewModelType);
        ContentFrame.Navigate(module.Descriptor.PageType, viewModel);
    }
}
