@echo off
rem InstallerEngine.exe sablonunu bagimsiz (self-contained), tek dosya yayinlar.
rem Builder'in Setup.exe uretebilmesi icin ONCE bu calismalidir.
rem Cikti: artifacts\engine\win-x64\InstallerEngine.exe

setlocal enabledelayedexpansion
set "ROOT=%~dp0.."
set "OUT=%ROOT%\artifacts\engine\win-x64"

if exist "%OUT%" rd /s /q "%OUT%"

dotnet publish "%ROOT%\src\SetupBuilder.Engine\SetupBuilder.Engine.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:DebugType=none ^
    -o "%OUT%"
if errorlevel 1 goto :hata

if not exist "%OUT%\InstallerEngine.exe" goto :hata

for %%F in ("%OUT%\InstallerEngine.exe") do set /a MB=%%~zF/1048576
echo.
echo Engine sablonu hazir: %OUT%\InstallerEngine.exe  (yaklasik !MB! MB)
if "%1"=="" pause
exit /b 0

:hata
echo.
echo Engine yayinlanamadi.
if "%1"=="" pause
exit /b 1
