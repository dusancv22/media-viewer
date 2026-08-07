[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string] $Configuration = "Release",

    [switch] $SkipRestore,

    [switch] $SkipPackage,

    [switch] $RequireRhinoTools,

    [string] $YakPath = "C:\Program Files\Rhino 8\System\yak.exe"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$solutionPath = Join-Path $repositoryRoot "MediaViewer.sln"
$projectPath = Join-Path $repositoryRoot "MediaViewer.csproj"
$testProjectPath = Join-Path $repositoryRoot "tests\MediaViewer.Core.Tests\MediaViewer.Core.Tests.csproj"
$compatibilityScanner = "C:\Program Files\Rhino 8\System\netcore\compat.exe"

function Invoke-Checked {
    param(
        [Parameter(Mandatory = $true)]
        [scriptblock] $Command,

        [Parameter(Mandatory = $true)]
        [string] $FailureMessage
    )

    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$FailureMessage Exit code: $LASTEXITCODE."
    }
}

Push-Location $repositoryRoot
try {
    if (-not $SkipRestore) {
        Invoke-Checked { dotnet restore $solutionPath } "Package restore failed."
    }

    Invoke-Checked {
        dotnet build $projectPath --configuration $Configuration --no-restore -p:TreatWarningsAsErrors=true
    } "Plugin build failed."

    Invoke-Checked {
        dotnet test $testProjectPath --configuration $Configuration --no-restore `
            -p:TreatWarningsAsErrors=true -p:WarningsNotAsErrors=NU1900
    } "Automated tests failed."

    Invoke-Checked {
        dotnet format $solutionPath --verify-no-changes --no-restore --verbosity minimal
    } "Formatting verification failed."

    Invoke-Checked { git diff --check HEAD } "Git whitespace verification failed."

    Get-Content -Raw ".vscode\launch.json" | ConvertFrom-Json | Out-Null
    Get-Content -Raw "Properties\launchSettings.json" | ConvertFrom-Json | Out-Null

    if (Test-Path -LiteralPath $compatibilityScanner -PathType Leaf) {
        foreach ($framework in @("net48", "net8.0-windows")) {
            $pluginPath = Join-Path $repositoryRoot "bin\$Configuration\$framework\MediaViewer.rhp"
            Invoke-Checked {
                & $compatibilityScanner -q --check-system-assemblies $pluginPath
            } "Rhino compatibility scan failed for $framework."
        }
    }
    elseif ($RequireRhinoTools) {
        throw "Rhino compatibility scanner was not found at '$compatibilityScanner'."
    }
    else {
        Write-Warning "Rhino compatibility scan skipped because Rhino 8 is not installed."
    }

    if (-not $SkipPackage) {
        if (Test-Path -LiteralPath $YakPath -PathType Leaf) {
            & (Join-Path $PSScriptRoot "build-package.ps1") `
                -Configuration $Configuration -SkipBuild -YakPath $YakPath
        }
        elseif ($RequireRhinoTools) {
            throw "Yak was not found at '$YakPath'."
        }
        else {
            Write-Warning "Yak package build skipped because Yak was not found."
        }
    }

    Write-Host "Media Viewer verification completed successfully."
}
finally {
    Pop-Location
}
