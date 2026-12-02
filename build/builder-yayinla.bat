@echo off
rem ============================================================
rem  Builder arayuzunu tek bir EXE olarak yayinlar.
rem  Cikti: artifacts\builder\SetupBuilder.exe
rem
rem  Kullanim:
rem    builder-yayinla.bat              cerceve bagimli, ~5 MB
rem    builder-yayinla.bat self         bagimsiz, ~70 MB
rem    builder-yayinla.bat nopause      sonda beklemez
rem    builder-yayinla.bat self nopause
rem
rem  Cerceve bagimli surum, makinede .NET 8 Desktop Runtime
rem  bulunmasini gerektirir. SDK ile derliyorsaniz zaten vardir.
rem ============================================================

setlocal enabledelayedexpansion
set "ROOT=%~dp0.."
set "OUT=%ROOT%\artifacts\builder"

set "SC=false"
set "ETIKET=cerceve bagimli"
set "BEKLE=1"

rem DIKKAT: burada parantezli blok yok. Blok icindeki metinde ")" gecerse
rem cmd blogu erken kapatir - daha once bu tuzaga dustuk.
set "SIKISTIR="

if /i "%1"=="self" set "SC=true"
if /i "%1"=="self" set "ETIKET=bagimsiz - self-contained"

rem EnableCompressionInSingleFile YALNIZCA self-contained yayinda desteklenir.
rem Cerceve bagimli yayinda verilirse NETSDK1176 hatasi alinir.
if /i "%1"=="self" set "SIKISTIR=-p:EnableCompressionInSingleFile=true"

if /i "%1"=="nopause" set "BEKLE=0"
if /i "%2"=="nopause" set "BEKLE=0"

echo.
echo  Builder yayinlaniyor... [%ETIKET%]
echo.

if exist "%OUT%" rd /s /q "%OUT%"

dotnet publish "%ROOT%\src\SetupBuilder.App\SetupBuilder.App.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained %SC% ^
    -p:PublishSingleFile=true ^
    %SIKISTIR% ^
    -p:DebugType=none ^
    -o "%OUT%"
if errorlevel 1 goto :hata

if not exist "%OUT%\SetupBuilder.exe" goto :hata

rem --- Engine sablonunu Builder'in YANINA kopyala --------------
rem Boylece Builder nerede olursa olsun sablonu otomatik bulur;
rem kullanici "Derleme" sekmesinde yolu elle secmek zorunda kalmaz.
set "ENGINE=%ROOT%\artifacts\engine\win-x64\InstallerEngine.exe"
if not exist "%ENGINE%" goto :engine_yok
copy /y "%ENGINE%" "%OUT%\InstallerEngine.exe" >nul
echo  Engine sablonu Builder'in yanina kopyalandi.
goto :ozet

:engine_yok
echo.
echo  UYARI: Engine sablonu bulunamadi.
echo  Menuden once [3] Engine sablonunu yayinlayin, sonra bunu tekrar calistirin.

:ozet
for %%F in ("%OUT%\SetupBuilder.exe") do set /a MB=%%~zF/1048576
echo.
echo  Hazir:  %OUT%\SetupBuilder.exe   [yaklasik !MB! MB]
echo.
if "%BEKLE%"=="1" pause
exit /b 0

:hata
echo.
echo  Builder yayinlanamadi.
if "%BEKLE%"=="1" pause
exit /b 1
