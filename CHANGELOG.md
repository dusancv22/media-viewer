# Changelog

All notable changes to Media Viewer will be documented in this file.

The project intends to follow Semantic Versioning once the stabilization work reaches a releasable state.

## 2.0.0 - 2026-12-03

### Public repository preparation

#### Changed

- Set the version to 2.0.0.
- Renamed the Yak package to `media-viewer` and pointed its project link to the GitHub repository.
- Rewrote the README for people evaluating the project, with install, build, test and architecture sections.
- Replaced the text-based architecture diagram with a designed image, built from `docs/diagrams/architecture.html`.
- Changed the copyright holder in `LICENSE` to Dusan Cvetković.
- Removed the contact email from the plugin details that Rhino displays.
- Moved the internal improvement plan to `docs/PLUGIN_IMPROVEMENT_PLAN.md`.
- Extended `.gitignore` to cover environment files, local AI-tool settings, virtual environments and release archives.
- Added README screenshots, a demo GIF and a social preview image, captured in Rhino 8.37.
- Recorded the results of a scripted smoke-test run inside Rhino 8.37 in `docs/RHINO_SMOKE_TESTS.md`.

### Fixes from testing inside Rhino

#### Fixed

- YouTube playback failed to start inside Rhino 8 with "Method not found: CoreWebView2Profile.add_Deleted". Rhino loads its own WebView2 Core 1.0.1938.49 before any plug-in, and the bundled WinForms WebView2 control (1.0.4078.44), or one loaded first by another plug-in, needed a newer Core. The player now hosts Rhino's WebView2 Core directly through `CoreWebView2Controller`, the WinForms wrapper is no longer used or shipped, and the WebView2 package is pinned to 1.0.1938.49.
- The video player's WebView2 data folder defaulted to Rhino's install folder, which is not writable ("Access is denied"). Browser data now lives in `%LOCALAPPDATA%\MediaViewer\WebView2`.
- If the WebView2 browser process ends, the player reports it and the next load starts a new browser without restarting Rhino. The package build now checks that the bundled WebView2 Core matches the referenced version.

#### Known issues

- Closing the panel discards its content; it reopens empty.
- After a blocked navigation inside the player, the "blocked" message is replaced by "The YouTube player page could not be loaded. Check your internet connection."
- A corrupt image file reports GDI+'s "Parameter is not valid." rather than a plain explanation.
- The .NET Framework 4.8 runtime, high-DPI scaling, theme switching and modal dialogs over PiP windows have not been tested inside Rhino.

### Baseline preserved on 2026-08-07

The existing local upgrade was preserved as the starting point for the stabilization and modernization project. This baseline builds but is not considered production-ready.

#### Added

- Zooming and panning in the main image viewer.
- Zoom controls in image picture-in-picture mode.
- Additional image and video PiP validation and error reporting.
- Rhino-aware PiP z-order behavior.
- Updated plugin descriptions covering images and YouTube videos.
- Automated tests for YouTube parsing, image catalog behavior, viewport transforms, and version consistency.
- Shared UI-independent components for YouTube parsing, natural image ordering, navigation, and viewport calculations.
- A shared WebView2-based YouTube player with visible loading, runtime, network, and playback-error states.
- Automated coverage for secure YouTube embed-page generation.
- Shared picture-in-picture window behavior and automated monitor-bounds calculations.
- Automated metadata checks for stable, distinct plugin/panel IDs and the intended system-wide panel registration.
- Responsive, DPI-scaled toolbar layouts with media context, tooltips, and accessible control names.
- Nullable reference analysis across production and test code.
- A repeatable multi-target Yak packaging script with archive validation and SHA-256 output.
- The original How to Rhino logo bundled locally for Package Manager.
- GitHub Actions verification for warning-free builds, tests, formatting, and reproducible Yak construction.
- A unified local verification script plus release, rollback, and Rhino smoke-test checklists.

#### Changed

