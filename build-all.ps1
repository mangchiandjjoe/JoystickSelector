$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

Write-Host "=== 1/2 Building Native Proxy DLLs (x64 & x86) ==="
& (Join-Path $root "native\build.ps1")

Write-Host "=== 2/2 Publishing Standalone Single-File JoySelector.exe (.NET 10 Self-Contained) ==="
$distDir = Join-Path $root "dist"
if (Test-Path $distDir) { Remove-Item $distDir -Recurse -Force }
dotnet publish (Join-Path $root "src\JoyOrder.App\JoyOrder.App.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None -p:DebugSymbols=false `
    -o $distDir --nologo
if ($LASTEXITCODE -ne 0) { throw "Failed publishing JoySelector" }

$outExe = Join-Path $distDir "JoySelector.exe"
Write-Host ""
Write-Host "Build complete!"
Write-Host "Standalone Executable: $outExe"
