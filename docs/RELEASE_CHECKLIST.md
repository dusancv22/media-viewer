# Media Viewer Release Checklist

Use this checklist for every public or test-channel release. Do not reuse a version that has already been uploaded to a Yak server.

## Version policy

Media Viewer follows Semantic Versioning:

- Patch (`1.0.x`): backwards-compatible bug, security, packaging, or documentation fixes.
- Minor (`1.x.0`): backwards-compatible features or meaningful UI improvements.
- Major (`x.0.0`): intentional breaking changes to commands, supported Rhino/runtime versions, settings, or user workflows.

The `<Version>` property in `MediaViewer.csproj` is the only version value to edit. SDK-generated assembly metadata and Yak's `$version` placeholder derive from it.

## Prepare

- [ ] Choose the release version and update `<Version>` in `MediaViewer.csproj`.
- [ ] Move the relevant `CHANGELOG.md` entries from `Unreleased` into a dated version section.
- [ ] Confirm the supported Rhino/runtime matrix in `README.md` and `docs/RHINO_SMOKE_TESTS.md`.
- [ ] Confirm the working tree contains only intentional release changes.
- [ ] Run `& .\scripts\verify.ps1 -RequireRhinoTools` on a Windows machine with Rhino 8 installed.
- [ ] Confirm CI is green and download its `mediaviewer-yak` artifact.
- [ ] Compare the CI package checksum with the locally produced package when both are retained.

## Validate in Rhino

- [ ] Install the generated `.yak` into a clean Rhino test profile.
- [ ] Complete every applicable row in `docs/RHINO_SMOKE_TESTS.md` for .NET 8.
- [ ] Complete every applicable row in `docs/RHINO_SMOKE_TESTS.md` for .NET Framework 4.8.
- [ ] Confirm Package Manager shows the expected name, version, description, icon, and Windows/Rhino compatibility.
- [ ] Confirm upgrade from the previous public version and uninstall from a clean profile.
- [ ] Record tester, Rhino build, WebView2 runtime, DPI, monitors, and results with the release record.

## Publish

- [ ] Create and push an annotated `v<version>` Git tag from the verified commit.
- [ ] Create the GitHub release from that tag and attach the `.yak` and `.yak.sha256` files.
- [ ] Verify the attached checksum after downloading the release artifact.
- [ ] Push the exact attached package with `yak push <package-path>`; use McNeel's test server first for a new package identity.
- [ ] Search Package Manager after indexing completes and perform one clean install from the published source.

Publishing requires deliberate human approval and valid Yak credentials. CI builds release candidates but does not publish them.

## Rollback and yanking

Published Yak versions are immutable. Prefer a fixed patch release when users can safely update. If a release must be withdrawn:

1. Preserve the bad package, checksum, logs, and affected commit for diagnosis.
2. Run `yak yank media-viewer <version>` to hide that version from normal searches.
3. Mark the GitHub release as withdrawn and state the impact and recommended safe version.
4. Revert or fix the defect on a branch, assign a new version, and repeat the complete checklist.
5. Use `yak unyank media-viewer <version>` only if the exact original artifact is later proven safe; never replace it with different bytes.

Do not delete tags or rewrite published release history. McNeel support is required for exceptional permanent package deletion.
