<#
.SYNOPSIS
    InstallerEngine.exe şablonunu bağımsız (self-contained), tek dosya olarak yayınlar.

.DESCRIPTION
    Builder App'in Setup.exe üretebilmesi için ÖNCE bu script çalıştırılmalıdır.
    Çıktı: artifacts\engine\InstallerEngine.exe

    Bu exe hedef bilgisayarda .NET Runtime kurulu olmasını GEREKTİRMEZ.

.PARAMETER Configuration
    Release (varsayılan) veya Debug.

.PARAMETER Runtime
    Hedef çalışma zamanı kimliği. Varsayılan: win-x64.

.EXAMPLE
    .\build\publish-engine.ps1
    .\build\publish-engine.ps1 -Runtime win-arm64
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'

# Script nerede olursa olsun solution kökünü bul.
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\SetupBuilder.Engine\SetupBuilder.Engine.csproj'
$output = Join-Path $root "artifacts\engine\$Runtime"

if (-not (Test-Path $project)) {
    throw "Engine projesi bulunamadi: $project"
}

Write-Host "Engine yayinlaniyor..." -ForegroundColor Cyan
Write-Host "  Yapilandirma : $Configuration"
Write-Host "  Runtime      : $Runtime"
Write-Host "  Cikti        : $output"
Write-Host ""

# Onceki cikti kalintilari yeni yayini kirletmesin.
if (Test-Path $output) { Remove-Item $output -Recurse -Force }

dotnet publish $project `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    --output $output

if ($LASTEXITCODE -ne 0) { throw "dotnet publish basarisiz oldu (kod $LASTEXITCODE)." }

$exe = Join-Path $output 'InstallerEngine.exe'
if (-not (Test-Path $exe)) { throw "Beklenen cikti olusmadi: $exe" }

$sizeMb = [math]::Round((Get-Item $exe).Length / 1MB, 1)

Write-Host ""
Write-Host "Tamamlandi." -ForegroundColor Green
Write-Host "  Sablon : $exe"
Write-Host "  Boyut  : $sizeMb MB"
Write-Host ""
Write-Host "Builder App'te 'Derleme' sekmesinde bu yolu secin." -ForegroundColor Yellow
