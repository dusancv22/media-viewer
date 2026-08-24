# Media Viewer Plugin Improvement Plan

## Purpose

This document is the working plan for turning the current Media Viewer Rhino plugin from a functional prototype into a stable, maintainable, and releasable plugin.

The plan covers the complete local implementation, including the five currently uncommitted upgrade files. Work should follow the phases in order unless a blocking discovery requires the plan to be revised.

## Current Baseline

As of August 7, 2026:

- `master` and `origin/master` both point to commit `92a652e`.
- Five files contain uncommitted upgrade work:
  - `ImagePictureInPictureForm.cs`
  - `MediaViewer.csproj`
  - `MediaViewerPanel.cs`
  - `Properties/AssemblyInfo.cs`
  - `VideoPictureInPictureForm.cs`
- The uncommitted work adds approximately 1,052 lines and removes approximately 202 lines.
- Release builds succeed for `net48` and `net7.0-windows`.
- Rhino's .NET compatibility scanner succeeds for the current .NET build.
- The build has seven warnings.
- There are no automated tests or CI workflows.
- Yak package generation currently fails while deserializing `manifest.yml`.
- Interactive behavior has not yet been smoke-tested in Rhino during this review.

## Progress

| Phase | Status | Completed | Notes |
|---|---|---|---|
| Phase 0: Preserve and document the baseline | Complete | 2026-08-07 | Baseline committed on `codex/media-viewer-improvements`; release builds and Rhino compatibility scan pass |
| Phase 1: Test foundation and pure logic extraction | Complete | 2026-08-07 | Added tests and shared YouTube parser, image catalog, and viewport calculations |
| Phase 2: Correct image loading and ownership | Complete | 2026-08-07 | Added transactional unlocked bitmap loading, EXIF orientation, and single-owner disposal |
| Phase 3: Replace both zoom implementations | Complete | 2026-08-07 | Main viewer and image PiP now share fit-relative, pointer-anchored, pan-clamped rendering |
| Phase 4: Modernize YouTube playback | Complete | 2026-08-07 | Replaced IE WebBrowser paths with a shared, restricted WebView2 player and explicit stop/error lifecycle |
| Phase 5: Correct PiP and Rhino window integration | Complete | 2026-08-07 | Added shared Rhino-owned PiP base, keyboard close/navigation, aspect-aware sizing, and monitor recovery |
| Phase 6: Clarify Rhino panel lifecycle | Complete | 2026-08-07 | Registered an explicit system panel, removed the stale singleton/document constructor, and separated plugin/panel IDs |
| Phase 7: Responsive and native-looking UI | Complete | 2026-08-07 | Added DPI-aware responsive layouts, Rhino theme integration, accessible labels/tooltips, context status, and keyboard actions |
| Phase 8: Framework and dependency modernization | Complete | 2026-08-07 | Moved to net8/net48, aligned stable RhinoCommon/WebView2 packages, enabled nullable analysis, and removed all release-build warnings |
| Phase 9: Packaging and metadata repair | Complete | 2026-08-07 | Repaired Yak metadata, consolidated icons, centralized version metadata, and added validated multi-target packaging with SHA-256 output |
| Phase 10: Automation and release readiness | Automated work complete; manual validation pending | 2026-08-07 | Added CI, unified local verification, reproducible checksummed artifacts, release/rollback policy, and a two-runtime Rhino smoke-test matrix |

## Guiding Principles

1. Preserve existing work before refactoring it.
2. Fix correctness and resource ownership before visual polish.
3. Keep every phase buildable and manually testable.
4. Prefer small, reviewable commits with one clear responsibility.
5. Do not combine framework migration, browser migration, and image-rendering redesign in one commit.
6. Keep version, assembly, and package metadata in one source of truth where possible.
7. Add automated coverage for pure logic and use a documented Rhino smoke-test checklist for UI integration.
8. Update this document whenever implementation discoveries change scope or sequencing.

## Target Architecture

The final implementation should separate UI controls from media state and platform integration.

### Proposed components

- `MediaViewerPanel`
  - Coordinates image and video modes.
  - Contains layout and user interaction only.
  - Does not directly own image-decoding, URL-parsing, or HTML-generation logic.
- `ImageCatalog`
  - Stores selected paths and the current index.
  - Provides deterministic natural ordering and safe navigation.
- `ImageLoader`
  - Loads an independent bitmap without locking the source file.
  - Performs transactional replacement so a failed load does not destroy the current image.
