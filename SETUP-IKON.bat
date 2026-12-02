@echo off
rem ============================================================
rem  Setup.exe dosyasinin IKONUNU ayarlar.
rem
rem  KULLANIM  (ikisi de olur):
rem    - .ico dosyasini bu .bat UZERINE SURUKLEYIP BIRAKIN
rem    - veya:  SETUP-IKON.bat "C:\yol\app.ico"
rem
rem  ONEMLI: setup-ikon.ps1 bu .bat ile AYNI KLASORDE olmali.
rem
rem  NEDEN SABLONA YAZIYORUZ:
rem    Ikon, PE dosyasinin kaynak bolumunde durur. Uretilmis bir
rem    Setup.exe'de bunu degistirmek dosyayi yeniden yazar ve sondaki
rem    payload ile .NET single-file paketinin ofsetlerini bozar -
rem    exe hic acilmaz. Bu yuzden ikon, payload eklenmeden ONCE
rem    sablona konur. Setup.exe sablonun kaynaklarini oldugu gibi
rem    tasidigi icin ikon sag salim gelir.
rem ============================================================

setlocal
cd /d "%~dp0"

set "BATDIR=%~dp0"
if "%BATDIR:~-1%"=="\" set "BATDIR=%BATDIR:~0,-1%"

rem --- SetupBuilder.sln dosyasini yukari dogru ara ------------
rem Boylece bu .bat proje icinde herhangi bir alt klasorde de
rem calisir; zip'in nereye acildigi onemli olmaz.
set "ARA=%BATDIR%"
set "DERINLIK=0"

:ara_dongu
if exist "%ARA%\SetupBuilder.sln" goto :bulundu
set /a DERINLIK+=1
if %DERINLIK% GEQ 8 goto :koktabulunamadi
for %%P in ("%ARA%") do set "UST=%%~dpP"
if "%UST:~-1%"=="\" set "UST=%UST:~0,-1%"
if /i "%UST%"=="%ARA%" goto :koktabulunamadi
set "ARA=%UST%"
goto :ara_dongu

:bulundu
set "ROOT=%ARA%"
set "PROJ=%ROOT%\src\SetupBuilder.Engine\SetupBuilder.Engine.csproj"
set "ICOHEDEF=%ROOT%\src\SetupBuilder.Engine\setup.ico"
set "OUT=%ROOT%\artifacts\engine\win-x64"
set "PS1=%BATDIR%\setup-ikon.ps1"

cls
echo.
echo  ============================================================
echo    Setup.exe ikonu
echo  ============================================================
echo.
echo   Proje koku : %ROOT%
echo.

if not exist "%PROJ%" goto :projyok
if not exist "%PS1%" goto :ps1yok

set "KAYNAK=%~1"
if not "%KAYNAK%"=="" goto :kontrol

echo   .ico dosyasinin tam yolunu girin,
echo   veya bu pencereyi kapatip .ico dosyasini bu .bat uzerine surukleyin.
echo.
set /p "KAYNAK=  Ikon yolu: "
if "%KAYNAK%"=="" exit /b 0
set "KAYNAK=%KAYNAK:"=%"

:kontrol
if not exist "%KAYNAK%" goto :ikonyok

echo   Kaynak ikon : %KAYNAK%
echo   Hedef       : %ICOHEDEF%
echo.

copy /y "%KAYNAK%" "%ICOHEDEF%" >nul
if errorlevel 1 goto :kopyahata
echo   [1/3]  Ikon projeye kopyalandi.

powershell -NoProfile -ExecutionPolicy Bypass -File "%PS1%" -Path "%PROJ%"
if errorlevel 1 goto :csprojhata

echo   [3/3]  Engine sablonu yeniden yayinlaniyor...
echo.

if exist "%OUT%" rd /s /q "%OUT%"

dotnet publish "%PROJ%" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:DebugType=none ^
    -o "%OUT%"
if errorlevel 1 goto :yayinhata
if not exist "%OUT%\InstallerEngine.exe" goto :yayinhata

rem Builder'in yanindaki kopyayi da tazele; eski ikonlu surum kalmasin.
if exist "%ROOT%\artifacts\builder\SetupBuilder.exe" copy /y "%OUT%\InstallerEngine.exe" "%ROOT%\artifacts\builder\InstallerEngine.exe" >nul

echo.
echo  ------------------------------------------------------------
echo   TAMAM
echo  ------------------------------------------------------------
echo.
echo   Sablon: %OUT%\InstallerEngine.exe
echo.
echo   Simdi Builder'i acip Setup.exe'yi YENIDEN URETIN.
echo   Elinizdeki Setup.exe icinde hala eski sablon gomulu.
echo.
echo   NOT: Windows Gezgini ikonlari onbellege alir. Yeni Setup.exe
echo        hala eski gorunuyorsa klasoru F5 ile yenileyin veya
echo        dosyayi baska bir klasore tasiyip bakin.
echo.
echo   FARKLI URUN = FARKLI IKON:
echo     Uretilen InstallerEngine.exe dosyasini baska bir klasore
echo     kopyalayin, sonra Builder'in "Derleme" sekmesinde o kopyanin
echo     yolunu secin. Her urun kendi sablonunu kullanabilir.
echo.
pause
exit /b 0

rem ============================================================
:koktabulunamadi
echo   HATA: SetupBuilder.sln bulunamadi.
echo.
echo   Bu .bat dosyasini D:\SetupBuilder icine koyun.
echo   Su an bulundugu yer:
echo     %BATDIR%
echo.
pause
exit /b 1

:projyok
echo   HATA: Engine projesi bulunamadi:
echo     %PROJ%
echo.
pause
exit /b 1

:ps1yok
echo   HATA: setup-ikon.ps1 bulunamadi.
echo.
echo   Zip'teki IKI dosyayi da ayni klasore cikarin:
echo     SETUP-IKON.bat
echo     setup-ikon.ps1
echo.
pause
exit /b 1

:ikonyok
echo   HATA: Ikon dosyasi bulunamadi:
echo     %KAYNAK%
echo.
pause
exit /b 1

:kopyahata
echo   HATA: Ikon projeye kopyalanamadi.
echo.
pause
exit /b 1

:csprojhata
echo.
echo   HATA: csproj guncellenemedi.
echo.
pause
exit /b 1

:yayinhata
echo.
echo   HATA: Engine yayinlanamadi.
echo.
echo   Ikonunuz gecerli bir .ico dosyasi mi? Uzantisi .ico olan ama
echo   aslinda PNG/JPG olan dosyalar derlemeyi bozar.
echo.
pause
exit /b 1