- Expanded YouTube URL support to include shorts, embed, live, mobile, privacy-enhanced, and reordered-query URLs.
- Image folders and multi-file selections now use deterministic natural filename ordering.
- Image loading now creates independently owned bitmaps and releases source files immediately.
- Image navigation replaces the current image and commits its index only after a successful load.
- EXIF orientation is applied while loading supported image files.
- Removed GIF from the supported file picker because the viewer does not preserve animation.
- Removed the unused legacy video URL dialog.
- Main-view and image-PiP rendering now use one shared zoomable image control.
- Zoom levels are calculated relative to the fit-to-view rectangle instead of native image dimensions.
- Mouse-wheel zoom remains anchored to the pointer and panning is clamped to reachable image edges.
- YouTube embeds now use the privacy-enhanced `youtube-nocookie.com` origin and a restricted permission set.
- Main-panel and video-PiP playback now share one browser lifecycle implementation.
- Theme changes update the player background without reloading the active video.
- Image PiP now follows each source image's aspect ratio instead of forcing 16:9.
- PiP movement, aspect-preserving resize, close behavior, overlay visibility, and display recovery now share one base implementation.
- Image PiP supports Left/Right navigation, +/- zoom, 0-to-fit, and Escape-to-close keyboard actions.
- The Media Viewer panel is now explicitly application-wide and shared across Rhino documents.
- The panel follows Rhino's live panel, text, button, border, hover, and edit-field colors automatically.
- Image context now shows the filename, position in the selection, and current fit-relative zoom percentage.
- Ambiguous `PiP`, color swatches, and `1:1`/reset labels were replaced with explicit window, theme, and fit behavior.
- Main image viewing supports Left/Right navigation, +/- zoom, 0-to-fit, and Ctrl+O/Ctrl+Shift+O open shortcuts.
- The primary Rhino 8 target moved from unsupported `net7.0-windows` to `net8.0-windows`; `net48` remains for Rhino 8's optional compatibility runtime.
- RhinoCommon moved to stable `8.32.26160.13001` and WebView2 to stable `1.0.4078.44`.
- Project metadata is now the single version source for generated assembly attributes and Yak's `$version` expansion.
- Yak metadata now describes both image and YouTube functionality and uses a bundled icon.
- New compiler warnings fail verification; NuGet feed availability warnings remain visible but do not mask compiler diagnostics.

#### Fixed

- Panel construction no longer runs navigation-button layout before its controls exist, which caused Rhino to display an empty container.
- Rhino now resolves the embedded multi-size panel icon through its assembly-resource registration API.
- Restored the original 16px and 24px How to Rhino icons after the packaging refactor unintentionally replaced them.
- Removed duplicate image-disposal paths in image PiP.
- Failed image loads no longer advance the selected image index.
- Removed duplicate image painting in PiP and the large-image jump on the first zoom step.
- Switching to image mode now unloads the video page so hidden playback cannot continue.
- Closing video PiP now stops playback and disposes the WebView2 control.
- Top-level browser navigation and pop-up windows are blocked.
- PiP windows are owned by Rhino and no longer use global topmost state or foreground-window polling.
- PiP bounds are recovered when the display configuration changes.
- Removed the unused manually-created panel singleton and the misleading document-serial constructor.
- The panel now has a stable GUID distinct from the plugin GUID, and all panel operations derive it from the host type.
- Loading a new image selection is transactional, so an unreadable first file no longer discards the current catalog.
- Selecting an empty or unreadable folder now preserves the current image selection and reports the problem clearly.
- Removed WPF project references, unused plugin/command singleton members, stale imports, and legacy generated resource wrappers.
- Release outputs no longer carry unused WPF, XML documentation, .NET 9 compatibility assemblies, or copied icon folders.
- Removed the invalid Grasshopper dependency, unsupported manifest platform object, placeholder phone number, and duplicate single-size icons.

#### Known issues

- Superseded by the testing inside Rhino recorded above and in `docs/RHINO_SMOKE_TESTS.md`.

See [docs/PLUGIN_IMPROVEMENT_PLAN.md](docs/PLUGIN_IMPROVEMENT_PLAN.md) for the implementation roadmap and release criteria.

## 1.0.1 - 2025-02-26

### Added

- YouTube URL viewing in the Rhino panel.
- Image and video picture-in-picture modes.
- Movable and resizable PiP windows.
- Image navigation controls.
- Light and dark theme swatches.
- Rhino panel and plugin icons.
- Yak manifest and MIT license.

### Fixed

- Video PiP window dragging.
- Plugin version in `manifest.yml`.

## 1.0.0 - 2025-02-19

### Added

- Initial working Rhino image-viewer panel.
- Local image selection and display.
- Initial plugin icon and project metadata.
