@echo off
chcp 65001 >nul
rem Marvel Pilates Studio - veritabanı güncelleme
rem 1) derler  2) modelde değişiklik varsa yeni migration oluşturur  3) local veritabanına uygular
rem Çıktı: tools\veritabani.log
setlocal EnableDelayedExpansion
set ROOT=%~dp0..
set LOG=%~dp0veritabani.log
set EF=dotnet ef --project "%ROOT%\Mps2024.Project.DataAccess" --startup-project .
cd /d "%ROOT%\Mps2024.Project.WEB.UI"

echo === %date% %time% === > "%LOG%"
echo [1/4] dotnet-ef aracı hazırlanıyor...
dotnet tool restore >> "%LOG%" 2>&1 || goto hata

echo [2/4] Proje derleniyor...
dotnet build "%ROOT%\Mps2024.sln" -v q -nologo >> "%LOG%" 2>&1 || goto hata

echo [3/4] Tablolarda değişiklik var mı bakılıyor...
%EF% migrations has-pending-model-changes --no-build >> "%LOG%" 2>&1
if errorlevel 1 (
    for /f %%t in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMddHHmm"') do set ZAMAN=%%t
    %EF% migrations add Guncelleme_!ZAMAN! --no-build >> "%LOG%" 2>&1 || goto hata
    echo       Yeni migration oluşturuldu.
    dotnet build "%ROOT%\Mps2024.sln" -v q -nologo >> "%LOG%" 2>&1 || goto hata
) else (
    echo       Değişiklik yok.
)

echo [4/4] Veritabanı güncelleniyor...
%EF% database update --no-build >> "%LOG%" 2>&1 || goto hata

echo.
echo Tamamlandı. Ayrıntılar: tools\veritabani.log
goto son

:hata
echo.
echo HATA oluştu. Ayrıntılar: tools\veritabani.log
:son
echo.
pause
