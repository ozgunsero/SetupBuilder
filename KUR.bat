@echo off
setlocal enabledelayedexpansion
title Custom Installer ^& Setup Builder

rem ============================================================
rem  Setup Builder - Kurulum ve Derleme Menusu
rem
rem  Bu dosyayi cift tiklayarak calistirin.
rem  Tum islemler bu dosyanin bulundugu klasore goredir.
rem ============================================================

cd /d "%~dp0"
set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"
set "BUILDEREXE=%ROOT%\artifacts\builder\SetupBuilder.exe"

rem --- .NET SDK var mi? ---------------------------------------
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo.
    echo  HATA: .NET SDK bulunamadi.
    echo.
    echo  Once .NET 10 SDK kurun: https://dotnet.microsoft.com/download
    echo.
    pause
    exit /b 1
)

:menu
cls
echo.
echo  ============================================================
echo    Custom Installer ^& Setup Builder
echo  ============================================================
echo.
echo    Klasor: %ROOT%
echo.
echo    [1]  TAM KURULUM  - derle + Engine + Builder.exe + DemoApp
echo.
echo    [2]  Solution derle
echo    [3]  Engine sablonunu yayinla   - Setup.exe uretmek icin sart
echo    [4]  DemoApp ornegini yayinla   - test icin
echo    [5]  Builder'i EXE olarak yayinla
echo.
echo    [6]  Builder'i BASLAT
echo    [7]  Masaustune kisayol olustur
echo.
echo    [8]  Temizle  - bin / obj / artifacts sil
echo    [9]  Durum    - neler hazir?
echo.
echo    [0]  Cikis
echo.
set "secim="
set /p "secim=  Seciminiz: "

if "%secim%"=="1" goto tumu
if "%secim%"=="2" goto derle
if "%secim%"=="3" goto engine
if "%secim%"=="4" goto demo
if "%secim%"=="5" goto builderexe
if "%secim%"=="6" goto builder
if "%secim%"=="7" goto kisayol
if "%secim%"=="8" goto temizle
if "%secim%"=="9" goto durum
if "%secim%"=="0" exit /b 0
goto menu

rem ============================================================
:tumu
cls
echo.
echo  === 1/4  Solution derleniyor ===
echo.
call :do_derle || goto hata
echo.
echo  === 2/4  Engine sablonu yayinlaniyor ===
echo.
call :do_engine || goto hata
echo.
echo  === 3/4  Builder EXE olarak yayinlaniyor ===
echo.
call :do_builderexe || goto hata
echo.
echo  === 4/4  DemoApp ornegi yayinlaniyor ===
echo.
call :do_demo || goto hata
echo.
echo  ------------------------------------------------------------
echo   HAZIR.
echo.
echo   Builder:  %ROOT%\artifacts\builder\SetupBuilder.exe
echo.
echo   [6] ile baslatabilir, [7] ile masaustune kisayol koyabilirsiniz.
echo  ------------------------------------------------------------
echo.
pause
goto menu

rem ============================================================
:derle
cls
call :do_derle || goto hata
echo.
pause
goto menu

:do_derle
dotnet build "%ROOT%\SetupBuilder.sln" -c Release
if errorlevel 1 exit /b 1
echo.
echo   Derleme tamam.
exit /b 0

rem ============================================================
:engine
cls
call :do_engine || goto hata
echo.
pause
goto menu

:do_engine
rem Onceki cikti kalintilari yeni yayini kirletmesin.
if exist "%ROOT%\artifacts\engine\win-x64" rd /s /q "%ROOT%\artifacts\engine\win-x64"

rem Self-contained + tek dosya: hedef bilgisayarda .NET Runtime GEREKMEZ.
dotnet publish "%ROOT%\src\SetupBuilder.Engine\SetupBuilder.Engine.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:DebugType=none ^
    -o "%ROOT%\artifacts\engine\win-x64"
if errorlevel 1 exit /b 1

set "ENGINE=%ROOT%\artifacts\engine\win-x64\InstallerEngine.exe"
if not exist "%ENGINE%" (
    echo.
    echo   HATA: Beklenen cikti olusmadi.
    exit /b 1
)

for %%F in ("%ENGINE%") do set /a ENGMB=%%~zF/1048576
echo.
echo   Engine sablonu hazir:
echo     %ENGINE%
echo     Boyut: yaklasik !ENGMB! MB
echo.
echo   Builder'da "Derleme" sekmesinde bu yolu secin.
exit /b 0

rem ============================================================
:demo
cls
call :do_demo || goto hata
echo.
pause
goto menu

:do_demo
if not exist "%ROOT%\samples\DemoApp\DemoApp.csproj" (
    echo.
    echo   HATA: samples\DemoApp bulunamadi.
    echo   Adim 6 zip'ini bu klasore actiginizdan emin olun.
    exit /b 1
)

if exist "%ROOT%\samples\DemoApp\publish" rd /s /q "%ROOT%\samples\DemoApp\publish"