- `ZoomableImageControl`
  - Shared by the main viewer and image PiP.
  - Implements fit-to-view, zoom, pan, reset, and image ownership in one place.
- `YouTubeVideoIdParser`
  - Parses and validates supported URL formats using `Uri` and query/path handling.
  - Contains no UI code and is unit tested.
- `YouTubePlayerControl`
  - Hosts WebView2.
  - Owns navigation restrictions, loading, stopping, theming, and error reporting.
- `PictureInPictureFormBase`
  - Provides shared dragging, resizing, ownership, control visibility, and cleanup.
  - Avoids duplicated Win32 calls and polling timers.
- `ThemeService`
  - Maps Rhino/system theme values to viewer colors and control styles.

## Phase 0: Preserve and Document the Baseline

### Tasks

- Create a dedicated improvement branch from the current local state.
- Review the five uncommitted files and commit them as a clearly labeled baseline checkpoint without claiming they are release-ready.
- Record the exact build commands and Rhino version used for validation.
- Add a short `README.md` covering purpose, prerequisites, local build, Rhino launch, and package generation.
- Add a `CHANGELOG.md` starting with the existing `1.0.1` work.

### Acceptance criteria

- All current work is recoverable from Git.
- The working tree is clean before functional refactoring begins.
- Both current targets still build from a fresh checkout.
- Known warnings and packaging failure are documented rather than hidden.

## Phase 1: Test Foundation and Pure Logic Extraction

### Tasks

- Add a test project compatible with the selected target framework.
- Extract `YouTubeVideoIdParser` from `MediaViewerPanel` and `VideoUrlDialog`.
- Extract deterministic image-path ordering and navigation into `ImageCatalog`.
- Add a pure viewport-transform calculator for fit, zoom, pan, and clamping calculations.
- Add a version-consistency test covering project, assembly, and Yak metadata.
- Remove the unused `VideoUrlDialog` after its useful behavior is covered elsewhere.

### Required tests

- Standard `youtube.com/watch?v=` URLs.
- Short `youtu.be/` URLs.
- `/shorts/`, `/embed/`, mobile, and privacy-enhanced YouTube URLs.
- Query strings where `v` is not the first parameter.
- Raw 11-character video IDs.
- Invalid hosts, invalid IDs, null, empty, and whitespace input.
- Empty image catalogs and boundary navigation.
- Natural ordering across names such as `image2.jpg` and `image10.jpg`.
- Fit rectangles for portrait, landscape, square, and extreme aspect ratios.
- Zoom anchoring and pan clamping.

### Acceptance criteria

- All extracted logic is UI-independent and unit tested.
- Duplicate URL-parsing implementations are removed.
- Tests run with one documented command and fail the build when logic regresses.

## Phase 2: Correct Image Loading and Ownership

### Tasks

- Implement `ImageLoader` using a stream-and-clone approach so displayed images do not lock source files.
- Load a new image completely before replacing and disposing the current image.
- Update the current image index only after a successful load.
- Define one owner for every `Image` or `Bitmap` instance.
- Remove duplicate disposal paths between `PictureBox.Image` and `originalImage`.
- Ensure disposal cannot throw away the original exception or skip `base.Dispose`.
- Decide how animated GIF files are handled:
  - support animation correctly, or
  - remove GIF from the advertised filter and document the limitation.
- Apply EXIF orientation when appropriate.
- Add graceful handling for corrupt, missing, inaccessible, and very large files.

### Acceptance criteria

- Displayed source files can be renamed or deleted after loading.
- A failed navigation attempt leaves the previous image visible and valid.
- Repeated navigation and PiP creation do not produce increasing GDI handle or memory usage.
- Closing the panel and every PiP window releases all owned images.

## Phase 3: Replace Both Zoom Implementations

### Tasks

- Create one reusable `ZoomableImageControl`.
- Base all zoom levels on the fit-to-view rectangle rather than native pixel dimensions.
- Zoom toward the mouse pointer.
- Clamp zoom to a documented range.
- Clamp panning while allowing intentional inspection of image edges.
- Reset zoom and pan when the image changes.
- Support mouse wheel, keyboard shortcuts, and an explicit reset action.
- Remove the second `PictureBox.Paint` rendering path in image PiP.
- Use the same control and behavior in the main viewer and image PiP.

### Acceptance criteria

- The first zoom step never jumps from fit-to-window to native resolution.
- Portrait and high-resolution images behave consistently.
- No fitted image remains painted beneath the zoomed image.
- Main-view and PiP zoom behavior is identical.
- Panning cannot permanently lose the image outside the viewport.

