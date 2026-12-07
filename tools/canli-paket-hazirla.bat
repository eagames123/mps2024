@echo off
chcp 65001 >nul
rem Marvel Pilates Studio - canlıya yüklenecek paketi hazırlar.
rem Çıktı: publish\site\ (sunucuya yüklenecek dosyalar) ve publish\veritabani-guncelle.sql
rem Log: tools\paket.log   Ayrıntı: CANLIYA-GECIS.md
setlocal
set ROOT=%~dp0..
set LOG=%~dp0paket.log
set CIKTI=%ROOT%\publish

echo Paket hazırlanıyor... (birkaç dakika sürebilir)
echo Paket: %date% %time% > "%LOG%"

if exist "%CIKTI%\site" rmdir /s /q "%CIKTI%\site"

cd /d "%ROOT%\Mps2024.Project.WEB.UI"
dotnet tool restore >> "%LOG%" 2>&1 || goto hata

echo [1/2] Site derleniyor (Release)...
dotnet publish -c Release -o "%CIKTI%\site" -nologo >> "%LOG%" 2>&1 || goto hata

rem Local ayar dosyaları pakete girmesin (Development ayarı canlıda okunmaz ama yine de taşınmaz)
del /q "%CIKTI%\site\appsettings.Development.json" 2>nul
del /q "%CIKTI%\site\appsettings.Local.json" 2>nul

echo [2/2] Veritabanı güncelleme betiği oluşturuluyor...
dotnet ef migrations script --idempotent --project "%ROOT%\Mps2024.Project.DataAccess" --startup-project . -o "%CIKTI%\veritabani-guncelle.sql" >> "%LOG%" 2>&1 || goto hata

dotnet build-server shutdown >nul 2>&1
echo.
echo TAMAM.
echo   Sunucuya yüklenecek klasör: publish\site
echo   Veritabanı betiği:          publish\veritabani-guncelle.sql
echo   Sunucudaki appsettings.Production.json, wwwroot\uploads ve App_Data klasörlerini SİLMEYİN.
goto son

:hata
dotnet build-server shutdown >nul 2>&1
echo.
echo HATA oluştu. Ayrıntı: tools\paket.log

:son
pause
