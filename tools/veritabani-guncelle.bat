@echo off
chcp 65001 >nul
rem Marvel Pilates Studio - veritabanı güncelleme (6. adım: pilates tabloları)
rem 1) derler  2) migration yoksa oluşturur  3) local veritabanına uygular. Çıktı: tools\veritabani.log
setlocal
set ROOT=%~dp0..
set LOG=%~dp0veritabani.log
cd /d "%ROOT%\Mps2024.Project.WEB.UI"

echo === %date% %time% === > "%LOG%"
echo [1/4] dotnet-ef aracı hazırlanıyor...
dotnet tool restore >> "%LOG%" 2>&1 || goto hata

echo [2/4] Proje derleniyor...
dotnet build "%ROOT%\Mps2024.sln" -v q -nologo >> "%LOG%" 2>&1 || goto hata

echo [3/4] Migration kontrol ediliyor...
dir /b "%ROOT%\Mps2024.Project.DataAccess\Migrations\*_PilatesTablolari.cs" >nul 2>&1
if errorlevel 1 (
    dotnet ef migrations add PilatesTablolari --project "%ROOT%\Mps2024.Project.DataAccess" --startup-project . >> "%LOG%" 2>&1 || goto hata
    echo       PilatesTablolari migration'ı oluşturuldu.
) else (
    echo       PilatesTablolari zaten var, atlandı.
)

echo [4/4] Veritabanı güncelleniyor...
dotnet ef database update --project "%ROOT%\Mps2024.Project.DataAccess" --startup-project . >> "%LOG%" 2>&1 || goto hata

echo.
echo Tamamlandı. Ayrıntılar: tools\veritabani.log
goto son

:hata
echo.
echo HATA oluştu. Ayrıntılar: tools\veritabani.log
:son
echo.
pause
