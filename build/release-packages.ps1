param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"

$cleanVersion = $Version.TrimStart('v', 'V')
if ([string]::IsNullOrWhiteSpace($cleanVersion)) {
    throw "Geçersiz sürüm: $Version"
}

$root = Split-Path -Parent $PSScriptRoot
$releaseDir = Join-Path $root "artifacts\release"
$engineDir = Join-Path $root "artifacts\engine\win-x64"
$stageDir = Join-Path $releaseDir "stage"
$portableDir = Join-Path $releaseDir "portable"

Write-Host "=== SetupBuilder Release Paketleme (v$cleanVersion) ==="

foreach ($dir in @($releaseDir, $engineDir)) {
    if (Test-Path $dir) {
        Remove-Item $dir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
}

# 1/4: InstallerEngine.exe şablonunu yayınla
Write-Host ""
Write-Host "=== 1/4 InstallerEngine.exe yayınlanıyor ==="
dotnet publish (Join-Path $root "src\SetupBuilder.Engine\SetupBuilder.Engine.csproj") `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    -p:Version=$cleanVersion `
    -o $engineDir
if ($LASTEXITCODE -ne 0) { throw "InstallerEngine publish başarısız." }

$engineExe = Join-Path $engineDir "InstallerEngine.exe"
if (-not (Test-Path $engineExe)) { throw "InstallerEngine.exe üretilemedi: $engineExe" }

# 2/4: Kurulum paketi (SetupBuilder-<ver>-Setup.exe)
Write-Host ""
Write-Host "=== 2/4 Kurulum paketi hazırlanıyor ==="
New-Item -ItemType Directory -Path $stageDir -Force | Out-Null

dotnet publish (Join-Path $root "src\SetupBuilder.App\SetupBuilder.App.csproj") `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    -p:Version=$cleanVersion `
    -o $stageDir
if ($LASTEXITCODE -ne 0) { throw "SetupBuilder.App (stage) publish başarısız." }

Get-ChildItem -Path $stageDir -Include *.pdb,*.xml -Recurse -File | Remove-Item -Force
Copy-Item -Path $engineExe -Destination (Join-Path $stageDir "InstallerEngine.exe") -Force
Copy-Item -Path (Join-Path $root "assets\uninstall.ico") -Destination (Join-Path $stageDir "uninstall.ico") -Force

$stageThemesDir = Join-Path $stageDir "temalar"
New-Item -ItemType Directory -Path $stageThemesDir -Force | Out-Null
Copy-Item -Path (Join-Path $root "assets\temalar\*") -Destination $stageThemesDir -Force

$setupExe = Join-Path $releaseDir "SetupBuilder-$cleanVersion-Setup.exe"
dotnet run --project (Join-Path $root "build\Packager\Packager.csproj") -c Release -- `
    --source $stageDir `
    --engine $engineExe `
    --output $setupExe `
    --version $cleanVersion `
    --icon (Join-Path $root "src\SetupBuilder.App\app.ico") `
    --uninstall-icon (Join-Path $root "assets\uninstall.ico")
if ($LASTEXITCODE -ne 0) { throw "Setup.exe paketleme başarısız." }

# 3/4: Taşınabilir tek EXE (SetupBuilder-<ver>-Portable.exe)
Write-Host ""
Write-Host "=== 3/4 Taşınabilir tek EXE hazırlanıyor ==="
New-Item -ItemType Directory -Path $portableDir -Force | Out-Null

dotnet publish (Join-Path $root "src\SetupBuilder.App\SetupBuilder.App.csproj") `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:BundlePortableAssets=true `
    -p:DebugType=none `
    -p:Version=$cleanVersion `
    -o $portableDir
if ($LASTEXITCODE -ne 0) { throw "SetupBuilder.App (portable) publish başarısız." }

$looseDlls = Get-ChildItem -Path $portableDir -Filter *.dll -File
if ($looseDlls.Count -gt 0) {
    $names = ($looseDlls | Select-Object -ExpandProperty Name) -join ", "
    throw "Taşınabilir çıktı tek EXE değil, yanında DLL var: $names"
}

$portableSourceExe = Join-Path $portableDir "SetupBuilder.exe"
if (-not (Test-Path $portableSourceExe)) { throw "Taşınabilir SetupBuilder.exe üretilemedi." }

$portableExe = Join-Path $releaseDir "SetupBuilder-$cleanVersion-Portable.exe"
Copy-Item -Path $portableSourceExe -Destination $portableExe -Force

# 4/4: SHA-256 doğrulama özetleri
Write-Host ""
Write-Host "=== 4/4 SHA256SUMS.txt yazılıyor ==="
$checksumsPath = Join-Path $releaseDir "SHA256SUMS.txt"
$lines = foreach ($file in @($setupExe, $portableExe)) {
    $hash = (Get-FileHash -Path $file -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $(Split-Path -Leaf $file)"
}
$lines | Set-Content -Path $checksumsPath -Encoding utf8

Write-Host ""
Write-Host "=== Release Çıktıları ==="
foreach ($file in @($setupExe, $portableExe)) {
    $sizeMb = [Math]::Round((Get-Item $file).Length / 1MB, 2)
    Write-Host "  $(Split-Path -Leaf $file) : $sizeMb MB"
}
Get-Content -Path $checksumsPath | ForEach-Object { Write-Host "  $_" }