## Phase 4: Modernize YouTube Playback

### Tasks

- Replace the legacy WinForms `WebBrowser` control with WebView2.
- Introduce `YouTubePlayerControl` to centralize player initialization and lifecycle.
- Restrict navigation to approved YouTube embed origins.
- Use privacy-enhanced embedding where practical.
- Remove unnecessary iframe permissions.
- Provide visible loading and playback-error states.
- Stop or unload playback when switching to image mode.
- Avoid reloading the video merely to change the surrounding theme.
- Ensure closing video PiP stops playback and releases browser resources.
- Decide how the WebView2 runtime prerequisite is detected and communicated.

### Acceptance criteria

- Supported YouTube URLs play in both the main panel and PiP.
- Switching to image mode stops hidden audio and video.
- Invalid or unavailable videos produce a clear in-panel error.
- Browser navigation cannot escape to arbitrary top-level pages.
- Repeatedly opening and closing video PiP does not leak browser processes or controls.

## Phase 5: Correct PiP and Rhino Window Integration

### Tasks

- Make PiP forms owned by Rhino's main window instead of globally topmost.
- Remove foreground-window polling timers and duplicated z-order P/Invoke code where ownership provides the required behavior.
- Verify behavior with Rhino dialogs, floating panels, multiple monitors, minimize/restore, and application switching.
- Consolidate shared PiP behavior in `PictureInPictureFormBase` or a composition helper.
- Add Escape-to-close and reliable keyboard focus behavior.
- Keep PiP windows recoverable after display-resolution or monitor changes.
- Decide whether image PiP should preserve the source image aspect ratio rather than forcing a 16:9 window.

### Acceptance criteria

- PiP stays above Rhino but does not cover unrelated applications.
- Rhino dialogs do not incorrectly push PiP behind the application.
- No polling timer is required for normal ownership behavior.
- PiP remains draggable, resizable, closable, and visible across monitor changes.

## Phase 6: Clarify Rhino Panel Lifecycle

### Tasks

- Decide explicitly between:
  - a system-wide Media Viewer panel shared across documents, or
  - independent per-document panels.
- Register the chosen `PanelType` explicitly.
- Remove the unused or misleading static `MediaViewerPanelHost.Instance` implementation.
- Give the panel type a GUID distinct from the plugin GUID.
- Use `typeof(MediaViewerPanelHost).GUID` instead of repeating a hard-coded identifier.
- If per-document behavior is retained, store and use the document serial number and dispose document-specific state correctly.

### Recommended decision

Use a `PanelType.System` panel unless media selections are intentionally associated with individual Rhino documents. The current behavior and feature purpose appear application-wide rather than document-specific.

### Acceptance criteria

- Panel lifetime is deliberate and documented.
- Opening, closing, switching documents, and reopening the panel do not create stale instances.
- Plugin and panel identifiers are stable and distinct.

## Phase 7: Responsive and Native-Looking UI

### Tasks

- Replace manual control coordinates with `TableLayoutPanel`, `FlowLayoutPanel`, or an equivalent responsive layout.
- Establish a sensible minimum panel width and a compact layout for narrow panels.
- Follow Rhino's current theme automatically.
- Remove video reloads from theme switching.
- Add tooltips and accessible names to icon-only and color-only controls.
- Add keyboard navigation and visible focus states.
- Show useful context such as filename, image index/count, and zoom percentage.
- Replace ambiguous controls such as `PiP` and unlabeled theme swatches with clearer UI.
- Ensure correct behavior at 100%, 125%, 150%, and 200% Windows scaling.
- Consider a toolbar-style visual hierarchy rather than placing every action in one row.

### Acceptance criteria

- Controls do not overlap at supported panel sizes.
- The UI remains usable under high-DPI scaling.
- All actions are discoverable without relying only on color or hover.
- Theme changes do not interrupt active media.

## Phase 8: Framework and Dependency Modernization

### Tasks

- Replace `net7.0-windows` with `net8.0-windows` for Rhino 8.
- Retain `net48` only if Rhino 8's .NET Framework fallback remains a supported product requirement.
- Consider a separate `net10.0-windows` target when Rhino 9 support is introduced.
- Align `System.*` package versions with each target framework.
- Remove explicit framework packages that are unnecessary under Windows Desktop targeting.
- Remove `UseWPF` and WPF references unless the UI is deliberately migrated to WPF.
- Enable nullable reference analysis and address warnings incrementally.
- Remove unused members, imports, constants, and stale comments.
- Normalize encoding, line endings, and trailing whitespace.

