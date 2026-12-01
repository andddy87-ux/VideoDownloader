<#
.SYNOPSIS
    Downloads yt-dlp.exe, ffmpeg.exe, and ffprobe.exe into VideoDownloader/bin/.
    Run once before building, or whenever you want to update the bundled binaries.
.EXAMPLE
    .\scripts\download-deps.ps1
#>

$ErrorActionPreference = "Stop"
$BinDir = Join-Path $PSScriptRoot "..\VideoDownloader\bin"
New-Item -ItemType Directory -Force -Path $BinDir | Out-Null

# ── yt-dlp ───────────────────────────────────────────────────────────────────
Write-Host "Fetching latest yt-dlp release..." -ForegroundColor Cyan
$ytDlpApi  = "https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest"
$ytDlpInfo = Invoke-RestMethod -Uri $ytDlpApi -Headers @{ "User-Agent" = "VideoDownloader-setup" }
$ytDlpVer  = $ytDlpInfo.tag_name
$ytDlpUrl  = ($ytDlpInfo.assets | Where-Object { $_.name -eq "yt-dlp.exe" }).browser_download_url

Write-Host "Downloading yt-dlp $ytDlpVer ..."
Invoke-WebRequest -Uri $ytDlpUrl -OutFile "$BinDir\yt-dlp.exe" -UseBasicParsing
Write-Host "  -> $BinDir\yt-dlp.exe" -ForegroundColor Green

# ── FFmpeg (BtbN essentials build, win64 GPL) ────────────────────────────────
Write-Host "Fetching latest FFmpeg release (BtbN)..." -ForegroundColor Cyan
$ffmpegApi  = "https://api.github.com/repos/BtbN/FFmpeg-Builds/releases/latest"
$ffmpegInfo = Invoke-RestMethod -Uri $ffmpegApi -Headers @{ "User-Agent" = "VideoDownloader-setup" }
$ffmpegAsset = $ffmpegInfo.assets |
    Where-Object { $_.name -like "ffmpeg-master-latest-win64-gpl.zip" } |
    Select-Object -First 1

if (-not $ffmpegAsset) {
    # Fallback: direct known URL pattern
    $ffmpegUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip"
} else {
    $ffmpegUrl = $ffmpegAsset.browser_download_url
}

$tmpZip = "$env:TEMP\ffmpeg-tmp.zip"
Write-Host "Downloading FFmpeg..."
Invoke-WebRequest -Uri $ffmpegUrl -OutFile $tmpZip -UseBasicParsing

Write-Host "Extracting ffmpeg.exe and ffprobe.exe..."
$tmpDir = "$env:TEMP\ffmpeg-extracted"
Remove-Item -Recurse -Force $tmpDir -ErrorAction SilentlyContinue
Expand-Archive -Path $tmpZip -DestinationPath $tmpDir

$binSubDir = Get-ChildItem -Path $tmpDir -Recurse -Directory |
    Where-Object { Test-Path "$($_.FullName)\ffmpeg.exe" } |
    Select-Object -First 1

if (-not $binSubDir) {
    Write-Error "Could not locate ffmpeg.exe inside the archive."
}

Copy-Item "$($binSubDir.FullName)\ffmpeg.exe"  "$BinDir\ffmpeg.exe"  -Force
Copy-Item "$($binSubDir.FullName)\ffprobe.exe" "$BinDir\ffprobe.exe" -Force

Remove-Item $tmpZip -Force
Remove-Item -Recurse -Force $tmpDir

Write-Host "  -> $BinDir\ffmpeg.exe"  -ForegroundColor Green
Write-Host "  -> $BinDir\ffprobe.exe" -ForegroundColor Green
Write-Host ""
Write-Host "All dependencies downloaded successfully." -ForegroundColor Green
