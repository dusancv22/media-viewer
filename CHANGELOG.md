# Changelog

All notable changes to Media Viewer will be documented in this file.

The project intends to follow Semantic Versioning once the stabilization work reaches a releasable state.

## Unreleased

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

#### Fixed

- Removed duplicate image-disposal paths in image PiP.
- Failed image loads no longer advance the selected image index.
- Removed duplicate image painting in PiP and the large-image jump on the first zoom step.

#### Known issues

- Yak package generation fails with the current manifest.
- Image loading can lock source files and has unsafe disposal paths.
- Main-view and PiP zoom calculations are inconsistent.
- Hidden YouTube playback can continue after switching to image mode.
- The legacy WinForms `WebBrowser` control is still used.
- The .NET 7 target is out of support and conflicts with .NET 9 package references.
- There are no automated tests or CI workflows.

See [PLUGIN_IMPROVEMENT_PLAN.md](PLUGIN_IMPROVEMENT_PLAN.md) for the implementation roadmap and release criteria.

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
