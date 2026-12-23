$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "ApexHardwareBar\ApexHardwareBar.csproj"
Write-Host "Building Apex Hardware Bar for Windows x64..."
dotnet publish $project -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o (Join-Path $PSScriptRoot "publish")
Write-Host ""
Write-Host "Build complete. Run publish\ApexHardwareBar.exe"
