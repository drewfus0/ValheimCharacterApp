<#
.SYNOPSIS
    Builds the standalone single-file Release binary (Option 2: Default Publish Directory).
.DESCRIPTION
    Compiles a self-contained, single-file executable for Windows x64 with native
    libraries bundled inside. Output is placed in bin\Release\net9.0\win-x64\publish\.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Valheim Character Vault - Release Build (Option 2)       " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

$publishCmd = "dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true"
Write-Host "Executing: $publishCmd" -ForegroundColor DarkGray
Write-Host ""

Invoke-Expression $publishCmd

$publishDir = Join-Path $PSScriptRoot "..\bin\Release\net9.0\win-x64\publish"
$exePath = Join-Path $publishDir "ValheimCharacterApp.exe"

if (Test-Path $exePath) {
    $item = Get-Item $exePath
    $sizeMB = [math]::Round($item.Length / 1MB, 2)
    $resolvedDir = (Resolve-Path $publishDir).Path

    Write-Host ""
    Write-Host "[SUCCESS] Release Build Complete!" -ForegroundColor Green
    Write-Host "  Executable:  $exePath" -ForegroundColor Yellow
    Write-Host "  Binary Size: $sizeMB MB" -ForegroundColor White
    Write-Host "  Directory:   $resolvedDir" -ForegroundColor Gray
    Write-Host ""
} else {
    Write-Error "Release build failed: $exePath was not found."
}
