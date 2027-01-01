# Utility - AI Development Guide

## Product direction
- Windows 11 only; x64 is the initial target.
- C# with .NET 10 LTS.
- WinUI 3 with Fluent Design.
- Modular monolith. Feature modules are separate projects, composed by Utility.App.
- MVVM for presentation and dependency injection for composition.
- First feature: Disk Analyzer.

## Architecture rules
1. Keep UI code in Utility.App and feature-module Views/ViewModels.
2. Keep domain and application logic independent of WinUI.
3. Put Windows-specific APIs behind interfaces implemented in Utility.Platform.Windows.
4. Modules must not reference other feature modules directly.
5. Cross-module integration must use contracts or explicitly defined application-level services.
6. Avoid introducing dynamic assembly loading or a plugin marketplace until there is a demonstrated requirement.
7. Use async APIs for I/O, CancellationToken for cancellable work, and IProgress<T> for progress reporting.
8. Do not swallow exceptions silently. Convert expected filesystem failures into explicit result/diagnostic data.
9. Keep filesystem scans resilient to access-denied, disappearing files, reparse points, and very large directory trees.
10. Use long for file sizes and avoid retaining every file record in memory without a clear need.

## Coding conventions
- Nullable reference types enabled.
- Implicit usings enabled.
- Prefer sealed types unless extension is intentional.
- Use PascalCase for public types and members; camelCase for local variables and parameters.
- Prefer constructor injection.
- Keep methods focused and testable.
- Add tests for behavior, edge cases, and regressions.
- Do not add packages without explaining why they are needed.

## Workflow
- Read docs/architecture/overview.md before changing architecture.
- Keep changes scoped and update docs when decisions change.
- Build and run tests on Windows with the required Windows App SDK workload.
- Never claim a build or test passed unless it was actually executed.
- Prefer small PRs with clear acceptance criteria.
- Respond to the user in Korean unless asked otherwise.
