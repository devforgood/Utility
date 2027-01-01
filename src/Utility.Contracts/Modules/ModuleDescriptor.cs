namespace Utility.Contracts.Modules;

public sealed record ModuleDescriptor(
    string Id,
    string DisplayName,
    string IconGlyph,
    int Order,
    Type PageType,
    Type ViewModelType);
