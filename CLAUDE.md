# Utility - AI Development Guide

Use Windows 11, .NET 10 LTS, WinUI 3 (Windows App SDK 2.7.2), MVVM, and a modular-monolith architecture. The first feature module is Disk Analyzer.

## Architecture rules
- Keep shell UI in Utility.App and feature UI in its owning module.
- Keep Utility.Core independent of WinUI and Windows-specific implementations.
- Put OS-specific APIs behind abstractions implemented in Utility.Platform.Windows.
- Feature modules must not reference one another.
- Compose modules statically through IUtilityModule and dependency injection.
- Use async I/O, CancellationToken, progress reporting, long file sizes, and resilient filesystem enumeration.
- Do not silently swallow unexpected errors; document expected per-drive failures.

## Workflow
- Read docs/architecture/overview.md before changing architecture.
- Add tests for behavior and regressions.
- Build and test on Windows with the WinUI workload.
- Never claim a build or test passed unless it was actually executed.
- Respond to the user in Korean unless asked otherwise.
