@echo off
rem Test icin ornek uygulamayi (DemoApp) yayinlar.
rem Cikti klasoru, Builder'da "Kaynak klasor" olarak secilecek olan klasordur.

setlocal
set "ROOT=%~dp0.."
set "OUT=%ROOT%\samples\DemoApp\publish"

if not exist "%ROOT%\samples\DemoApp\DemoApp.csproj" (
    echo HATA: samples\DemoApp bulunamadi.
    if "%1"=="" pause
    exit /b 1
)

if exist "%OUT%" rd /s /q "%OUT%"

dotnet publish "%ROOT%\samples\DemoApp\DemoApp.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -o "%OUT%"
if errorlevel 1 goto :hata

echo.
echo DemoApp hazir.
echo   Kaynak klasor : %OUT%
echo   Ana exe       : DemoApp.exe
if "%1"=="" pause
exit /b 0

:hata
echo.
echo DemoApp yayinlanamadi.
if "%1"=="" pause
exit /b 1
