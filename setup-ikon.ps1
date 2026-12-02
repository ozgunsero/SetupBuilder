<#
.SYNOPSIS
    Engine projesine ApplicationIcon ekler/gunceller.
.DESCRIPTION
    SETUP-IKON.bat tarafindan cagrilir. Ayri dosya olmasinin sebebi:
    PowerShell kodu "<" ve ">" karakterleri iceriyor; bunlar batch'te
    yonlendirme operatorudur ve echo ile guvenle yazilamaz.
#>
param([Parameter(Mandatory)][string]$Path)

$ErrorActionPreference = 'Stop'
$t  = [IO.File]::ReadAllText($Path)
$nl = [Environment]::NewLine

if ($t -match '<ApplicationIcon>') {
    $t = [regex]::Replace($t, '<ApplicationIcon>[^<]*</ApplicationIcon>', '<ApplicationIcon>setup.ico</ApplicationIcon>')
    Write-Host '  [2/3]  csproj guncellendi - mevcut ApplicationIcon degistirildi.'
}
else {
    # ApplicationManifest satirinin hemen ustune ekle; ikisi de win32 kaynagina gider.
    $hedef = '<ApplicationManifest>app.manifest</ApplicationManifest>'
    if ($t -notmatch [regex]::Escape($hedef)) {
        Write-Host '  HATA: csproj icinde ApplicationManifest satiri bulunamadi.'
        exit 1
    }

    $yeni  = '<!-- Setup.exe ikonu. SETUP-IKON.bat tarafindan yonetilir. -->' + $nl
    $yeni += '    <ApplicationIcon>setup.ico</ApplicationIcon>' + $nl
    $yeni += '    ' + $hedef

    $t = [regex]::new([regex]::Escape($hedef)).Replace($t, $yeni, 1)
    Write-Host '  [2/3]  csproj guncellendi - ApplicationIcon eklendi.'
}

[IO.File]::WriteAllText($Path, $t, (New-Object Text.UTF8Encoding $false))
exit 0
