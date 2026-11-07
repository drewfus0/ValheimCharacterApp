<#
.SYNOPSIS
    Automates incrementing the version, building the standalone binary, and publishing to GitHub Releases.
.DESCRIPTION
    1. Fetches tags to discover the latest version (e.g. v1.0.1).
    2. Automatically calculates the next semantic version (Patch, Minor, or Major).
    3. Builds the standalone single-file Windows x64 executable (Option 2).
    4. Creates a release zip archive (ValheimCharacterVault-win-x64.zip).
    5. Tags the release and pushes the tag to GitHub.
    6. Publishes the release via GitHub CLI (gh) with both .exe and .zip assets.
.PARAMETER Bump
    The version segment to increment: 'patch' (default), 'minor', or 'major'.
.PARAMETER Version
    Explicit version to publish (e.g. '1.0.2' or 'v1.0.2'). Overrides -Bump.
.PARAMETER SkipBuild
    Skip running 'dotnet publish' if you have already built the binary.
.PARAMETER Draft
    Publish as a draft release.
.PARAMETER Prerelease
    Mark the release as a pre-release.
.PARAMETER Notes
    Custom release notes. If omitted, release notes are automatically generated from commit history.
.EXAMPLE
    .\scripts\release.ps1
    # Automatically bumps v1.0.1 -> v1.0.2, builds, packages, and publishes to GitHub.
.EXAMPLE
    .\scripts\release.ps1 -Bump minor
    # Automatically bumps v1.0.1 -> v1.1.0, builds, and publishes.
.EXAMPLE
    .\scripts\release.ps1 -Version 1.2.0
    # Publishes explicit version v1.2.0.
#>
[CmdletBinding()]
param(
    [ValidateSet('patch', 'minor', 'major')]
    [string]$Bump = 'patch',

    [string]$Version,

    [switch]$SkipBuild,
    [switch]$Draft,
    [switch]$Prerelease,
    [string]$Notes
)

$ErrorActionPreference = 'Stop'

# 1. Locate GitHub CLI (gh)
$ghCmd = Get-Command gh -ErrorAction SilentlyContinue
if ($ghCmd) {
    $ghExe = $ghCmd.Source
} elseif (Test-Path "C:\Program Files\GitHub CLI\gh.exe") {
    $ghExe = "C:\Program Files\GitHub CLI\gh.exe"
} elseif (Test-Path "$env:LOCALAPPDATA\Programs\GitHub CLI\gh.exe") {
    $ghExe = "$env:LOCALAPPDATA\Programs\GitHub CLI\gh.exe"
} else {
    Write-Error "GitHub CLI ('gh') is not installed or found in PATH. Install via 'winget install --id GitHub.cli'."
    return
}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Valheim Character Vault - Automated GitHub Release      " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 2. Fetch tags from remote to ensure we know the latest release
Write-Host "Checking latest releases and tags..." -ForegroundColor DarkGray
try {
    git fetch --tags --quiet 2>$null
} catch {}

$allTags = git tag -l "v[0-9]*" | ForEach-Object { $_.Trim() }

# Parse existing semantic versions
$parsedVersions = @()
foreach ($t in $allTags) {
    if ($t -match '^v?(\d+)\.(\d+)\.(\d+)$') {
        $maj = [int]$Matches[1]
        $min = [int]$Matches[2]
        $pat = [int]$Matches[3]
        $parsedVersions += [PSCustomObject]@{
            Tag   = $t
            Major = $maj
            Minor = $min
            Patch = $pat
            SortKey = ($maj * 1000000) + ($min * 1000) + $pat
        }
    }
}

$latest = $parsedVersions | Sort-Object SortKey -Descending | Select-Object -First 1