### Acceptance criteria

- Release builds complete without framework-support warnings.
- Rhino compatibility scanning succeeds for every shipped target.
- Output directories contain only required runtime files.
- No unused UI framework is enabled.

## Phase 9: Packaging and Metadata Repair

### Tasks

- Remove the invalid Grasshopper dependency from `manifest.yml`.
- Replace the remote icon URL with a bundled PNG or JPEG using the supported Yak `icon` field.
- Update the manifest description and keywords for image and YouTube functionality.
- Keep version metadata synchronized across the project, assembly, and manifest.
- Remove placeholder contact information before publishing.
- Remove or consolidate orphaned and duplicated icon files.
- Correct `Properties/launchSettings.json` to valid JSON.
- Create a repeatable multi-target Yak staging/build script with this structure:
  - `manifest.yml`
  - package icon and license
  - `net48/` output when supported
  - `net8.0/` output
- Validate the generated package contents before publishing.

### Acceptance criteria

- `yak build` succeeds from a clean checkout.
- The package contains only required binaries, metadata, license, and icon assets.
- Rhino Package Manager displays the correct name, description, version, icon, and compatibility.
- Installation and removal work on a clean Rhino profile.

## Phase 10: Automation and Release Readiness

### Tasks

- Add CI for restore, build, tests, formatting checks, and package construction.
- Treat new compiler warnings as failures after the existing warning backlog is removed.
- Add a release checklist and semantic versioning policy.
- Add a smoke-test matrix for supported Rhino/runtime combinations.
- Produce checksums and retain built package artifacts in releases.
- Document rollback and package-yanking procedures.

### Required Rhino smoke tests

- Open and close the panel repeatedly.
- Switch between multiple Rhino documents.
- Select one image, multiple images, and a large folder.
- Navigate forward and backward at catalog boundaries.
- Load corrupt, missing, locked, portrait, panoramic, transparent, and high-resolution images.
- Zoom, pan, reset, resize, and change DPI/monitor placement.
- Open multiple image and video PiP windows.
- Switch applications and open Rhino modal/floating windows while PiP is visible.
- Load every supported YouTube URL form.
- Switch modes while video is playing and confirm playback stops.
- Change Rhino theme while image/video content is active.
- Close Rhino with PiP windows open and verify clean shutdown.
- Install, update, and uninstall through the generated Yak package.

### Acceptance criteria

- CI is green from a clean checkout.
- All automated tests pass.
- All required smoke-test cases are recorded as passing for each supported runtime.
- The Yak package installs and runs without manual file copying.
- There are no known high-severity defects at release time.

## Suggested Commit Sequence

1. `chore: preserve local 1.0.1 upgrade baseline`
2. `test: add parser catalog and viewport test foundation`
3. `fix: make image loading transactional and release source files`
4. `refactor: share zoomable image control between panel and pip`
5. `refactor: replace legacy browser with webview2 player`
6. `fix: tie picture-in-picture windows to rhino ownership`
7. `refactor: clarify panel lifecycle and identifiers`
8. `ui: add responsive rhino-themed accessible layout`
9. `build: move rhino 8 target to net8 and align dependencies`
10. `build: repair yak packaging and metadata`
11. `ci: automate build tests compatibility and package validation`

Each commit should build independently. Functional commits should include relevant tests or an explicit smoke-test record.

## Definition of Done

The improvement project is complete when:

- Source images are never unintentionally locked.
- Image replacement and navigation are transactional and leak-free.
- Main viewer and PiP use one correct zoom/pan implementation.
- YouTube playback uses WebView2 and stops when hidden or closed.
- PiP behaves as a Rhino-owned window without global topmost polling.
- Panel lifecycle and identifiers are explicit and correct.
- The UI is responsive, DPI-aware, accessible, and Rhino-theme-aware.
- Supported target frameworks are current and warning-free.
- Automated tests cover extracted logic and critical regressions.
- CI builds and validates every supported target.
- Yak packaging succeeds from a clean checkout.
- The package passes the complete Rhino smoke-test matrix.
- Documentation and release metadata match the shipped behavior.

## Decision Log

Record decisions here as implementation proceeds.

