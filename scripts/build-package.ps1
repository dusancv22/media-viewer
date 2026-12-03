[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string] $Configuration = "Release",

    [switch] $SkipBuild,

    [string] $YakPath = "C:\Program Files\Rhino 8\System\yak.exe",

    [string] $ArtifactsPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$projectPath = Join-Path $repositoryRoot "MediaViewer.csproj"

if ([string]::IsNullOrWhiteSpace($ArtifactsPath)) {
    $ArtifactsPath = Join-Path $repositoryRoot "artifacts"
}
elseif (-not [System.IO.Path]::IsPathRooted($ArtifactsPath)) {
    $ArtifactsPath = Join-Path $repositoryRoot $ArtifactsPath
}

$artifactsRoot = [System.IO.Path]::GetFullPath($ArtifactsPath)
$repositoryPrefix = $repositoryRoot.TrimEnd('\') + '\'
if (-not $artifactsRoot.StartsWith($repositoryPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "ArtifactsPath must be inside the repository: $repositoryRoot"
}

$stagingRoot = Join-Path $artifactsRoot "yak\staging"
$packagesRoot = Join-Path $artifactsRoot "packages"

if (Test-Path $stagingRoot) {
    $resolvedStagingRoot = (Resolve-Path $stagingRoot).Path
    $expectedStagingRoot = [System.IO.Path]::GetFullPath($stagingRoot)
    if (-not $resolvedStagingRoot.Equals($expectedStagingRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to clean unexpected staging path: $resolvedStagingRoot"
    }

    Remove-Item -LiteralPath $resolvedStagingRoot -Recurse -Force
}

New-Item -ItemType Directory -Path $stagingRoot -Force | Out-Null
New-Item -ItemType Directory -Path $packagesRoot -Force | Out-Null

if (-not $SkipBuild) {
    & dotnet build $projectPath --configuration $Configuration
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed with exit code $LASTEXITCODE."
    }
}

$project = [xml](Get-Content -Raw $projectPath)
$versionNode = $project.SelectSingleNode("/Project/PropertyGroup/Version")
if ($null -eq $versionNode) {
    throw "MediaViewer.csproj does not define a Version property."
}

$version = $versionNode.InnerText
if ([string]::IsNullOrWhiteSpace($version)) {
    throw "MediaViewer.csproj does not define a Version property."
}

$frameworks = @(
    [PSCustomObject]@{ Build = "net48"; Package = "net48" },
    [PSCustomObject]@{ Build = "net8.0-windows"; Package = "net8.0" }
)

foreach ($framework in $frameworks) {
    $source = Join-Path $repositoryRoot "bin\$Configuration\$($framework.Build)"
    if (-not (Test-Path (Join-Path $source "MediaViewer.rhp"))) {
        throw "Missing $($framework.Build) build output: $source"
    }

    $destination = Join-Path $stagingRoot $framework.Package
    New-Item -ItemType Directory -Path $destination -Force | Out-Null

    Get-ChildItem -LiteralPath $source -File |
        Where-Object Extension -ne ".pdb" |
        Copy-Item -Destination $destination

    $runtimeSource = Join-Path $source "runtimes"
    if (Test-Path $runtimeSource) {
        Copy-Item -LiteralPath $runtimeSource -Destination $destination -Recurse
    }
}

# The player hosts the WebView2 Core that Rhino 8 preloads, so the bundled Core must be the
# version the project references (Rhino's). A newer one would expose APIs Rhino's copy lacks.
$webView2Node = $project.SelectSingleNode("/Project/ItemGroup/PackageReference[@Include='Microsoft.Web.WebView2']")
if ($null -eq $webView2Node) {
    throw "MediaViewer.csproj does not reference Microsoft.Web.WebView2."
}

$expectedWebView2 = $webView2Node.GetAttribute("Version")
foreach ($framework in $frameworks) {
    $core = Join-Path (Join-Path $stagingRoot $framework.Package) "Microsoft.Web.WebView2.Core.dll"
    if (-not (Test-Path -LiteralPath $core)) {
        throw "Missing Microsoft.Web.WebView2.Core.dll for $($framework.Package)."
    }

    $coreVersion = (Get-Item -LiteralPath $core).VersionInfo.FileVersion
    if ($coreVersion -ne $expectedWebView2) {
        throw "Bundled WebView2 Core for $($framework.Package) is $coreVersion; expected $expectedWebView2."
    }
}

Copy-Item -LiteralPath (Join-Path $repositoryRoot "manifest.yml") -Destination $stagingRoot
Copy-Item -LiteralPath (Join-Path $repositoryRoot "icon.png") -Destination $stagingRoot
Copy-Item -LiteralPath (Join-Path $repositoryRoot "LICENSE") -Destination $stagingRoot
Copy-Item -LiteralPath (Join-Path $repositoryRoot "README.md") -Destination $stagingRoot

if (-not [System.IO.Path]::IsPathRooted($YakPath)) {
    $YakPath = [System.IO.Path]::GetFullPath((Join-Path $repositoryRoot $YakPath))
}

if (-not (Test-Path -LiteralPath $YakPath -PathType Leaf)) {
    throw "Yak was not found at '$YakPath'. Install Rhino 8 or pass -YakPath."
}

Push-Location $stagingRoot
try {
    & $YakPath build --platform win
    if ($LASTEXITCODE -ne 0) {
        throw "yak build failed with exit code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}

$builtPackages = @(Get-ChildItem -LiteralPath $stagingRoot -Filter "*.yak" -File)
if ($builtPackages.Count -ne 1) {
    throw "Expected exactly one Yak package, found $($builtPackages.Count)."
}

$packagePath = Join-Path $packagesRoot $builtPackages[0].Name
Copy-Item -LiteralPath $builtPackages[0].FullName -Destination $packagePath -Force

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($packagePath)
try {
    $entries = @($archive.Entries | ForEach-Object FullName)
    $requiredEntries = @(
        "manifest.yml",
        "icon.png",
        "LICENSE",
        "README.md",
        "net48/MediaViewer.rhp",
        "net8.0/MediaViewer.rhp"
    )

    foreach ($requiredEntry in $requiredEntries) {
        if ($entries -notcontains $requiredEntry) {
            throw "Package is missing required entry '$requiredEntry'."
        }
    }

    $forbiddenEntries = @($entries | Where-Object {
        $_ -match "\.pdb$" -or
        $_ -match "Microsoft\.Web\.WebView2\.Wpf" -or
        $_ -match "Microsoft\.Web\.WebView2\.WinForms" -or
        $_ -match "(^|/)Resources/"
    })
    if ($forbiddenEntries.Count -gt 0) {
        throw "Package contains development-only entries: $($forbiddenEntries -join ', ')"
    }

    $manifestEntry = $archive.GetEntry("manifest.yml")
    $reader = [System.IO.StreamReader]::new($manifestEntry.Open())
    try {
        $packagedManifest = $reader.ReadToEnd()
    }
    finally {
        $reader.Dispose()
    }

    if ($packagedManifest -notmatch "(?m)^version:\s+$([regex]::Escape($version))\s*$") {
        throw "Packaged manifest version does not match project version $version."
    }
}
finally {
    $archive.Dispose()
}

$hash = (Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash.ToLowerInvariant()
$checksumPath = "$packagePath.sha256"
Set-Content -LiteralPath $checksumPath -Value "$hash  $([System.IO.Path]::GetFileName($packagePath))" -Encoding Ascii

[PSCustomObject]@{
    Package = $packagePath
    Checksum = $checksumPath
    Sha256 = $hash
    Staging = $stagingRoot
}
