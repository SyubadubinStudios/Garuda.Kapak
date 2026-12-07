# Garuda Kapak: Legenda Nusantara — Windows One-Click Installer
# Created by Ariana Mischa Fadhila of Syubadubin Studios
param(
    [switch]$Silent
)
$ErrorActionPreference = "Stop"
$appName = "Garuda Kapak - Legenda Nusantara"
$installDir = Join-Path $env:LOCALAPPDATA "SyubadubinStudios\GarudaKapak"
$sourceDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "=====================================================" -ForegroundColor Yellow
Write-Host "  GARUDA KAPAK: LEGENDA NUSANTARA - Windows Setup" -ForegroundColor Yellow
Write-Host "  Syubadubin Studios | Ariana Mischa Fadhila" -ForegroundColor Cyan
Write-Host "=====================================================" -ForegroundColor Yellow

New-Item -ItemType Directory -Force -Path $installDir | Out-Null
Write-Host "Installing game files to $installDir ..."
Get-ChildItem $sourceDir -Exclude "Setup-Windows.bat","Install-Windows.ps1" | ForEach-Object {
    Copy-Item $_.FullName -Destination $installDir -Recurse -Force
}

$exePath = Join-Path $installDir "GarudaKapak.Desktop.exe"
$wsh = New-Object -ComObject WScript.Shell

# Create Start Menu Shortcut
$startMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Syubadubin Studios"
New-Item -ItemType Directory -Force -Path $startMenuDir | Out-Null
$smLink = $wsh.CreateShortcut((Join-Path $startMenuDir "$appName.lnk"))
$smLink.TargetPath = $exePath
$smLink.WorkingDirectory = $installDir
$smLink.Description = "Garuda Kapak: Legenda Nusantara by Ariana Mischa Fadhila (Syubadubin Studios)"
$smLink.Save()

# Create Desktop Shortcut
$desktopLink = $wsh.CreateShortcut((Join-Path ([Environment]::GetFolderPath("Desktop")) "$appName.lnk"))
$desktopLink.TargetPath = $exePath
$desktopLink.WorkingDirectory = $installDir
$desktopLink.Description = "Garuda Kapak: Legenda Nusantara by Ariana Mischa Fadhila (Syubadubin Studios)"
$desktopLink.Save()

# Write Uninstaller Script
$uninstallScript = @"
Remove-Item -Force "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Syubadubin Studios\$appName.lnk" -ErrorAction SilentlyContinue
Remove-Item -Force "$([Environment]::GetFolderPath('Desktop'))\$appName.lnk" -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force "$installDir" -ErrorAction SilentlyContinue
Write-Host "Garuda Kapak uninstalled successfully."
"@
Set-Content -Path (Join-Path $installDir "Uninstall.ps1") -Value $uninstallScript -Encoding UTF8

Write-Host ""
Write-Host "Installation complete! Shortcuts created on Desktop and Start Menu." -ForegroundColor Green
if (-not $Silent) {
    Start-Process $exePath -WorkingDirectory $installDir
}
