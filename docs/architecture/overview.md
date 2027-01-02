# Utility Architecture Overview

## Product scope
Utility is a Windows 11 desktop application that hosts multiple utility features in one consistent shell. The first feature is Disk Analyzer.

## Technology baseline
- C# and .NET 10 LTS
- WinUI 3 / Windows App SDK 2.7.2
- MVVM with CommunityToolkit.Mvvm
- Microsoft.Extensions.DependencyInjection
- Windows 11 build 22000 or later
- x64 first
- Unpackaged development build initially; MSIX packaging after smoke testing

## Architectural style
Use a modular monolith. The application is one process and one deployment unit, while each feature is isolated in its own project. Modules are statically composed at startup. Dynamic plugin loading is out of scope for the initial release.

## Project responsibilities
- Utility.App: WinUI application, main window, navigation, theme, startup, composition root.
- Utility.Contracts: module and navigation contracts.
- Utility.Core: UI-independent models and abstractions.
- Utility.Platform.Windows: Windows filesystem, storage, security, and native API implementations.
- Utility.Modules.DiskAnalyzer: disk scanning, aggregation, models, views, and view models.
- Future Utility.Modules.* projects: independent feature modules.
- Tests: unit and integration tests.

## Dependency rules
- Utility.App may reference Contracts, Core, Platform.Windows, and feature modules.
- Feature modules may reference Contracts and Core. They must not reference other feature modules.
- Platform.Windows may reference Core and Contracts, but not App or feature modules.
- Core must not reference WinUI, App, Platform.Windows, or feature modules.
- Contracts must remain small and must not reference WinUI. Module descriptors carry page and view-model types as System.Type values so the shell can navigate without adding a WinUI dependency to the contracts assembly.

## Module composition
Each module exposes a descriptor (id, display name, icon glyph, order, page type, view-model type) and a service-registration entry point. Utility.App statically registers modules, builds the DI container, creates navigation items from descriptors, and resolves the selected module's view model.

## Disk Analyzer boundaries
- ViewModels coordinate UI state and commands.
- Scanner abstractions define cancellable scan operations and progress.
- Windows implementations enumerate drives and filesystem entries.
- Aggregation services calculate folder, extension, and large-file summaries.
- UI receives snapshots rather than mutable scanner internals.

## Filesystem safety and performance
- Treat access denied, I/O errors, and entries disappearing during scans as expected operational conditions.
- Do not follow directory reparse points by default; prevent cycles if following is ever enabled.
- Support cancellation and progress.
- Use streaming or bounded aggregation for large trees.
- Use 64-bit file sizes.
- Do not require administrator privileges for normal scans.
- Consider NTFS USN Journal only as a later optimization, not as the initial scanner.

## Current implementation
The initial shell registers the Disk Analyzer module and displays the available ready drives. Recursive folder scanning, usage aggregation, TreeMap, and large-file analysis are not implemented yet.
