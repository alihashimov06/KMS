# Pilot serverinin yerləşdirmə təlimatı

Bu nümunə bir Linux x64 tətbiq serveri, systemd, Nginx və ayrıca SQL Server üçündür. Server administratoru DNS, sertifikat, xidmət hesabı və şəbəkə parametrlərini, DBA baza və ehtiyat nüsxəni, pilot koordinatoru isə rol hesablarını və qəbul nəticələrini idarə edir. Aşağıdakı nümunələrdə `kms-pilot.example.edu` və fayl yollarını mühitinizə uyğunlaşdırın.

## 1. Buraxılış paketini hazırlayın

Təmiz checkout-da Node.js 24, npm və .NET 10 SDK ilə əmrləri ardıcıl icra edin. Hər addım uğurla bitəndən sonra növbəti addıma keçin. Yığım nömrəsini və ya mənbə reviziyasını qeyd edin.

```powershell
cd frontend
npm ci
npm run build
cd ../backend
dotnet restore KMS.sln
dotnet tool restore
dotnet publish src/KMS.Api -c Release --no-restore -p:UseAppHost=false -o ../out/api
$env:ConnectionStrings__Kms = 'Server=localhost;Database=KmsScriptOnly;Integrated Security=true;Encrypt=true'
dotnet ef migrations script --idempotent --configuration Release --no-build --project src/KMS.Infrastructure --startup-project src/KMS.Api --output ../out/migrate.sql
Remove-Item Env:ConnectionStrings__Kms
```

EF dizayn fabriki skript yaratmaq üçün bağlantı sətri oxuyur. Yuxarıdakı əməliyyat SQL faylı yaradır. Bazaya tətbiq 3-cü addımdadır. Üç nəticəni eyni buraxılış qovluğuna köçürün. Nümunədə `/srv/kms/releases/<buraxılış>/web/` daxilində `frontend/dist/` məzmunu, `api/` daxilində bütün `out/api/` məzmunu, qovluğun kökündə isə `migrate.sql` yerləşir. API üçün yerli PDF kitabxanaları daxil olmaqla bütün publish qovluğunu saxlayın. [EF Core miqrasiya skriptləri](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying)

## 2. Serveri və konfiqurasiyanı hazırlayın

Serverdə ASP.NET Core 10 runtime, Nginx və etibarlı sistem CA-ları quraşdırın. `dotnet --list-runtimes` çıxışında `Microsoft.AspNetCore.App 10.x` görünməlidir. Pilot domenini serverə yönəldin. İstifadəçi cihazlarından HTTPS 443, tətbiq serverindən SQL Server və SMTP relay bağlantılarını yoxlayın. Kestrel yalnız loopback ünvanında dinləyir.

Ayrıca `kms` xidmət hesabı yaradın. Ona API fayllarını və daxili TLS sertifikatını oxumaq, yalnız öz davamlı vəziyyət qovluğuna yazmaq hüququ verin. Nginx istifadəçisi yalnız statik veb paketini və öz TLS materialını oxumalıdır. Xidmətin gizli parametrlərini mühitin sirr anbarından və ya yalnız administratorun oxuduğu `/etc/kms/pilot.env` faylından verin. systemd mühit faylında boşluqlu dəyərləri dırnaq içinə alın.

