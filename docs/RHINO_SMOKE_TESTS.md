# Rhino Smoke-Test Matrix

Complete this matrix before publishing. Automated builds cannot prove browser playback, panel layout, window ownership, DPI behavior, or installation lifecycle inside Rhino.

## Latest run

3 December 2026, on the 2.0.0 package built from `public-release`, in Rhino 8.37 with its default .NET runtime. The tests were driven by script through a Rhino connection: each step calls the same code the panel's buttons call, then checks the panel's state, the YouTube player's state, or the Win32 window attributes. Rows that need a person's hands, or that would change shared Rhino settings, are marked `Not run`. The .NET Framework 4.8 runtime was not tested.

This run found two WebView2 bugs that stopped YouTube playback inside Rhino. Both are fixed in 2.0.0 (see `CHANGELOG.md`), and the YouTube rows below were run on the fixed build.

## Test environments

| Environment | Rhino build | Runtime | WebView2 runtime | DPI/monitors | Tester/date | Result |
|---|---|---|---|---|---|---|
| Primary | 8.37.26307.15001 | .NET (8 build on Rhino's .NET 10.0.2 runtime) | 158.0.4370.45 | 100%, two monitors | Scripted run, 2026-12-03 | Partial: see rows |
| Compatibility | 8.32 or later | .NET Framework 4.8 | Record version | 100%, one monitor |  | Not run |
| DPI/multi-monitor | 8.37.26307.15001 | .NET | 158.0.4370.45 | 100% only, two monitors | Scripted run, 2026-12-03 | Partial: 150-200% not run |

Use `Pass`, `Fail`, `Partial`, `Not run`, or `N/A` in the result columns and add a short note or issue link for every failure.

## Panel and lifecycle

| Test | .NET 8 | .NET Framework 4.8 | Notes |
|---|---|---|---|
| Install the Yak package into a clean Rhino profile | Pass | Not run | Installed with `yak install` into an existing profile, not a clean one. Rhino loaded 2.0.0 from the package. |
| Open, close, and reopen the Media Viewer panel repeatedly | Pass | Not run | Three cycles through the `MediaViewer` command's code path. Closing the panel discards its content, so it reopens empty. |
| Switch between multiple Rhino documents; confirm one application-wide panel | Pass | Not run | After a new document and reopening a file, the same panel still showed its three images. |
| Close Rhino with image and video PiP windows open; confirm clean shutdown | Pass | Not run | Exited with two image windows and one playing video window open. No crash or hang events, no WebView2 processes left. |
| Upgrade from the prior package, then uninstall cleanly | Partial | Not run | A local 1.0.1 build was removed with `yak uninstall` and 2.0.0 installed. An in-place upgrade through Package Manager and uninstalling 2.0.0 were not run. |

## Images

| Test | .NET 8 | .NET Framework 4.8 | Notes |
|---|---|---|---|
| Open one image, multiple selected images, and a folder | Partial | Not run | One and several files load. The selection was set by script, so the file and folder dialogs were not exercised. |
| Verify natural order and navigation at both catalog boundaries | Pass | Not run | `view-1`, `view-2`, `view-10` sort naturally. Previous at the first image and Next at the last stay put. |
| Load portrait, panoramic, transparent, and high-resolution images | Pass | Not run | 800x1600, 3200x800, transparent 1200x1200 and 6000x4000 PNGs load. |
| Attempt corrupt, missing, inaccessible, and locked files; retain the prior image | Pass | Not run | Corrupt, missing and locked files each show "Image Error" and keep the prior image. The corrupt-file text is GDI+'s "Parameter is not valid.", and the locked-file text includes the full path. A permission-denied file was not tested. |
| Rename or delete a displayed source file to confirm it is not locked | Pass | Not run | The displayed file was renamed and then deleted. |
| Zoom toward the pointer, pan to every edge, fit, resize, and use keyboard shortcuts | Partial | Not run | `+`, `-` and `0` work, Fit appears when zoomed, and drag-panning clamps at the image edge (simulated mouse events). Wheel zoom toward the pointer and window resizing were not checked by hand. |
| Open multiple image PiP windows and navigate images of different aspect ratios | Pass | Not run | Two windows at 4:1 and 1:2. Right, `+`, `0` and Esc work inside the window, and it reshapes to each image. |

## YouTube and WebView2

| Test | .NET 8 | .NET Framework 4.8 | Notes |
|---|---|---|---|
| Play watch, youtu.be, shorts, embed, live, mobile, and privacy-enhanced URLs | Pass | Not run | All seven load in 0.6 to 1.0 s and play (muted for the test), with another plug-in's newer WebView2 WinForms assembly loaded first. The build before the fix failed this row. |
| Reject invalid hosts and malformed IDs with a clear in-panel message | Pass | Not run | Four of four rejected, but with a message box ("Enter a valid YouTube URL or 11-character video ID."), not an in-panel message. The playing video is unaffected. |
| Verify loading, unavailable-video, offline, and missing-runtime states | Partial | Not run | The loading message and the unavailable-video error appear in the panel. Offline and missing-runtime states were not tested. |
| Switch to image mode during playback and confirm audio/video stops | Pass | Not run | The player page is unloaded when switching. Checked through the player's state; audio was not listened to. |
| Open and close video PiP repeatedly; confirm playback and browser processes stop | Pass | Not run | Three cycles: the video plays, and after closing, the WebView2 process count returns to its earlier value. Closing the docked panel during playback also stops its video. |
| Attempt top-level navigation and pop-ups; confirm the player cannot escape | Pass | Not run | Navigation is cancelled and pop-ups are blocked; the page stays on the player. The "blocked" message is then replaced by "The YouTube player page could not be loaded. Check your internet connection." |
| End the WebView2 browser process during playback, then load the video again | Pass | Not run | The panel says the player stopped unexpectedly; resizing, hiding, theming and focusing afterwards cause no errors; loading again plays the video in the same Rhino session. |

## UI, theme, DPI, and PiP ownership

| Test | .NET 8 | .NET Framework 4.8 | Notes |
|---|---|---|---|
| Resize the docked panel from minimum width through a wide layout | Not run | Not run | Needs dragging the panel by hand. |
| Test at 100%, 125%, 150%, and 200% Windows scaling where available | Partial | Not run | 100% only. |
| Change Rhino light/dark theme while image and video content are active | Not run | Not run | Would change the shared Rhino appearance settings. |
| Verify tooltips, accessible names, focus indicators, and keyboard-only operation | Partial | Not run | All nine buttons and fields have a tooltip and an accessible name. Focus indicators and keyboard-only use were not checked by hand. |
| Switch applications; PiP stays above Rhino but not unrelated applications | Pass | Not run | Checked by window attributes: PiP windows are owned by the Rhino main window and are not topmost. |
| Open Rhino modal dialogs and floating panels while PiP is visible | Not run | Not run | Needs manual interaction. |
| Move PiP across monitors, change display configuration, minimize, and restore Rhino | Pass | Not run | Stays on the second monitor; hides while Rhino is minimized and returns on restore; comes back on screen after a display-change message (simulated, not a real monitor change). |
