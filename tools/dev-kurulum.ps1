# Marvel Pilates Studio - local geliştirme kurulumu
# 1) .NET SDK kontrolü  2) git durumu  3) ilk yönetici için User Secrets  4) derleme  5) (isteğe bağlı) siteyi başlatma
# Çıktılar tools\*.log dosyalarına yazılır. Şifre hiçbir log dosyasına yazılmaz.

$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
$OutputEncoding = New-Object System.Text.UTF8Encoding($false)

$tools = $PSScriptRoot
$root  = Split-Path -Parent $tools
$web   = Join-Path $root 'Mps2024.Project.WEB.UI'
$sln   = Join-Path $root 'Mps2024.sln'
$log   = Join-Path $tools 'kurulum.log'

function Log([string]$msg) {
    Write-Host $msg
    Add-Content -Path $log -Value $msg -Encoding UTF8
}

Set-Content -Path $log -Value "Kurulum: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -Encoding UTF8

# 1) .NET SDK
Log "`n=== 1) .NET SDK ==="
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) {
    Log "HATA: 'dotnet' bulunamadı. .NET 8 SDK kurulmalı: https://dotnet.microsoft.com/download/dotnet/8.0"
    exit 1
}
$sdks = (& dotnet --list-sdks) -join "`n"
Log $sdks
$rts = (& dotnet --list-runtimes) -join "`n"
Log $rts
if ($rts -notmatch 'Microsoft\.AspNetCore\.App 8\.') {
    Log "UYARI: ASP.NET Core 8 çalışma zamanı (runtime) yok; site başlatılamayabilir."
}
if ($sdks -notmatch '(?m)^8\.') {
    Log "UYARI: .NET 8 SDK listede görünmüyor. Proje net8.0 hedefliyor."
}

# 2) git durumu
Log "`n=== 2) git status ==="
if (Get-Command git -ErrorAction SilentlyContinue) {
    $gs = & git -C $root status --short 2>&1 | Out-String
    Set-Content -Path (Join-Path $tools 'git-status.log') -Value $gs -Encoding UTF8
    Log "git status tools\git-status.log dosyasına yazıldı ($((($gs -split "`n") | Where-Object { $_.Trim() }).Count) satır)."
} else {
    Log "git komut satırında bulunamadı (atlandı)."
}

# 3) User Secrets (ilk yönetici)
Log "`n=== 3) İlk yönetici (User Secrets) ==="
$existing = & dotnet user-secrets list --project $web 2>&1 | Out-String
if ($existing -match 'SeedAdmin:Email' -and $existing -match 'SeedAdmin:Password') {
    Log "SeedAdmin ayarları zaten var, atlandı. (Değiştirmek için: dotnet user-secrets remove ...)"
} else {
    $email = Read-Host "Yönetici e-posta adresi"
    while ($true) {
        $p1 = Read-Host "Yönetici şifresi (en az 8 karakter; büyük harf, küçük harf, rakam, sembol)" -AsSecureString
        $p2 = Read-Host "Şifre tekrar" -AsSecureString
        $s1 = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($p1))
        $s2 = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($p2))
        if ($s1 -ne $s2) { Write-Host "Şifreler aynı değil, tekrar deneyin." -ForegroundColor Yellow; continue }
        if ($s1.Contains('"')) { Write-Host 'Şifrede çift tırnak (") kullanmayın, tekrar deneyin.' -ForegroundColor Yellow; continue }
        if ($s1.Length -lt 8 -or $s1 -cnotmatch '[A-Z]' -or $s1 -cnotmatch '[a-z]' -or $s1 -notmatch '\d' -or $s1 -notmatch '[^a-zA-Z0-9]') {
            Write-Host "Şifre kurala uymuyor, tekrar deneyin." -ForegroundColor Yellow; continue
        }
        break
    }
    $out1 = & dotnet user-secrets set "SeedAdmin:Email" "$email" --project $web 2>&1 | Out-String
    $ok1 = ($LASTEXITCODE -eq 0)
    $out2 = & dotnet user-secrets set "SeedAdmin:Password" "$s1" --project $web 2>&1 | Out-String
    $ok2 = ($LASTEXITCODE -eq 0)
    $s1 = $null; $s2 = $null; $out2 = $null
    if ($ok1 -and $ok2) { Log "SeedAdmin ayarları kaydedildi (e-posta: $email)." }
    else { Log "HATA: user-secrets kaydedilemedi. E-posta adımı çıktısı:`n$out1"; exit 1 }
}

# 3b) SMTP şifresi (isteğe bağlı; local'de iletişim formu e-postasını denemek için)
Log "`n=== 3b) E-posta (SMTP) şifresi ==="
$existing = & dotnet user-secrets list --project $web 2>&1 | Out-String
if ($existing -match 'Smtp:Password') {
    Log "Smtp:Password zaten var, atlandı."
} else {
    $ans = Read-Host "iletisim@ e-posta şifresini local için kaydetmek ister misin? Boş geçersen form çalışır ama e-posta gitmez (E/H)"
    if ($ans -match '^[EeYy]') {
        $sp = Read-Host "SMTP şifresi (YENİ şifre; eski şifre artık kullanılmamalı)" -AsSecureString
        $plain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sp))
        if ($plain.Contains('"')) { Log "Şifrede çift tırnak var, kaydedilmedi." }
        else {
            $null = & dotnet user-secrets set "Smtp:Password" "$plain" --project $web 2>&1
            if ($LASTEXITCODE -eq 0) { Log "Smtp:Password kaydedildi." } else { Log "HATA: Smtp:Password kaydedilemedi." }
        }
        $plain = $null
    } else {
        Log "SMTP şifresi atlandı (e-posta gönderimi local'de kapalı)."
    }
}

# 4) Derleme
Log "`n=== 4) dotnet build ==="
$buildLog = Join-Path $tools 'build.log'
# -nodeReuse:false: derleme bitince MSBuild süreçleri bellekte kalmaz (8 GB RAM için)
& dotnet build $sln -nologo -v minimal -nodeReuse:false 2>&1 | Tee-Object -FilePath $buildLog
$buildExit = $LASTEXITCODE
# Arka planda kalan derleyici sunucularını (VBCSCompiler, Razor) kapat, belleği boşalt
& dotnet build-server shutdown *> $null
$global:LASTEXITCODE = $buildExit
if ($LASTEXITCODE -eq 0) { Log "DERLEME BAŞARILI." } else { Log "DERLEME HATALI. Ayrıntı: tools\build.log"; exit 1 }

# 5) Çalıştırma
Log "`n=== 5) Siteyi başlat ==="
$ans = Read-Host "Site şimdi başlatılsın mı? http://localhost:5165 (E/H)"
if ($ans -match '^[EeYy]') {
    Log "Site başlatılıyor. Durdurmak için bu pencerede Ctrl+C. Çıktı: tools\run.log"
    & dotnet run --project $web --launch-profile http --no-build 2>&1 | Tee-Object -FilePath (Join-Path $tools 'run.log')
}