| Parametr | Pilot dəyəri və yoxlama |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT`, `AllowedHosts` | `Production` və faktiki pilot domeni. Lokal preview rejimi Development üçündür. |
| `ASPNETCORE_URLS` | `https://127.0.0.1:7243`. API sorğunun HTTPS olduğunu yoxlayır. |
| `Kestrel__Certificates__Default__Path`, `Kestrel__Certificates__Default__Password` | Daxili PFX yolu və parolu. Aşağıdakı nümunədə sertifikatın SAN adı `kms-api.internal` olmalıdır. |
| `ConnectionStrings__Kms` | Pilot SQL hostu, ayrıca `KmsPilot` bazası və tətbiq hesabı. `Encrypt=True;TrustServerCertificate=False` istifadə edin. SQL sertifikatının adı bağlantıda istifadə olunan hostla uyğun olmalıdır. |
| `Jwt__SigningKey` | Ən azı 32 təsadüfi baytın Base64 dəyəri. İlk yerləşdirmədə yaradın və buraxılışlar arasında saxlayın. Standart issuer `KMS`, audience `KMS.Api`-dir. |
| `Recovery__SmtpHost`, `Recovery__Port`, `Recovery__From` | STARTTLS dəstəkli relay, adətən port 587 və təsdiqlənmiş göndərici. Relay tələb edirsə `Recovery__User` və `Recovery__Password` verin. |
| `Sessions__EnableCleanup` | `true` olduqda API müddəti ən azı 30 gün əvvəl bitmiş sessiyaları və onların refresh token qeydlərini gündəlik təmizləyir. Standart dəyər `false`-dur. |
| `Documents__MaxFileBytes`, `Reports__QuestPdfLicense` | Standart PDF fayl həddi 5 MiB-dir. Hesabatlar üçün qurumun QuestPDF lisenziyasına uyğun rejimi seçin. |

Xidmətin ev qovluğunu davamlı saxlayın. Linux-da ASP.NET Core Data Protection açarlarının xidmət hesabının `$HOME/.aspnet/DataProtection-Keys` qovluğuna yazıldığını yoxlayın. Bu qovluğu xidmət hesabına məhdudlaşdırın və ehtiyat nüsxəni qoruyun. [Data Protection açarlarının saxlanması](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/default-settings?view=aspnetcore-10.0)

## 3. SQL bazasını hazırlayın və ilk administratoru yaradın

DBA SQL Server-də ayrıca pilot bazasını yaradır. Mövcud pilot yenilənirsə yazıları dayandırır, tam ehtiyat nüsxəni götürür və ayrıca bazaya bərpasını yoxlayır. DBA baxışdan keçirdiyi `migrate.sql` faylını məhz pilot bazasına miqrasiya səlahiyyətli hesabla tətbiq edir. Məsələn, uyğun inteqrasiya olunmuş SQL identifikasiyası qurulmuş operator terminalında:

```sh
sqlcmd -S sql-pilot.example.edu -d KmsPilot -E -I -b -i migrate.sql
sqlcmd -S sql-pilot.example.edu -d KmsPilot -E -b -Q "SELECT TOP (1) MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId DESC"
```

ODBC sqlcmd-də `-I` filtrli indekslərin yaradılması üçün lazım olan `QUOTED_IDENTIFIER` rejimini aktivləşdirir. Bu buraxılış üçün son sətir `20261124062258_ExternalResearchCoauthors` olmalıdır. Xidmət hesabına tətbiq cədvəllərində tələb olunan oxuma və yazma icazələri verin. Sxem dəyişmə icazəsini DBA hesabında saxlayın.

Yalnız ilk boş istifadəçi bazasında API paketinin qovluğunda, pilot bağlantısı, JWT açarı və Production parametrləri ilə `dotnet KMS.Api.dll --bootstrap-admin` işlədin. Bu birdəfəlik prosesə `KMS_BOOTSTRAP_EMAIL` və `KMS_BOOTSTRAP_PASSWORD` dəyərlərini qorunan kanal vasitəsilə verin və proses bitəndə silin. Mövcud pilotda administrator hesabını təkrar yaratmağa ehtiyac yoxdur. Pilot istifadəçilərini [ssenarilərin hazırlıq addımları](PILOT_ACCEPTANCE.md) ilə yaradın.

## 4. API xidmətini və HTTPS girişini aktivləşdirin

`/srv/kms/current` simvolik keçidini seçilmiş buraxılış qovluğuna yönəldin. `/etc/systemd/system/kms-pilot.service` nümunəsi:

```ini
[Unit]
Description=KMS pilot API
After=network-online.target
Wants=network-online.target

[Service]
User=kms
Group=kms
StateDirectory=kms
Environment=HOME=/var/lib/kms
EnvironmentFile=/etc/kms/pilot.env
WorkingDirectory=/srv/kms/current/api
ExecStart=/usr/bin/dotnet /srv/kms/current/api/KMS.Api.dll
Restart=on-failure
UMask=0077

[Install]
WantedBy=multi-user.target
```

