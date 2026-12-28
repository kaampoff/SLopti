# SLopti build script (ASCII-only for Windows PowerShell 5.1 compatibility)
# Builds SLopti.exe (self-contained single-file), embeds it into SLopti.Setup and puts SLopti-Setup.exe into dist\
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

$configuration = 'Release'
$rid = 'win-x64'
$publishApp = Join-Path $root 'publish\app'
$publishSetup = Join-Path $root 'publish\setup'
$dist = Join-Path $root 'dist'
$resourcesDir = Join-Path $root 'SLopti.Setup\Resources'

Write-Host '==> [1/4] Publish SLopti (self-contained single-file)...' -ForegroundColor Cyan
if (Test-Path $publishApp) { Remove-Item $publishApp -Recurse -Force }
if (Test-Path $publishSetup) { Remove-Item $publishSetup -Recurse -Force }
dotnet publish (Join-Path $root 'SLopti\SLopti.csproj') -c $configuration -r $rid --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -p:DebugSymbols=false -p:PublishReadyToRun=false -o $publishApp --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'SLopti publish failed' }

$appExe = Join-Path $publishApp 'SLopti.exe'
if (-not (Test-Path $appExe)) { throw "SLopti.exe not found in $publishApp" }

Write-Host '==> [2/4] Embed SLopti.exe into installer...' -ForegroundColor Cyan
New-Item -ItemType Directory -Path $resourcesDir -Force | Out-Null
Copy-Item $appExe (Join-Path $resourcesDir 'SLopti.exe') -Force

Write-Host '==> [3/4] Publish SLopti.Setup (self-contained single-file)...' -ForegroundColor Cyan
dotnet publish (Join-Path $root 'SLopti.Setup\SLopti.Setup.csproj') -c $configuration -r $rid --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -p:DebugSymbols=false -p:PublishReadyToRun=false -o $publishSetup --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'SLopti.Setup publish failed' }

$setupExe = Get-ChildItem $publishSetup -Filter '*.exe' | Select-Object -First 1
if (-not $setupExe) { throw "Installer executable not found in $publishSetup" }

Write-Host '==> [4/4] Copy to dist\...' -ForegroundColor Cyan
New-Item -ItemType Directory -Path $dist -Force | Out-Null
Copy-Item $appExe (Join-Path $dist 'SLopti.exe') -Force
Copy-Item $setupExe.FullName (Join-Path $dist 'SLopti-Setup.exe') -Force

$distApp = Get-Item (Join-Path $dist 'SLopti.exe')
$distSetup = Get-Item (Join-Path $dist 'SLopti-Setup.exe')
Write-Host ''
Write-Host ('OK: ' + $distApp.FullName + ' (' + [math]::Round($distApp.Length / 1MB, 1) + ' MB)') -ForegroundColor Green
Write-Host ('OK: ' + $distSetup.FullName + ' (' + [math]::Round($distSetup.Length / 1MB, 1) + ' MB)') -ForegroundColor Green
Write-Host 'Build succeeded' -ForegroundColor Green
