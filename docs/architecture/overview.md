# Utility Architecture Overview

## Product scope
Utility is a Windows 11 desktop application that hosts multiple utility features in one consistent shell. The first feature is Disk Analyzer.

## Technology baseline
- C#
- .NET 10 LTS
- WinUI 3 / Windows App SDK
- MVVM
- Microsoft.Extensions.DependencyInjection
- x64 first
- MSIX packaging; evaluate self-contained deployment for release

Package and SDK versions must be pinned centrally after validating the selected stable Windows App SDK release against the installed Visual Studio and Windows SDK toolchain. Do not float production dependencies.

## Architectural style
Use a modular monolith. The application is one process and one deployment unit, while each feature is isolated in its own project. Modules are statically composed at startup. Dynamic plugin loading is explicitly out of scope for the initial release.

## Project responsibilities
- Utility.App: WinUI application, main window, navigation, theme, startup, composition root.
- Utility.Contracts: module and navigation contracts shared across the app.
- Utility.Core: UI-independent primitives, result/diagnostic abstractions, common application services.
- Utility.Platform.Windows: Windows filesystem, storage, security, and native API implementations.
- Utility.Modules.DiskAnalyzer: disk scanning, aggregation, models, views, and view models.
- Future Utility.Modules.* projects: independent feature modules.
- Tests: unit and integration tests.

## Dependency rules
- Utility.App may reference Contracts, Core, Platform.Windows, and feature modules.
- Feature modules may reference Contracts and Core. They may reference Platform.Windows only through an explicit composition boundary; prefer consuming abstractions.
- Platform.Windows may reference Core and Contracts, but not App or feature modules.
- Core must not reference WinUI, App, Platform.Windows, or feature modules.
- Feature modules must not reference one another.
- Contracts must remain small and stable.

## Module composition
Each module exposes a descriptor and a service-registration entry point. The app discovers modules through explicit registration in the composition root. Avoid service locator usage inside business logic.

## Disk Analyzer boundaries
- ViewModels coordinate UI state and commands.
- Scanner abstractions define cancellable scan operations and progress.
- Windows implementations enumerate drives and filesystem entries.
- Aggregation services calculate folder, extension, and large-file summaries.
- UI receives immutable or safely published snapshots rather than mutable scanner internals.

## Filesystem safety and performance
- Treat access denied, I/O errors, and entries disappearing during scans as expected operational conditions.
- Do not follow directory reparse points by default; prevent cycles if following is ever enabled.
- Support cancellation and progress.
- Use streaming or bounded aggregation for large trees.
- Use 64-bit file sizes.
- Do not require administrator privileges for normal scans.
- Consider NTFS USN Journal only as a later optimization, not as the initial scanner.

## Deployment
Target Windows 11 x64. Use MSIX as the initial packaging direction. Decide packaged/unpackaged and framework-dependent/self-contained settings after a minimal WinUI app is built and validated on a clean Windows 11 machine.