Nginx-in aktiv sayt konfiqurasiyasında aşağıdakı server blokunu yerləşdirin. Brauzer React və API üçün eyni HTTPS domenindən istifadə edir. Nginx API-yə ikinci HTTPS bağlantısı qurur və daxili sertifikatı yoxlayır. Daxili CA-nın açıq sertifikat zəncirini göstərilən yola yerləşdirin. [Nginx HTTPS upstream parametrləri](https://nginx.org/en/docs/http/ngx_http_proxy_module.html)

```nginx
server {
    listen 443 ssl;
    server_name kms-pilot.example.edu;
    ssl_certificate     /etc/kms/tls/public-fullchain.pem;
    ssl_certificate_key /etc/kms/tls/public-key.pem;
    root /srv/kms/current/web;
    client_max_body_size 6m;

    location ~ ^/(api|health)(/|$) {
        proxy_pass https://127.0.0.1:7243;
        proxy_set_header Host $host;
        proxy_ssl_server_name on;
        proxy_ssl_name kms-api.internal;
        proxy_ssl_trusted_certificate /etc/kms/tls/internal-ca.pem;
        proxy_ssl_verify on;
        proxy_ssl_verify_depth 3;
    }

    location /assets/ { try_files $uri =404; }
    location / { try_files $uri $uri/ /index.html; }
}
```

Standart 5 MiB PDF üçün 6 MiB sorğu limiti multipart məlumatına yer verir. Tətbiqin fayl limiti dəyişərsə proxy limitini də uyğunlaşdırın. Cari API giriş sorğularını gördüyü müştəri IP-si üzrə məhdudlaşdırır. Tək proxy arxasında paralel istifadəçilər eyni limiti paylaşa bilər. Pilotda 429 sayını müşahidə edin.

```sh
sudo systemctl daemon-reload
sudo systemctl enable --now kms-pilot
sudo systemctl restart kms-pilot
sudo nginx -t && sudo systemctl reload nginx
```

## 5. Serverdə qəbul, geri dönüş və təhvil

1. Pilot şəbəkəsindən sertifikat yoxlaması aktiv halda `/health/live` və `/health/ready` üçün 200, girişsiz `/api/v1/auth/me` üçün 401 gözləyin. `/login` React formasını açmalıdır. Daxil olduqdan sonra `/meetings` səhifəsini yeniləyin və iclas siyahısını görün.
2. Real pilot poçt ünvanı ilə ilk parolu təyin edin. Səhifəni yenilədikdə sessiyanın bərpasını, çıxışdan sonra qorunan ünvanda giriş formasının açılmasını yoxlayın. Bir PDF sənədi və bir PDF/Excel hesabatı ilə serverdə fayl və hesabat kitabxanalarını da yoxlayın.
3. Xətada `journalctl -u kms-pilot`, Nginx error log və SQL bağlantısına baxın. 502 üçün xidmət və daxili TLS zəncirini, readiness 503 üçün SQL çıxışını, 413 üçün fayl ölçülərini, SMTP 202-dən sonra isə faktiki məktubun çatmasını yoxlayın. Parol, bərpa kodu, cookie və tokenləri qəbul qeydinə daxil etməyin.
4. Yeniləmə uğursuz olarsa yeni yazıları dayandırın. Sxem əvvəlki tətbiqlə uyğun olduqda `current` keçidini əvvəlki **API və web cütünə** yönəldib xidməti yenidən başladın. Sxem uyğun deyilsə DBA ehtiyat nüsxəni ayrıca bazaya bərpa etsin, aralıq dövrdəki yazıları hesablasın və məsul şəxsin razılığı ilə bağlantını bərpa edilmiş bazaya keçirsin. Health, giriş və saxlanmış sənədin endirilməsini yenidən sınayın.
5. Buraxılış ID-si, pilot URL-i, miqrasiya ID-si, ehtiyat nüsxə və bərpa yoxlamasının tarixi, operator və health nəticələrini [pilot qəbul qeydinə](PILOT_ACCEPTANCE.md) daxil edin. Xarici mühit üzrə nəticəni yalnız həmin serverdə sınaqdan sonra qeyd edin.
