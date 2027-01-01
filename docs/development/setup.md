# Development Setup

## Required tooling
1. Visual Studio 2026 with the WinUI application development workload.
2. .NET 10 SDK.
3. Windows 11 SDK compatible with the selected Windows App SDK.
4. Git for Windows.
5. Optional: GitHub CLI and Claude Code.

## First-time validation
Run these commands in Developer PowerShell or a terminal:

```powershell
dotnet --info
git --version
```

Confirm that the WinUI workload and Windows App SDK tooling are installed through Visual Studio Installer. The exact Windows App SDK package version will be pinned when the first WinUI project is generated and built.

## Build and test
Once the solution scaffold is present:

```powershell
dotnet restore Utility.sln
dotnet build Utility.sln -c Debug
dotnet test Utility.sln -c Debug
```

WinUI packaging and UI validation must be performed on Windows. Do not treat a successful cross-platform build of UI-independent projects as validation of the complete desktop application.
