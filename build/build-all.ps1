<#
.SYNOPSIS
    Tum zinciri derler: Core + Engine + App, ardindan Engine sablonunu yayinlar.

.DESCRIPTION
    Sirasi onemlidir:
      1. Solution derlenir (uc proje de temiz mi?)
      2. Engine self-contained tek dosya olarak publish edilir
      3. Builder App calistirilabilir hale gelir

.EXAMPLE
    .\build\build-all.ps1
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

Write-Host "=== 1/2  Solution derleniyor ===" -ForegroundColor Cyan
dotnet build (Join-Path $root 'SetupBuilder.sln') --configuration $Configuration
if ($LASTEXITCODE -ne 0) { throw "Derleme basarisiz." }

Write-Host ""
Write-Host "=== 2/2  Engine sablonu yayinlaniyor ===" -ForegroundColor Cyan
& (Join-Path $PSScriptRoot 'publish-engine.ps1') -Configuration $Configuration

Write-Host ""
Write-Host "Hazir. Builder'i baslatmak icin:" -ForegroundColor Green
Write-Host "  dotnet run --project src\SetupBuilder.App -c $Configuration"
