# Builds the release download: one self-contained .exe (no .NET install needed) plus a .zip of it.
# Usage:  .\publish.ps1            (version is read from SimplePstViewer.csproj)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

[xml]$proj = Get-Content .\SimplePstViewer.csproj
$version = ($proj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
$name = "DOrlos-PST-OST-Viewer-v$version-win-x64"

Remove-Item .\publish, .\dist -Recurse -Force -ErrorAction SilentlyContinue

dotnet publish .\SimplePstViewer.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:IncludeAllContentForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    -o .\publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

New-Item -ItemType Directory .\dist | Out-Null
Copy-Item .\publish\SimplePstViewer.exe ".\dist\$name.exe"
Compress-Archive -Path .\publish\SimplePstViewer.exe, .\LICENSE, .\THIRD-PARTY-NOTICES.md -DestinationPath ".\dist\$name.zip"

Get-ChildItem .\dist | ForEach-Object {
    $hash = (Get-FileHash $_.FullName -Algorithm SHA256).Hash
    "{0}  {1:N1} MB  SHA256 {2}" -f $_.Name, ($_.Length / 1MB), $hash
}


