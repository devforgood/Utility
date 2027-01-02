# Development Setup

## Required tooling
1. Visual Studio 2026 with the WinUI application development workload.
2. .NET 10 SDK.
3. Windows 11 SDK 10.0.28000 or a compatible newer stable SDK.
4. Git for Windows.
5. Optional: GitHub CLI and Claude Code.

The application targets Windows 11 (build 22000) and later. The Windows App SDK version is independent of the Windows SDK version.

## First-time validation
Run these commands in Developer PowerShell or a terminal:

```powershell
dotnet --info
git --version
```

Confirm that the WinUI workload and Windows App SDK tooling are installed through Visual Studio Installer.

## Build and test

```powershell
dotnet restore Utility.sln
dotnet build Utility.sln -c Debug
dotnet test Utility.sln -c Debug
```

The WinUI application is initially configured as unpackaged for development. A Windows App SDK runtime must be available on the development machine. MSIX and self-contained deployment will be configured after the first application smoke test.

## Solution projects
- Utility.App: WinUI 3 shell, module navigation, startup, and dependency-injection composition root.
- Utility.Contracts: module contracts.
- Utility.Core: UI-independent models and abstractions.
- Utility.Platform.Windows: Windows-specific implementations.
- Utility.Modules.DiskAnalyzer: first feature module.
- Utility.Core.Tests: unit tests for core behavior.
