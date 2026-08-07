# Media Viewer for Rhino

Media Viewer is a Windows Rhino plugin that provides a dockable panel for viewing local images and embedded YouTube videos. It also includes image and video picture-in-picture windows.

The panel is application-wide: changing Rhino documents keeps the same viewer session rather than creating per-document copies.

## Current Status

The implementation has completed its stabilization, UI, runtime, packaging, and automation phases. The documented interactive Rhino smoke-test pass remains before publication. The complete roadmap is maintained in [PLUGIN_IMPROVEMENT_PLAN.md](PLUGIN_IMPROVEMENT_PLAN.md).

## Features

- Select one or more image files.
- Load JPG, JPEG, PNG, and BMP images from a folder.
- Navigate between selected images.
- Automatic Rhino light/dark theme integration.
- Image zoom and pan controls.
- Filename, image count, and zoom context plus keyboard navigation shortcuts.
- YouTube URL playback.
- Image and video picture-in-picture windows.
- Rhino-owned PiP windows with aspect-preserving resize, Escape-to-close, and display-change recovery.
- Rhino panel and plugin icons.

## Prerequisites

- Windows 10 or later.
- Rhino 8.32 or later for Windows.
- Visual Studio 2022 or a compatible .NET SDK.
- .NET 8 SDK.
- .NET Framework 4.8 developer targeting pack.
- Microsoft Edge WebView2 Evergreen Runtime for YouTube playback (Rhino 8 installations normally already have it).

The Phase 0 baseline was verified with:

- Rhino `8.33.26188.13001`.
- .NET SDK `9.0.101`.

The YouTube modernization was also verified with WebView2 Runtime `151.0.4129.59`. If the runtime is missing, Media Viewer reports that prerequisite directly in the video area instead of failing silently.

## Build

Restore and build both configured targets:

```powershell
dotnet restore MediaViewer.csproj
dotnet build MediaViewer.csproj --configuration Debug
```

Create a release build:

```powershell
dotnet build MediaViewer.csproj --configuration Release
```

Run the automated test suite:

```powershell
dotnet test tests\MediaViewer.Core.Tests\MediaViewer.Core.Tests.csproj --configuration Release
```

Run the complete local verification pipeline (restore, warning-as-error build, tests, formatting, metadata, Rhino compatibility scanning, and Yak packaging):

```powershell
& .\scripts\verify.ps1 -RequireRhinoTools
```

The current project produces Rhino plugin assemblies under:

- `bin/Debug/net48/`
- `bin/Debug/net8.0-windows/`
- `bin/Release/net48/`
- `bin/Release/net8.0-windows/`

The .NET 8 target is the normal Rhino 8.20+ build. The .NET Framework 4.8 target is retained only for Rhino 8's optional Windows compatibility runtime. See McNeel's [current runtime guidance](https://developer.rhino3d.com/guides/rhinocommon/moving-to-dotnet-core/).

## Run in Rhino

Visual Studio launch profiles are available for Rhino 8's .NET and .NET Framework runtimes. Equivalent command-line launches are:

```powershell
& "C:\Program Files\Rhino 8\System\Rhino.exe" /netcore-8
& "C:\Program Files\Rhino 8\System\Rhino.exe" /netfx
```

After the plugin is loaded, run the `MediaViewer` Rhino command to show or hide the panel.

## Compatibility Check

Rhino's compatibility scanner can validate the release assembly:

```powershell
& "C:\Program Files\Rhino 8\System\netcore\compat.exe" `
  -q --check-system-assemblies `
  "bin\Release\net8.0-windows\MediaViewer.rhp"
```

## Packaging

Build, stage, validate, and checksum the multi-target Windows package:

```powershell
& .\scripts\build-package.ps1
```

The script uses Rhino 8's bundled Yak executable by default and writes generated files under `artifacts/`. The package contains `net48/` and `net8.0/` plug-in layouts, a local Package Manager icon, the license, and this README. Pass `-SkipBuild` to package already-verified release outputs or `-YakPath` for a non-default Rhino installation.

Because the project references RhinoCommon 8.32, Yak correctly tags the package for Rhino 8.32 or later on Windows.

## Release Process

GitHub Actions repeats the warning-as-error build, all tests, formatting checks, and Yak construction on every push and pull request. It retains the `.yak` package and SHA-256 file as a workflow artifact but never publishes automatically.

Before publishing, complete [the release checklist](docs/RELEASE_CHECKLIST.md) and record both runtime results in [the Rhino smoke-test matrix](docs/RHINO_SMOKE_TESTS.md). These interactive tests cover behavior that CI cannot exercise inside the Rhino desktop host.

## Development Workflow

1. Follow the phases in `PLUGIN_IMPROVEMENT_PLAN.md`.
2. Keep each functional commit buildable and narrowly scoped.
3. Add automated tests when extracting testable logic or fixing regressions.
4. Run both target builds after each material change.
5. Complete the documented Rhino smoke-test matrix before publishing.

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).