if ($Version) {
    if ($Version -notmatch '^v') {
        $nextTag = "v$Version"
    } else {
        $nextTag = $Version
    }
    Write-Host "Target Version (explicit): $nextTag" -ForegroundColor Yellow
} else {
    if (-not $latest) {
        $nextTag = "v1.0.0"
        Write-Host "No existing version tags found. Starting at $nextTag" -ForegroundColor Yellow
    } else {
        $currentTag = $latest.Tag
        $maj = $latest.Major
        $min = $latest.Minor
        $pat = $latest.Patch

        switch ($Bump.ToLower()) {
            'major' {
                $maj += 1
                $min = 0
                $pat = 0
            }
            'minor' {
                $min += 1
                $pat = 0
            }
            default {
                $pat += 1
            }
        }

        $nextTag = "v$maj.$min.$pat"
        Write-Host "Current Latest Tag:  $currentTag" -ForegroundColor DarkGray
        Write-Host "Next Release Tag:    $nextTag (bump: $Bump)" -ForegroundColor Yellow
    }
}

# 3. Check for uncommitted working tree changes
$gitStatus = git status --porcelain
if ($gitStatus) {
    Write-Warning "You have uncommitted changes in your working tree:"
    git status -s
    $confirm = Read-Host "Proceed with release $nextTag anyway? (y/N)"
    if ($confirm -ne 'y' -and $confirm -ne 'Y') {
        Write-Host "Aborted." -ForegroundColor Red
        return
    }
}

# 4. Build Standalone Release Binary
$publishDir = Join-Path $PSScriptRoot "..\bin\Release\net9.0\win-x64\publish"
$exePath = Join-Path $publishDir "ValheimCharacterApp.exe"
$zipPath = Join-Path $publishDir "ValheimCharacterVault-$nextTag-win-x64.zip"

if (-not $SkipBuild) {
    Write-Host "`nBuilding standalone Release binary (Option 2)..." -ForegroundColor Cyan
    $publishCmd = "dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true"
    Write-Host "Executing: $publishCmd" -ForegroundColor DarkGray
    Invoke-Expression $publishCmd

    if (-not (Test-Path $exePath)) {
        Write-Error "Build failed: $exePath was not found."
        return
    }
} else {
    Write-Host "`nSkipping build (using existing executable at $exePath)..." -ForegroundColor DarkGray
    if (-not (Test-Path $exePath)) {
        Write-Error "Executable not found at $exePath. Run without -SkipBuild."
        return
    }
}

$exeSizeMB = [math]::Round((Get-Item $exePath).Length / 1MB, 2)
Write-Host "Executable verified: $exePath ($exeSizeMB MB)" -ForegroundColor Green

# 5. Create Zip Archive
Write-Host "Creating zip package: $zipPath..." -ForegroundColor DarkGray
if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}
Compress-Archive -Path $exePath -DestinationPath $zipPath -Force
$zipSizeMB = [math]::Round((Get-Item $zipPath).Length / 1MB, 2)
Write-Host "Zip package created: $zipPath ($zipSizeMB MB)" -ForegroundColor Green

# 6. Create Git Tag & Push
$existingTag = git tag -l $nextTag
if (-not $existingTag) {
    Write-Host "Creating git tag $nextTag..." -ForegroundColor DarkGray
    git tag $nextTag
    Write-Host "Pushing tag $nextTag to origin..." -ForegroundColor DarkGray
    git push origin $nextTag
} else {
    Write-Host "Tag $nextTag already exists locally; ensuring pushed..." -ForegroundColor DarkGray
    git push origin $nextTag 2>$null
}

# 7. Publish via GitHub CLI
Write-Host "`nPublishing $nextTag to GitHub Releases..." -ForegroundColor Cyan

$releaseArgs = @('release', 'create', $nextTag, $exePath, $zipPath, '--title', $nextTag)

if ($Draft) {
    $releaseArgs += '--draft'
}
if ($Prerelease) {
    $releaseArgs += '--prerelease'
}
if ($Notes) {
    $releaseArgs += @('--notes', $Notes)
} else {
    $releaseArgs += '--generate-notes'
}

& $ghExe @releaseArgs

if ($LASTEXITCODE -eq 0) {
    Write-Host "`n==========================================================" -ForegroundColor Green
    Write-Host " [SUCCESS] Release $nextTag successfully published!      " -ForegroundColor Green
    Write-Host " URL: https://github.com/drewfus0/ValheimCharacterApp/releases/tag/$nextTag" -ForegroundColor Yellow
    Write-Host "==========================================================" -ForegroundColor Green
} else {
    Write-Error "gh release create returned exit code $LASTEXITCODE."
}
