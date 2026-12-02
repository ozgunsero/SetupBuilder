@echo off
rem Solution'i derler + Engine sablonunu yayinlar.
rem Menusuz, tek islem. Otomasyon/CI icin uygundur.

setlocal
set "ROOT=%~dp0.."

echo === 1/2  Solution derleniyor ===
dotnet build "%ROOT%\SetupBuilder.sln" -c Release || goto :hata

echo.
echo === 2/2  Engine sablonu yayinlaniyor ===
call "%~dp0engine-yayinla.bat" || goto :hata

echo.
echo Hazir.
if "%1"=="" pause
exit /b 0

:hata
echo.
echo BASARISIZ.
if "%1"=="" pause
exit /b 1
