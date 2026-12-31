<#
.SYNOPSIS
    One-click single-file builder for PixelPunchPet (zero external dependencies).
.DESCRIPTION
    Embeds all PNG sprites from .\assets\ and .\assets\app.ico into a single
    standalone 64-bit Windows WPF executable (dist\PixelPunchPet.exe).
.EXAMPLE
    .\build.ps1
    .\build.ps1 -OutName "MyCustomPet.exe"
#>
param(
    [string]$OutName = "PixelPunchPet.exe"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$net = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'

if (-not (Test-Path $csc)) {
    throw "Cannot find .NET Framework 4.x csc.exe at $csc"
}

$distDir = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $distDir | Out-Null

$srcFile = Join-Path $root 'src\PixelPunchPet.cs'
$cinemaFile = Join-Path $root 'src\Cinema.cs'
$assetsDir = Join-Path $root 'assets'
$icoPath = Join-Path $assetsDir 'app.ico'
$outExe = Join-Path $distDir $OutName

$resArgs = @()
Get-ChildItem $assetsDir -Filter '*.png' | ForEach-Object {
    $resArgs += "/resource:$($_.FullName),$($_.Name)"
}

$argsList = @(
    '/nologo',
    '/optimize+',
    '/codepage:65001',
    '/target:winexe',
    '/platform:x64',
    "/win32icon:$icoPath",
    "/out:$outExe",
    "/r:$wpf\PresentationFramework.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$net\System.Xaml.dll",
    "/r:$net\System.dll",
    "/r:$net\System.Core.dll"
) + $resArgs + @($srcFile, $cinemaFile)

Write-Host "Building $outExe with $($resArgs.Count) embedded PNG assets..." -ForegroundColor Cyan
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$sizeMB = [math]::Round((Get-Item $outExe).Length / 1MB, 2)
Write-Host "Done! Standalone executable ready: $outExe ($sizeMB MB)" -ForegroundColor Green