rem Bilerek self-contained: kurulan uygulama hedef makinede
rem .NET Runtime aramasin, uctan uca test gercekci olsun.
dotnet publish "%ROOT%\samples\DemoApp\DemoApp.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -o "%ROOT%\samples\DemoApp\publish"
if errorlevel 1 exit /b 1

echo.
echo   DemoApp hazir. Builder'da bu degerleri kullanin:
echo     Kaynak klasor : %ROOT%\samples\DemoApp\publish
echo     Ana exe       : DemoApp.exe
echo     Lisans        : %ROOT%\samples\DemoApp\license.txt
echo     Ikon          : %ROOT%\samples\DemoApp\app.ico
exit /b 0

rem ============================================================
:builderexe
cls
call :do_builderexe || goto hata
echo.
pause
goto menu

:do_builderexe
call "%ROOT%\build\builder-yayinla.bat" nopause
exit /b %errorlevel%

rem ============================================================
:builder
cls
echo.
rem Yayinlanmis exe varsa onu kullan - aninda acilir, derleme beklemez.
if exist "%BUILDEREXE%" goto :builder_exe

echo   Yayinlanmis Builder bulunamadi, kaynaktan calistiriliyor...
echo   Daha hizli acilis icin once [5] ile EXE olarak yayinlayin.
echo.
start "" dotnet run --project "%ROOT%\src\SetupBuilder.App" -c Release
timeout /t 3 >nul
goto menu

:builder_exe
echo   Builder baslatiliyor:
echo     %BUILDEREXE%
echo.
start "" "%BUILDEREXE%"
timeout /t 2 >nul
goto menu

rem ============================================================
:kisayol
cls
echo.
if not exist "%BUILDEREXE%" goto :kisayol_yok

rem Kisayolu WScript.Shell ile olustur. PowerShell -Command kullaniyoruz;
rem ExecutionPolicy kisiti yalnizca .ps1 DOSYALARINI etkiler, -Command'i degil.
powershell -NoProfile -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Desktop')+'\Setup Builder.lnk'); $s.TargetPath='%BUILDEREXE%'; $s.WorkingDirectory='%ROOT%\artifacts\builder'; $s.Description='Custom Installer and Setup Builder'; $s.Save()"
if errorlevel 1 goto :kisayol_hata

echo   Masaustune "Setup Builder" kisayolu olusturuldu.
echo.
pause
goto menu

:kisayol_yok
echo   Once [5] ile Builder'i EXE olarak yayinlayin.
echo.
pause
goto menu

:kisayol_hata
echo   Kisayol olusturulamadi.
echo.
pause
goto menu

rem ============================================================
:temizle
cls
echo.
echo   Silinecek: tum bin\ obj\ klasorleri, artifacts\ (Engine + Builder),
echo              samples\DemoApp\publish\
echo.
set "onay="
set /p "onay=  Emin misiniz? (E/H): "
if /i not "%onay%"=="E" goto menu

echo.
for /d /r "%ROOT%\src" %%D in (bin obj) do if exist "%%D" rd /s /q "%%D"
for /d /r "%ROOT%\samples" %%D in (bin obj) do if exist "%%D" rd /s /q "%%D"
if exist "%ROOT%\artifacts" rd /s /q "%ROOT%\artifacts"
if exist "%ROOT%\samples\DemoApp\publish" rd /s /q "%ROOT%\samples\DemoApp\publish"

echo   Temizlendi.
echo.
pause
goto menu

rem ============================================================
:durum
cls
echo.
echo  ============================================================
echo    Durum
echo  ============================================================
echo.

call :kontrol "Solution"        "%ROOT%\SetupBuilder.sln"
call :kontrol "Core - derlenmis"     "%ROOT%\src\SetupBuilder.Core\bin\Release\net10.0\SetupBuilder.Core.dll"
call :kontrol "Engine sablonu"  "%ROOT%\artifacts\engine\win-x64\InstallerEngine.exe"
call :kontrol "Builder EXE"     "%BUILDEREXE%"
call :kontrol "DemoApp kaynak"  "%ROOT%\samples\DemoApp\DemoApp.csproj"
call :kontrol "DemoApp yayin"   "%ROOT%\samples\DemoApp\publish\DemoApp.exe"
call :kontrol "Test kilavuzu"   "%ROOT%\docs\TESTING.md"

echo.
pause
goto menu

:kontrol
rem DIKKAT: Burada PARANTEZLI BLOK KULLANILMAZ.
rem %~1 metni ")" icerirse (ornegin "Core (derlenmis)"), bu karakter
rem if blogunu erken kapatir ve satir bolunur. Bu yuzden duz goto ile yazildi.
if exist %2 goto :kontrol_var
echo    [ EKSIK  ]  %~1
exit /b 0

:kontrol_var
echo    [ VAR    ]  %~1
exit /b 0

rem ============================================================
:hata
echo.
echo  ------------------------------------------------------------
echo   ISLEM BASARISIZ. Yukaridaki hata mesajina bakin.
echo  ------------------------------------------------------------
echo.
pause
goto menu
