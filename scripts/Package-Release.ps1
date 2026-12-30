<#
.SYNOPSIS
    Builds NavisworksConnection in Release mode and creates the release artifacts:
      artifacts\NavisworksConnection-v<Version>.zip        Dynamo package (unzip into a Dynamo packages folder)
      artifacts\NavisworksConnection-Addin-v<Version>.zip  Navisworks 2026 add-in bundle (unzip into ApplicationPlugins)
      artifacts\NavisworksConnection-Addin-v<Version>.msi  Navisworks 2026 add-in installer (per-user, WiX tool)
.PARAMETER Version
    Version string embedded in the artifact filenames. Default: 0.1.0.
.PARAMETER SkipBuild
    Skip dotnet build and package the existing build output.
.PARAMETER SkipInstaller
    Skip the MSI installer (the ZIPs are still created).
#>
[CmdletBinding()]
param(
    [string]$Version = "0.1.0",
    [switch]$SkipBuild,
    [switch]$SkipInstaller
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$artifactRoot = Join-Path $repoRoot "artifacts"
$packageDir = Join-Path $artifactRoot "NavisworksConnection"
$pluginOut = Join-Path $repoRoot "src\NavisworksConnection.Plugin\bin\Release\net48"
$bundleDir = Join-Path $artifactRoot "NavisworksConnection.bundle"
$packageZip = Join-Path $artifactRoot "NavisworksConnection-v$Version.zip"
$addinZip = Join-Path $artifactRoot "NavisworksConnection-Addin-v$Version.zip"
$addinMsi = Join-Path $artifactRoot "NavisworksConnection-Addin-v$Version.msi"

if (-not $SkipBuild) {
    Write-Host "Building NavisworksConnection client + tests (Release)..." -ForegroundColor Cyan
    & dotnet build (Join-Path $repoRoot "NavisworksConnection.CI.slnf") -c Release
    if ($LASTEXITCODE -ne 0) { throw "Client build failed with exit code $LASTEXITCODE." }

    Write-Host "Building NavisworksConnection plugin (Release, net48)..." -ForegroundColor Cyan
    & dotnet build (Join-Path $repoRoot "src\NavisworksConnection.Plugin\NavisworksConnection.Plugin.csproj") -c Release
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

# 1) Dynamo package ZIP: "Navisworks Connection/" folder with pkg.json, bin\ and extra\.
New-ZipFromFolder -zipPath $packageZip -sourceFolder $packageDir -entryRoot "Navisworks Connection"

# 2) Navisworks add-in bundle ZIP: "NavisworksConnection.bundle/" (per-user ApplicationPlugins bundle).
if (Test-Path $bundleDir) { Remove-Item -Path $bundleDir -Recurse -Force }
$bundleBin = Join-Path $bundleDir "Contents\2026"
New-Item -ItemType Directory -Force -Path $bundleBin | Out-Null

$manifest = Get-Content (Join-Path $repoRoot "docs\package-contents.xml") -Raw
# Case-sensitive replacements: the XML declaration uses lowercase version="1.0".
$manifest = $manifest -creplace 'AppVersion="[^"]+"', "AppVersion=`"$Version.0`""
$manifest = $manifest -creplace 'FriendlyVersion="[^"]+"', "FriendlyVersion=`"$Version`""
$manifest = $manifest -creplace 'AppType="ManagedPlugin" Version="[^"]+"', "AppType=`"ManagedPlugin`" Version=`"$Version`""
[System.IO.File]::WriteAllText((Join-Path $bundleDir "PackageContents.xml"), $manifest, (New-Object System.Text.UTF8Encoding($false)))

Copy-Item (Join-Path $pluginOut "NavisworksConnection.Plugin.dll") $bundleBin -Force
Copy-Item (Join-Path $pluginOut "NavisworksConnection.Contract.dll") $bundleBin -Force

New-ZipFromFolder -zipPath $addinZip -sourceFolder $bundleDir -entryRoot "NavisworksConnection.bundle"

Write-Host "Created Dynamo package: $packageZip" -ForegroundColor Green
Write-Host "Created Navisworks add-in ZIP: $addinZip" -ForegroundColor Green

# 3) Navisworks add-in MSI (per-user installer built with the WiX tool pinned in dotnet-tools.json).
if (-not $SkipInstaller) {
    Write-Host "Building Navisworks add-in MSI (WiX)..." -ForegroundColor Cyan
    Push-Location $repoRoot
    try {
        & dotnet tool restore | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "dotnet tool restore failed with exit code $LASTEXITCODE." }

        # Wizard UI extension (idempotent; downloads on first use).
        & dotnet tool run wix -- extension add WixToolset.UI.wixext/4.0.5 | Out-Null

        if (Test-Path $addinMsi) { Remove-Item -Path $addinMsi -Force }
        & dotnet tool run wix -- build (Join-Path $repoRoot "installer\NavisworksConnection.Addin.wxs") -arch x64 `
            -ext WixToolset.UI.wixext -d "Version=$Version" -d "BundleDir=$bundleDir" -o $addinMsi
        if ($LASTEXITCODE -ne 0) { throw "WiX MSI build failed with exit code $LASTEXITCODE." }
    }
    finally {
        Pop-Location
    }

    Write-Host "Created Navisworks add-in MSI: $addinMsi" -ForegroundColor Green
}
