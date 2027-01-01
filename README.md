# Utility

A modular Windows 11 desktop utility platform built with C# and WinUI 3.

## Technology
- Windows 11 x64
- .NET 10 LTS
- WinUI 3 / Windows App SDK 2.7.2
- MVVM with CommunityToolkit.Mvvm
- Modular monolith with dependency injection

## Current solution

- `Utility.App`: WinUI 3 application shell and module navigation.
- `Utility.Contracts`: shared module contracts.
- `Utility.Core`: UI-independent models and abstractions.
- `Utility.Platform.Windows`: Windows-specific implementations.
- `Utility.Modules.DiskAnalyzer`: initial drive listing screen.
- `Utility.Core.Tests`: core unit tests.

## Build

Run on Windows 11 with Visual Studio 2026, the WinUI workload, and .NET 10 SDK:

```powershell
dotnet restore Utility.sln
dotnet build Utility.sln -c Release
dotnet test Utility.sln -c Release
```

See [docs/architecture/overview.md](docs/architecture/overview.md) for architecture details, [docs/development/setup.md](docs/development/setup.md) for setup, and [CLAUDE.md](CLAUDE.md) for AI development guidance.
