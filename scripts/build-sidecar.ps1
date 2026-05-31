# Publishes the C# "sensord" sidecar as a self-contained single-file executable and
# copies it into src-tauri/binaries using the target-triple suffix that Tauri's
# externalBin bundling requires (e.g. sensord-x86_64-pc-windows-msvc.exe).
#
# Invoked by the Tauri beforeDevCommand / beforeBuildCommand hooks via:
#   npm run sidecar:build

$ErrorActionPreference = "Stop"

$repoRoot   = Split-Path -Parent $PSScriptRoot
$project    = Join-Path $repoRoot "sidecar/Sensord/Sensord.csproj"
$publishDir = Join-Path $repoRoot "sidecar/Sensord/bin/publish"
$binDir     = Join-Path $repoRoot "src-tauri/binaries"

# Resolve the Rust host target triple so the sidecar name matches what Tauri expects.
$hostLine = (& rustc -Vv | Select-String -Pattern '^host:\s*(.+)$')
if (-not $hostLine) {
    throw "Could not determine Rust host triple from 'rustc -Vv'. Is Rust installed and on PATH?"
}
$triple = $hostLine.Matches[0].Groups[1].Value.Trim()

# Map the Rust triple to a .NET runtime identifier (only Windows x64 supported for now).
switch -Wildcard ($triple) {
    "x86_64-pc-windows-*"  { $rid = "win-x64" }
    "aarch64-pc-windows-*" { $rid = "win-arm64" }
    default { throw "Unsupported target triple for the sensord sidecar: $triple" }
}

Write-Host "Publishing sensord sidecar ($rid) for triple $triple ..."

& dotnet publish $project `
    -c Release `
    -r $rid `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

New-Item -ItemType Directory -Force -Path $binDir | Out-Null

$source = Join-Path $publishDir "sensord.exe"
$target = Join-Path $binDir "sensord-$triple.exe"
Copy-Item -Path $source -Destination $target -Force

Write-Host "Sidecar ready: $target"
