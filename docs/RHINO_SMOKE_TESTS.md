# Rhino Smoke-Test Matrix

Complete this matrix before publishing. Automated builds cannot prove browser playback, panel layout, window ownership, DPI behavior, or installation lifecycle inside Rhino.

## Test environments

| Environment | Rhino build | Runtime | WebView2 runtime | DPI/monitors | Tester/date | Result |
|---|---|---|---|---|---|---|
| Primary | 8.32 or later | .NET 8 | Record version | 100%, one monitor |  | Not run |
| Compatibility | 8.32 or later | .NET Framework 4.8 | Record version | 100%, one monitor |  | Not run |
| DPI/multi-monitor | 8.32 or later | .NET 8 | Record version | 150-200%, two monitors |  | Not run |

Use `Pass`, `Fail`, or `N/A` in the result columns and add a short note or issue link for every failure.

## Panel and lifecycle

| Test | .NET 8 | .NET Framework 4.8 | Notes |
|---|---|---|---|
| Install the Yak package into a clean Rhino profile | Not run | Not run | |
| Open, close, and reopen the Media Viewer panel repeatedly | Not run | Not run | |
| Switch between multiple Rhino documents; confirm one application-wide panel | Not run | Not run | |
| Close Rhino with image and video PiP windows open; confirm clean shutdown | Not run | Not run | |
| Upgrade from the prior package, then uninstall cleanly | Not run | Not run | |

## Images

| Test | .NET 8 | .NET Framework 4.8 | Notes |
|---|---|---|---|
| Open one image, multiple selected images, and a folder | Not run | Not run | |
| Verify natural order and navigation at both catalog boundaries | Not run | Not run | |
| Load portrait, panoramic, transparent, and high-resolution images | Not run | Not run | |
| Attempt corrupt, missing, inaccessible, and locked files; retain the prior image | Not run | Not run | |
| Rename or delete a displayed source file to confirm it is not locked | Not run | Not run | |
| Zoom toward the pointer, pan to every edge, fit, resize, and use keyboard shortcuts | Not run | Not run | |
| Open multiple image PiP windows and navigate images of different aspect ratios | Not run | Not run | |

## YouTube and WebView2

| Test | .NET 8 | .NET Framework 4.8 | Notes |
|---|---|---|---|
| Play watch, youtu.be, shorts, embed, live, mobile, and privacy-enhanced URLs | Not run | Not run | |
| Reject invalid hosts and malformed IDs with a clear in-panel message | Not run | Not run | |
| Verify loading, unavailable-video, offline, and missing-runtime states | Not run | Not run | |
| Switch to image mode during playback and confirm audio/video stops | Not run | Not run | |
| Open and close video PiP repeatedly; confirm playback and browser processes stop | Not run | Not run | |
| Attempt top-level navigation and pop-ups; confirm the player cannot escape | Not run | Not run | |

## UI, theme, DPI, and PiP ownership

| Test | .NET 8 | .NET Framework 4.8 | Notes |
|---|---|---|---|
| Resize the docked panel from minimum width through a wide layout | Not run | Not run | |
| Test at 100%, 125%, 150%, and 200% Windows scaling where available | Not run | Not run | |
| Change Rhino light/dark theme while image and video content are active | Not run | Not run | |
| Verify tooltips, accessible names, focus indicators, and keyboard-only operation | Not run | Not run | |
| Switch applications; PiP stays above Rhino but not unrelated applications | Not run | Not run | |
| Open Rhino modal dialogs and floating panels while PiP is visible | Not run | Not run | |
| Move PiP across monitors, change display configuration, minimize, and restore Rhino | Not run | Not run | |
