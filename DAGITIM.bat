@echo off
rem ============================================================
rem  Setup Builder - Dagitim paketi hazirlar
rem
rem  Tek bir klasor uretir: arkadaslariniza bu klasoru (veya
rem  yanindaki zip'i) gonderirsiniz, calistirmak icin hicbir sey
rem  kurmalari gerekmez.
rem
rem  Kullanim:
rem    DAGITIM.bat            bagimsiz  - .NET GEREKMEZ  (onerilen)
rem    DAGITIM.bat runtime    cerceve bagimli - .NET Desktop Runtime gerekir
rem ============================================================

setlocal enabledelayedexpansion
cd /d "%~dp0"
set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

set "OUT=%ROOT%\artifacts\dagitim\SetupBuilder"
set "TMPENG=%ROOT%\artifacts\dagitim\_engine_tmp"
set "ZIP=%ROOT%\artifacts\SetupBuilder-Portable.zip"

set "SC=true"
set "ETIKET=BAGIMSIZ - hedef makinede .NET GEREKMEZ"
set "SIKISTIR=-p:EnableCompressionInSingleFile=true"

rem DIKKAT: parantezli blok yok - metinde ")" gecerse cmd blogu erken kapatir.
if /i "%1"=="runtime" set "SC=false"
if /i "%1"=="runtime" set "ETIKET=CERCEVE BAGIMLI - .NET Desktop Runtime gerekir"
if /i "%1"=="runtime" set "SIKISTIR="

cls
echo.
echo  ============================================================
echo    Setup Builder - Dagitim Paketi
echo  ============================================================
echo.
echo    Mod    : %ETIKET%
echo    Cikti  : %OUT%
echo    Arsiv  : %ZIP%
echo.

dotnet --version >nul 2>&1
if errorlevel 1 (
    echo   HATA: .NET SDK bulunamadi.
    echo.
    pause
    exit /b 1
)

if exist "%OUT%" rd /s /q "%OUT%"
if exist "%TMPENG%" rd /s /q "%TMPENG%"
if exist "%ZIP%" del /q "%ZIP%"
mkdir "%OUT%" 2>nul

rem ============================================================
echo  === 1/4  Installer Engine sablonu yayinlaniyor ===
echo.
rem Engine HER ZAMAN bagimsiz yayinlanir. Son kullanicinin makinesinde
rem .NET aramamasi gerekir - bu, dagitim modundan bagimsizdir.
dotnet publish "%ROOT%\src\SetupBuilder.Engine\SetupBuilder.Engine.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:DebugType=none ^
    -o "%TMPENG%"
if errorlevel 1 goto :hata
if not exist "%TMPENG%\InstallerEngine.exe" goto :hata

rem Yalnizca exe'yi al; publish klasorundeki diger kalintilari tasima.
copy /y "%TMPENG%\InstallerEngine.exe" "%OUT%\InstallerEngine.exe" >nul
rd /s /q "%TMPENG%"

rem ============================================================
echo.
echo  === 2/4  Builder arayuzu yayinlaniyor ===
echo.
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

rem Publish artiklari dagitima girmesin.
del /q "%OUT%\*.pdb" 2>nul
del /q "%OUT%\*.xml" 2>nul

rem ============================================================
rem Hazir tema arka planlarini pakete kopyala.
rem Builder bu klasoru exe'nin yaninda "temalar" adiyla arar;
rem bulamazsa hazir temalar yine calisir ama gorselleri bos kalir.
if exist "%ROOT%\assets\temalar" (
    mkdir "%OUT%\temalar" 2>nul
    copy /y "%ROOT%\assets\temalar\*.*" "%OUT%\temalar\" >nul
    echo   Hazir tema arka planlari kopyalandi.
)

rem Hazir kaldirma simgesi. Builder bunu exe'nin yaninda arar;
rem bulamazsa kaldirma kisayolu Uninstall.exe'nin simgesine duser.
if exist "%ROOT%\assets\uninstall.ico" (
    copy /y "%ROOT%\assets\uninstall.ico" "%OUT%\uninstall.ico" >nul
    echo   Hazir kaldirma simgesi kopyalandi.
)

rem Lisans (Apache 2.0) ve ucuncu taraf bildirimleri her dagitimda yer almali.
for %%L in (LICENSE NOTICE THIRD-PARTY-NOTICES.txt) do (
    if exist "%ROOT%\%%L" copy /y "%ROOT%\%%L" "%OUT%\%%L" >nul
)
echo   Lisans dosyalari kopyalandi.

rem ============================================================
echo.
echo  === 3/4  Kullanim notu yaziliyor ===

set "NOT=%OUT%\KULLANIM.txt"
> "%NOT%" echo Custom Installer ^& Setup Builder - Tasinabilir Surum
>>"%NOT%" echo =====================================================
>>"%NOT%" echo.
>>"%NOT%" echo KURULUM GEREKMEZ. Bu klasoru istediginiz yere kopyalayin
>>"%NOT%" echo ve SetupBuilder.exe dosyasina cift tiklayin.
>>"%NOT%" echo.
>>"%NOT%" echo Klasordeki dosyalar:
>>"%NOT%" echo.
>>"%NOT%" echo   SetupBuilder.exe      Arayuz. Bunu calistirin.
>>"%NOT%" echo   temalar\              Hazir tema arka planlari. SILMEYIN.
>>"%NOT%" echo   uninstall.ico         Kaldirma kisayolu simgesi. SILMEYIN.
>>"%NOT%" echo   LICENSE               Apache License 2.0 lisans metni.
>>"%NOT%" echo   NOTICE                Telif bildirimi.
>>"%NOT%" echo   THIRD-PARTY-NOTICES.txt  Ucuncu taraf yazilim lisanslari.
>>"%NOT%" echo   InstallerEngine.exe   Kurulum motoru sablonu.
>>"%NOT%" echo                         SILMEYIN, TASIMAYIN, YENIDEN ADLANDIRMAYIN.
>>"%NOT%" echo                         SetupBuilder.exe bunu yanindaki klasorde arar.
>>"%NOT%" echo.
>>"%NOT%" echo NASIL KULLANILIR
>>"%NOT%" echo ----------------
>>"%NOT%" echo 1. Uygulamanizi yayinlayin. Ornek:
>>"%NOT%" echo       dotnet publish -c Release -r win-x64 --self-contained -o C:\cikti
>>"%NOT%" echo.
>>"%NOT%" echo 2. SetupBuilder.exe'yi acin ve sekmeleri doldurun:
>>"%NOT%" echo       Urun               uygulama adi, yayinci, surum
>>"%NOT%" echo       Kaynak ^& Kurulum   cikti klasoru + ana exe
>>"%NOT%" echo       Kisayollar         masaustu / baslat menusu / lisans
>>"%NOT%" echo       Gorunum            ikon, vurgu rengi, dil
>>"%NOT%" echo       Derleme            cikti Setup.exe yolu
>>"%NOT%" echo.
>>"%NOT%" echo 3. "Setup.exe Uret" dugmesine basin.
>>"%NOT%" echo.
>>"%NOT%" echo Ayarlarinizi "Projeyi Kaydet" ile .sbproj olarak saklayabilir,
>>"%NOT%" echo sonraki surumlerde "Proje Ac" ile geri yukleyebilirsiniz.
>>"%NOT%" echo.
>>"%NOT%" echo ONEMLI NOT
>>"%NOT%" echo ----------
>>"%NOT%" echo Uretilen Setup.exe imzasizdir. Windows SmartScreen ilk
>>"%NOT%" echo calistirmada uyari gosterebilir. Bunu kaldirmak icin bir kod
>>"%NOT%" echo imzalama sertifikasi ile imzalamalisiniz - imzalama islemi
>>"%NOT%" echo Setup.exe URETILDIKTEN SONRA yapilmalidir.

rem ============================================================
echo.
echo  === 4/4  Zip arsivi olusturuluyor ===
powershell -NoProfile -Command "Compress-Archive -Path '%OUT%' -DestinationPath '%ZIP%' -CompressionLevel Optimal -Force"
if errorlevel 1 echo   UYARI: Zip olusturulamadi, klasoru elle sikistirin.

rem ============================================================
echo.
echo  ------------------------------------------------------------
echo   DAGITIM PAKETI HAZIR
echo  ------------------------------------------------------------
echo.
echo   Klasor:
echo     %OUT%
echo.
for %%F in ("%OUT%\SetupBuilder.exe")    do set /a A=%%~zF/1048576
for %%F in ("%OUT%\InstallerEngine.exe") do set /a B=%%~zF/1048576
echo     SetupBuilder.exe       yaklasik !A! MB
echo     InstallerEngine.exe    yaklasik !B! MB
echo     KULLANIM.txt
echo.
if exist "%ZIP%" for %%F in ("%ZIP%") do set /a Z=%%~zF/1048576
if exist "%ZIP%" echo   Gonderilecek arsiv:
if exist "%ZIP%" echo     %ZIP%   [yaklasik !Z! MB]
echo.
echo   Arkadaslariniz zip'i acip SetupBuilder.exe'ye cift tiklar.
if /i "%1"=="runtime" echo   NOT: Bu modda hedef makinede .NET Desktop Runtime kurulu olmalidir.
echo.
pause
exit /b 0

:hata
echo.
echo  ------------------------------------------------------------
echo   BASARISIZ. Yukaridaki hata mesajina bakin.
echo  ------------------------------------------------------------
echo.
pause
exit /b 1