| Date | Decision | Reason | Impact |
|---|---|---|---|
| 2026-08-07 | Begin with a written stabilization and modernization plan | The local upgrade is substantial but uncommitted and contains intertwined correctness, UI, and release concerns | Work will proceed in isolated, verifiable phases |
| 2026-08-07 | Keep pure logic in the main plugin source tree and link it into the test project | Avoid adding another runtime assembly to the Rhino/Yak package while still testing the exact production source | `Core/` is compiled into the plugin and linked into `MediaViewer.Core.Tests` |
| 2026-08-07 | Stop advertising GIF support | The current rendering model cannot preserve animation without retaining additional stream state | File selection is limited to JPG, JPEG, PNG, and BMP until animation is deliberately implemented |
| 2026-08-07 | Make `ZoomableImageControl` the sole owner of its assigned image | A single ownership boundary prevents duplicate disposal and keeps rendering behavior identical across surfaces | Main viewer and image PiP transfer loaded bitmaps to the shared control |
| 2026-08-07 | Use the Evergreen WebView2 Runtime and fail visibly when it is absent | Rhino 8's supported Windows environment normally includes the runtime, while an in-panel diagnostic is safer than bundling a fixed browser runtime | The NuGet SDK and native loaders ship with the plugin; users need the Evergreen runtime installed |
| 2026-08-07 | Serve the embed shell from an intercepted HTTPS app origin | YouTube now expects a referrer or equivalent client identity, and `NavigateToString` has an opaque origin | The player exposes only `https://app.media-viewer.invalid/player`, blocks other top-level navigation, and embeds through `youtube-nocookie.com` |
| 2026-08-07 | Make PiP forms owned by Rhino rather than globally topmost | Native ownership provides the intended z-order and minimize/restore behavior without foreground polling | Both PiP forms use `ShowOwnedByRhino`; topmost state and 200/500 ms z-order timers were removed |
| 2026-08-07 | Size image PiP to the source image aspect ratio | Image PiP is an inspection surface and should not waste space or imply a video-shaped canvas | Navigating between differently shaped images updates the aspect-preserving window size; video PiP remains 16:9 |
| 2026-08-07 | Register Media Viewer as a `PanelType.System` panel | Media selection and playback are application tools, not Rhino-document state | One Rhino-owned panel instance serves all documents, with no document serial or manual singleton lifecycle |
| 2026-08-07 | Follow Rhino appearance colors instead of keeping plugin-specific theme swatches | A panel should change with its host application and color-only controls were not accessible | `RhinoApp.AppSettingsChanged` reapplies Rhino paint colors without reloading media; manual light/dark swatches were removed |
| 2026-08-07 | Use auto-sized layout containers with a 340×240 logical minimum | Fixed coordinates overlapped at narrow widths and did not scale reliably | Toolbar rows grow/wrap with DPI, while long media status text ellipsizes before action buttons overlap |
| 2026-08-07 | Target `net8.0-windows` plus `net48` for Rhino 8 | Rhino 8.20+ defaults to .NET 8, while Rhino 8 on Windows still offers an optional .NET Framework fallback | Modern users get the supported LTS runtime; one compatibility build remains without carrying .NET 7 warnings |
| 2026-08-07 | Defer `net10.0-windows` until Rhino 9 is in scope | The current release and smoke-test matrix target Rhino 8, and Rhino 9 has a separate runtime/support lifecycle | The project stays focused on two verified Rhino 8 distributions; Rhino 9 support will be a deliberate later release |
| 2026-08-07 | Load the panel icon directly from the existing embedded resource | The generated `.resx` wrapper required `System.Resources.Extensions` and several transitive compatibility assemblies in `net48` | Both release targets now contain only the plugin, WebView2 host assemblies/loaders, and normal build metadata |
| 2026-08-07 | Use the project version as the single release version source | SDK-generated assembly attributes and Yak's `$version` expansion remove two manually synchronized copies | Changing `<Version>` updates assembly and package metadata; automated tests and archive validation guard the pipeline |
| 2026-08-24 | Preserve the original How to Rhino logo assets | The packaging refactor replaced established artwork without an explicit product decision, then initially misidentified a template hammer as the original icon | The original 16px/24px ICO resources serve Rhino and the original manifest's 32px PNG ships with Yak |
| 2026-08-07 | Let Yak infer the Rhino 8.32 Windows distribution | The stable RhinoCommon reference is 8.32 and a lower compatibility claim would not be verified by the referenced SDK | Packages are tagged `rh8_32-win`; broader Rhino 8 support requires a deliberate lower-SDK compatibility release |
| 2026-08-07 | Build release candidates in CI but require human approval to publish | Compilation and packaging are deterministic, while Rhino UI behavior and public package publication require desktop validation and credentials | Every push produces a verified checksummed Yak artifact; the release checklist gates tagging and `yak push` on recorded smoke tests |
