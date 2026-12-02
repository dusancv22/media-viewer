# Media Viewer for Rhino

Keep your reference images and YouTube tutorials inside Rhino: a docked viewer with picture-in-picture windows, so you don't have to switch apps while you model. For Rhino 8 users on Windows.

[![CI](https://github.com/dusancv22/MediaViewer/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/dusancv22/MediaViewer/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

<!-- TODO screenshot: hero.png. Rhino 8 for Windows with a simple demo model in the viewport and the Media Viewer panel docked on the right, showing one reference image (your own photo or a public-domain image, no client work). Use the same Rhino theme for every shot. Capture the Rhino window only at 2x, export about 1600 px wide as PNG under 500 KB, save as docs/images/hero.png, then replace this comment with:
<img src="docs/images/hero.png" alt="Rhino 8 with the Media Viewer panel docked beside the viewport, showing a reference image" width="100%">
-->

## What it does

When you model from references, you usually keep an image viewer or a browser tab open next to Rhino and keep switching to it. Media Viewer puts those references in a Rhino panel instead. Open a folder of images or paste a YouTube link, and it stays docked beside the viewport. When you want it closer to your work, pop it out into a small window that floats above Rhino.

**Download:** the `.yak` package from the [latest release](https://github.com/dusancv22/MediaViewer/releases/latest) (Windows, Rhino 8.32 or later).

## Features

- **Reference images next to the viewport.** Open one or more JPG, PNG or BMP files, or a whole folder. Images are sorted by name the way people expect (`2` before `10`), and you step through them with the arrow buttons or the Left and Right keys.
- **Zoom in on details.** Mouse-wheel zoom toward the cursor, from 10% to 500% of the fitted size. Drag to pan when zoomed in, and press `0` or **Fit Image** to fit the image again.
- **YouTube tutorials without a browser.** Paste a YouTube link or video ID and the video plays inside the panel. Regular, `youtu.be`, Shorts, live, embed and mobile links all work.
- **Picture-in-picture windows.** **Open in Window** pops the current image or video into a borderless window that stays on top of Rhino. Drag it anywhere, resize it without distorting the image, and close it with `Esc`.
- **Looks like part of Rhino.** The panel uses Rhino's own panel, button and text colours, including light and dark themes, and updates when you change them.
- **Leaves your files alone.** Images are copied into memory when opened, so you can rename, move or edit the original while it is on screen. Phone photos appear the right way up.
- **Keyboard shortcuts.** `Ctrl+O` opens files, `Ctrl+Shift+O` opens a folder, and `+` / `-` zoom in and out.

<!-- TODO screenshots: add this section when the images exist (same theme and window size as the hero, about 1600 px wide, PNG under 500 KB; GIF 10 to 20 s, 800 to 1000 px wide, under 8 MB).

## Screenshots

<img src="docs/images/pip.png" alt="An image in a picture-in-picture window floating over the Rhino viewport" width="100%">

*An image popped out into a picture-in-picture window while the model stays in view.*

<img src="docs/images/video-panel.png" alt="A How to Rhino YouTube tutorial playing in the docked Media Viewer panel" width="100%">

*A YouTube tutorial playing in the docked panel.*

<img src="docs/images/demo.gif" alt="Loading an image, popping it out, then pasting a YouTube link and modeling while it plays" width="100%">

*Load an image, pop it out, paste a YouTube link and keep modeling while it plays.*
-->

## How it works

Media Viewer is a Rhino plug-in written in C# with Windows Forms. When Rhino loads it, the plug-in registers one panel that is shared across documents. The `MediaViewer` command shows or hides that panel.

- **Images** are drawn by a zoomable image control. A small catalogue keeps the selected files in order, and a loader copies each image into memory so the file isn't locked.
- **Videos** play in Microsoft Edge WebView2. The plug-in serves its own small page that embeds YouTube's privacy-enhanced player (`youtube-nocookie.com`). It blocks pop-ups and any navigation away from that page.
- **Picture-in-picture windows** reuse the same image and video controls. They are owned by the Rhino main window, keep their aspect ratio when resized, and move back on screen if the display layout changes.

The parsing, sorting, loading and layout maths live in `Core/`, which has no Rhino or UI code, so it can be unit-tested on its own.

```mermaid
flowchart LR
    Plugin["MediaViewerPlugin<br/>registers the panel on load"] --> Panel
    Command["MediaViewer command"] -->|show / hide| Panel["MediaViewerPanel<br/>docked Rhino panel"]
    Panel --> Image["ZoomableImageControl"]
    Panel --> Video["YouTubePlayerControl<br/>WebView2"]
    Panel -->|Open in Window| PiP["Picture-in-picture windows<br/>owned by Rhino"]
    PiP --> Image
    PiP --> Video
    Video -->|embedded player| YT["youtube-nocookie.com"]
    Image --> Core
    Video --> Core
    PiP --> Core
    subgraph Core["Core/ (no UI, unit-tested)"]
        Catalog["ImageCatalog"]
        Loader["ImageLoader"]
        Viewport["ViewportTransformCalculator"]
        Parser["YouTubeVideoIdParser"]
        Page["YouTubeEmbedPageBuilder"]
        Bounds["WindowBoundsCalculator"]
    end
```

## Tech stack

| Area | Choice |
|---|---|
| Language | C# with nullable reference types |
| Host | Rhino 8 for Windows, RhinoCommon 8.32 |
| UI | Windows Forms |
| Video | Microsoft Edge WebView2 and YouTube's privacy-enhanced embed |
| Build targets | `net8.0-windows` (Rhino 8's default .NET runtime) and `net48` (Rhino 8 started with `/netfx`) |
| Tests | xUnit on .NET 8 |
| CI | GitHub Actions on Windows: build with warnings as errors, tests, format check, Yak package |
| Packaging | Yak, the Rhino Package Manager format |

Built with AI-assisted development. Architecture, review and testing by Dusan.

## Getting started

### Install

1. Download `mediaviewer-<version>-rh8_32-win.yak` from the [latest release](https://github.com/dusancv22/MediaViewer/releases/latest).
2. Drag the file onto an open Rhino 8 window. Rhino installs it through Package Manager.
3. Restart Rhino, then type `MediaViewer` on the command line to show or hide the panel.

You need Windows 10 or later and Rhino 8.32 or later. Video playback also needs the Microsoft Edge WebView2 Runtime, which is included with Windows 11 and is a free download from Microsoft for Windows 10. If it's missing, the video area says so.

### Build from source

Prerequisites:

- Windows 10 or later
- .NET 8 SDK or later (tested with 9.0.101)
- .NET Framework 4.8 developer pack, for the `net48` build (installed with Visual Studio's .NET desktop workload)
- Rhino 8.32 or later for Windows, to run the plug-in and to build the Yak package

Clone and build, in PowerShell:

```powershell
git clone https://github.com/dusancv22/MediaViewer.git
cd MediaViewer
dotnet build MediaViewer.csproj --configuration Release
```

The build writes two plug-ins:

- `bin\Release\net8.0-windows\MediaViewer.rhp`, for Rhino 8's default .NET runtime
- `bin\Release\net48\MediaViewer.rhp`, for Rhino 8 started with `/netfx`

No configuration is needed: there are no environment variables or `.env` file.

To try a build, drag `bin\Release\net8.0-windows\MediaViewer.rhp` onto Rhino 8 and run `MediaViewer`. For debugging, the Visual Studio and VS Code launch profiles in the repository start Rhino 8 with the build folder on its plug-in search path.

To build the installable Yak package (uses Rhino 8's `yak.exe`, or pass `-YakPath`):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-package.ps1
```

The package and its SHA-256 checksum are written to `artifacts\packages\`.

## Tests

```powershell
dotnet test tests\MediaViewer.Core.Tests\MediaViewer.Core.Tests.csproj --configuration Release
```

The xUnit tests cover the code in `Core/` and the project metadata:

- YouTube link parsing, including the link formats that are accepted and rejected
- the embedded player page: privacy-enhanced domain, restricted permissions, rejected IDs
- image ordering, duplicate removal and navigation limits
- image loading: the source file is released, and missing or corrupt files are rejected
- zoom and pan maths, and picture-in-picture window sizing and on-screen recovery
- stable plug-in and panel IDs, a single version number for assembly and package, and the bundled icons

Behaviour inside Rhino (panel layout, playback, window ownership, DPI) is checked by hand with [docs/RHINO_SMOKE_TESTS.md](docs/RHINO_SMOKE_TESTS.md).

To run the full local check (restore, build with warnings as errors, tests, format check and, when Rhino 8 is installed, Rhino's compatibility scanner and the Yak package):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\verify.ps1
```

## Project structure

```text
Core/                 parsing, sorting, image loading and layout maths (no UI)
tests/                xUnit tests for Core/ and project metadata
scripts/              verify.ps1 (full check) and build-package.ps1 (Yak package)
docs/                 release checklist, Rhino smoke tests, improvement plan
Resources/            panel and plug-in icons
Properties/           plug-in metadata and launch profiles
.github/workflows/    CI
*.cs                  plug-in, command, panel, video player and picture-in-picture windows
manifest.yml          Yak package manifest
```

## Status and roadmap

Working today:

- Image viewing, zoom and pan, YouTube playback and picture-in-picture windows for images and video.
- Both builds compile without warnings. The tests, the format check and Rhino's compatibility scanner pass locally. CI repeats the build, tests, format check and Yak package on every push.

Not done yet:

- The full interactive test matrix in [docs/RHINO_SMOKE_TESTS.md](docs/RHINO_SMOKE_TESTS.md) (both runtimes, high DPI, multiple monitors) hasn't been recorded.
- Media Viewer isn't on Rhino Package Manager yet. Publishing it there is planned; until then, install from GitHub Releases.

Limitations:

- Windows only. The plug-in uses Windows Forms and WebView2, so there is no macOS version.
- Rhino 8.32 or later only. Rhino 7 is not supported.
- Videos need an internet connection, and videos whose owners turn off embedding won't play (the panel says why).
- Opening a folder loads the images at its top level, not from subfolders.
- GIFs aren't offered, because the viewer doesn't play animation.

Change history is in [CHANGELOG.md](CHANGELOG.md). Release steps are in [docs/RELEASE_CHECKLIST.md](docs/RELEASE_CHECKLIST.md).

## License

MIT. See [LICENSE](LICENSE).

---

Built by Dusan Cvetković. I build websites and small apps for businesses. [Upwork profile](https://www.upwork.com/freelancers/~0179899f9004c4dd00)
