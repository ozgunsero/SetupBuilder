<#
.SYNOPSIS
    Test icin ornek uygulamayi (DemoApp) yayinlar.

.DESCRIPTION
    Cikti klasoru, Builder'da "Kaynak klasor" olarak secilecek olan klasordur.
    Cikti: samples\DemoApp\publish\

.EXAMPLE
    .\samples\publish-demo.ps1
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'DemoApp\DemoApp.csproj'
$output = Join-Path $PSScriptRoot 'DemoApp\publish'

if (Test-Path $output) { Remove-Item $output -Recurse -Force }

Write-Host "DemoApp yayinlaniyor..." -ForegroundColor Cyan

# Bilerek self-contained: kurulan uygulamanin hedef makinede
# .NET Runtime aramamasi icin. Boylece uctan uca test gercekci olur.
dotnet publish $project `
    --configuration $Configuration `
    --runtime win-x64 `
    --self-contained true `
    --output $output

if ($LASTEXITCODE -ne 0) { throw "dotnet publish basarisiz oldu." }

$count = (Get-ChildItem $output -Recurse -File).Count
$size = [math]::Round(((Get-ChildItem $output -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), 1)

Write-Host ""
Write-Host "Tamamlandi." -ForegroundColor Green
Write-Host "  Kaynak klasor : $output"
Write-Host "  Dosya sayisi  : $count"
Write-Host "  Toplam boyut  : $size MB"
Write-Host "  Ana exe       : DemoApp.exe"
