<#
.SYNOPSIS
    Builds NavisBridge in Release mode and creates the release ZIPs:
      artifacts\NavisworksBridge-v<Version>.zip   Dynamo package (unzip into a Dynamo packages folder)
      artifacts\NavisBridge-Addin-v<Version>.zip  Navisworks 2026 add-in bundle (unzip into ApplicationPlugins)
.PARAMETER Version
    Version string embedded in the ZIP filenames. Default: 0.1.0.
.PARAMETER SkipBuild
    Skip dotnet build and package the existing build output.
#>
[CmdletBinding()]
param(
    [string]$Version = "0.1.0",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$artifactRoot = Join-Path $repoRoot "artifacts"
$packageDir = Join-Path $artifactRoot "NavisworksBridge"
$pluginOut = Join-Path $repoRoot "src\NavisBridge.Plugin\bin\Release\net48"
$bundleDir = Join-Path $artifactRoot "NavisBridge.bundle"
$packageZip = Join-Path $artifactRoot "NavisworksBridge-v$Version.zip"
$addinZip = Join-Path $artifactRoot "NavisBridge-Addin-v$Version.zip"

if (-not $SkipBuild) {
    Write-Host "Building NavisBridge client + tests (Release)..." -ForegroundColor Cyan
    & dotnet build (Join-Path $repoRoot "NavisBridge.CI.slnf") -c Release
    if ($LASTEXITCODE -ne 0) { throw "Client build failed with exit code $LASTEXITCODE." }

    Write-Host "Building NavisBridge plugin (Release, net48)..." -ForegroundColor Cyan
    & dotnet build (Join-Path $repoRoot "src\NavisBridge.Plugin\NavisBridge.Plugin.csproj") -c Release
    if ($LASTEXITCODE -ne 0) { throw "Plugin build failed with exit code $LASTEXITCODE (Navisworks 2026 must be installed)." }
}

if (-not (Test-Path (Join-Path $packageDir "pkg.json"))) {
    throw "Staged Dynamo package not found: $packageDir"
}

$pkg = Get-Content (Join-Path $packageDir "pkg.json") -Raw | ConvertFrom-Json
if ($pkg.version -ne $Version) {
    throw "pkg.json version '$($pkg.version)' does not match -Version '$Version'."
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function New-ZipFromFolder([string]$zipPath, [string]$sourceFolder, [string]$entryRoot) {
    if (Test-Path $zipPath) { Remove-Item -Path $zipPath -Force }
    $zip = [System.IO.Compression.ZipFile]::Open($zipPath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $files = Get-ChildItem -Path $sourceFolder -File -Recurse | Sort-Object FullName
        foreach ($file in $files) {
            $relative = $file.FullName.Substring($sourceFolder.Length).TrimStart('\', '/')
            $entryName = ($entryRoot + "/" + $relative).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip,
                $file.FullName,
                $entryName,
                [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $zip.Dispose()
    }
}

# 1) Dynamo package ZIP: "Navisworks Bridge/" folder with pkg.json, bin\ and extra\.
New-ZipFromFolder -zipPath $packageZip -sourceFolder $packageDir -entryRoot "Navisworks Bridge"

# 2) Navisworks add-in bundle ZIP: "NavisBridge.bundle/" (per-user ApplicationPlugins bundle).
if (Test-Path $bundleDir) { Remove-Item -Path $bundleDir -Recurse -Force }
$bundleBin = Join-Path $bundleDir "Contents\2026"
New-Item -ItemType Directory -Force -Path $bundleBin | Out-Null

$manifest = Get-Content (Join-Path $repoRoot "docs\package-contents.xml") -Raw
# Case-sensitive replacements: the XML declaration uses lowercase version="1.0".
$manifest = $manifest -creplace 'AppVersion="[^"]+"', "AppVersion=`"$Version.0`""
$manifest = $manifest -creplace 'FriendlyVersion="[^"]+"', "FriendlyVersion=`"$Version`""
$manifest = $manifest -creplace 'AppType="ManagedPlugin" Version="[^"]+"', "AppType=`"ManagedPlugin`" Version=`"$Version`""
[System.IO.File]::WriteAllText((Join-Path $bundleDir "PackageContents.xml"), $manifest, (New-Object System.Text.UTF8Encoding($false)))

Copy-Item (Join-Path $pluginOut "NavisBridge.Plugin.dll") $bundleBin -Force
Copy-Item (Join-Path $pluginOut "NavisBridge.Contract.dll") $bundleBin -Force

New-ZipFromFolder -zipPath $addinZip -sourceFolder $bundleDir -entryRoot "NavisBridge.bundle"

Write-Host "Created Dynamo package: $packageZip" -ForegroundColor Green
Write-Host "Created Navisworks add-in: $addinZip" -ForegroundColor Green
