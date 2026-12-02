# KMS — Kafedra Management System

Kafedra müdiri iş yükü modulunda dekanlığın Forma 2 sənədini idxal edə, Forma 6-nı hazırlaya, Excel-ə çıxara və yoxlanmış saatları müəllimlər arasında sınaq üçün bölüşdürə bilər. [İş yükü təlimatı və 82 saatlıq patok nümunəsi](docs/WORKLOAD.md)

KMS kafedranın akademik və inzibati işləri üçün hazırlanır. İlk işlək hissə SQL Server üzərində hesabın yaradılması, parolla giriş və şəxsi profilə icazəli baxışdır. Layihə meneceri Əli Həşimov, komanda üzvləri Əliyev Hikmət və Əhmədli Hüseyindir. İlkin müddət altı aydır.

Phase 6 üzrə müdir, katib və müəllim ekranlarının lokal frontend qəbulu yekunlaşıb. [Masaüstü və telefon sınaqları](docs/PROGRESS.md#phase-6-yekun-qəbul)

Phase 5 tamamlanıb. Sənəd bildirişləri, dashboard göstəriciləri, PDF və Excel hesabatları və ixrac edilmiş PDF-in sənəd kimi təsdiqlənib arxivləşdirilməsi birlikdə yoxlanılıb. [Test nəticələri](docs/PROGRESS.md) · [Phase 6-nın ilk frontend iş paketi](docs/PHASE_6_FIRST_PACKAGE.md)

Pilot üçün [serverə yerləşdirmə təlimatı](docs/PILOT_DEPLOYMENT.md) və [üç rol üzrə sınaqlar və qəbul protokolu](docs/PILOT_ACCEPTANCE.md) hazırdır.

## React tətbiqini işə salmaq

Təkrar istifadə olunan React komponentləri `frontend/src/components/ui` qovluğunda saxlanılır. Bu qovluğa yönələn `@/components/ui` yolu həm TypeScript, həm də Vite-də işləyir və shadcn CLI üçün `frontend/components.json` faylında göstərilib. Ortaq görünüş üslubları `frontend/src/style.css` faylındadır. Yan menyunu masaüstündə ox düyməsi ilə daraltmaq, telefonda menyu düyməsi ilə açmaq olar.

**Kafedra iclasları.** Müdir və katib **Kafedra iclasları → Yeni iclas** bölməsində iclasın adını və yerli başlama vaxtını daxil edir. İclasın səhifəsində gündəliyin hər mövzusunu ayrıca sətirdə yazın, iştirakçıların qarşısında dəvət və ya iştirak vəziyyətini seçin, protokolu və qərarları saxlayın. Qərarı sonradan dəyişmək olar. Eyni iclas paralel redaktə ediləndə köhnə versiya ilə saxlama cəhdi xəbərdarlıq göstərir. **Cari versiyanı aç** son saxlanmış məlumatları yükləyir. Müəllim iştirakçı siyahısına daxil edildiyi iclasları oxuya bilir.

**Fərdi iş planları.** Müəllim **Fərdi iş planları** bölməsində açıq tədris ilini seçib qaralama yaradır. **Fəaliyyət əlavə et** düyməsi ilə kateqoriyanı, təsviri və planlaşdırılan nəticəni doldurur. Dəyişiklikləri saxladıqdan sonra **Müdirə göndər** düyməsini seçir. Müdir təqdim edilmiş planı açıb təsdiqləyir və ya səbəb yazıb düzəlişə qaytarır. Müəllim səbəbi planın tarixçəsində görür, düzəlişləri saxlayıb planı yenidən göndərir. Müdir də kafedrasından müəllim seçib plan yarada bilər. Açıq ildə hər iki rol qaralama və düzəlişə qaytarılmış planı dəyişə və təsdiq sorğusundan sonra silə bilir. Göndərilmiş və ya təsdiqlənmiş planı dəyişmək üçün əvvəl “Qaralamaya qaytar” seçilir. Bağlanmış il oxumaq üçün qalır.

**İş paneli.** Müdir öz kafedrasının əməkdaş sayını, elmi işlərini, cari tədris ilinin fərdi iş planlarını və təsdiq gözləyən sənədlərini görür. Halqavari qrafik elmi işləri kateqoriya üzrə, sütun qrafiki planları status üzrə göstərir. Sənədin adına basanda təqdim edilmiş versiyanın səhifəsi açılır. Müəllim şəxsi elmi fəaliyyətlərini, planlarını və iştirak etdiyi iclasları görür. Katib öz kafedrasının aktiv və arxiv sənədlərinə, iclaslarına buradan keçə bilir. Üst zolaqdakı axtarış istifadəçinin roluna açıq bölmələri tapır, zəng isə bildiriş qutusunu açır. Görünüş parametrlərində yığcam düzülüş seçilə bilər.

**Müəllimin elmi iş faylları.** Müəllim Sənədlər bölməsində şəxsi siyahısını PDF və Excel kimi endirir. Elmi fəaliyyət → Fayldan idxal et bölməsində XLSX, DOCX və mətnli PDF-dən oxunan işləri seçib saxlayır.

**Elmi fəaliyyət.** Müəllim öz qeydlərində kateqoriya, müəllif, həmmüəllif, çıxış tarixi və tarix aralığını birlikdə seçə bilir. Müəllim çıxış tarixi, nəşriyyat və həmmüəlliflərlə qeyd yaradır. Kafedra müdiri kateqoriya, müəllif, həmmüəllif, tarix və tarix aralığını eyni vaxtda seçə bilir. Kafedranın siyahısında, panelində və hesabatında eyni nəşr bir dəfə sayılır.

**Əməkdaşlar.** Müdir “Əlavə et” düyməsi ilə öz kafedrasına müəllim və katib əlavə edir. Əməkdaş giriş ekranındakı “İlk giriş və ya şifrə bərpası” keçidindən e-poçt kodu istəyə bilər. Müdir öz kafedrasının əməkdaşlarını ada, rola, yaşa və iş stajına görə süzür. Doğum və işə başlama tarixi həmin bölmədə daxil edilə bilər.

**Hesabatlar.** Kafedra müdiri əsas menyudan **Hesabatlar** bölməsini açır. Ekranın başlığında hesabına bağlı kafedranın adı görünür. **Elmi fəaliyyət** kartında **PDF endir** və ya **Excel endir** düyməsi seçilən hesabatı fayl kimi endirir. [Hesabat sütunları və giriş qaydaları](docs/API_CONTRACTS.md#kafedra-hesabatları)

**Sənəd dövriyyəsi.** Katib menyuda **Sənədlər → Yeni sənəd** seçir, başlığı və kateqoriyanı yazır, PDF-i qaralama kimi yükləyir və **Yoxlamaya göndər** düyməsini basır. Müdir sənədi reyestrdən və ya iş panelindəki gözləmə siyahısından açır. O, təqdim edilmiş versiyanı endirə, təsdiqləyə və ya səbəb göstərərək düzəlişə qaytara bilər. Katib qaytarılan sənədə yeni PDF versiyası yükləyib onu yenidən təqdim edir. Müdir təsdiqlənmiş sənədi arxivləşdirir. **Sənədlər → Arxiv** bölməsində əvvəlki versiyalar və qərar tarixçəsi oxuna bilir.

Backend-i aşağıdakı lokal quraşdırma addımları ilə `https://localhost:7243` ünvanında başladın. İkinci terminalda layihənin kökündən aşağıdakı əmrləri icra edin. Paket Node.js 24 və npm ilə yoxlanılıb.

```powershell
cd frontend
npm ci
npm run dev
```

Brauzerdə `https://localhost:5173` ünvanını açın. Vite ayrıca sınaq sertifikatı yaradır. Windows-da brauzerin etibar etdiyi localhost sertifikatı ilə baxış üçün `dotnet dev-certs https --trust` və `frontend` qovluğunda `npm run build` işlədin. Backend üçün adi lokal baza və JWT parametrlərini saxlayaraq `ASPNETCORE_ENVIRONMENT=Development` və `LocalPreview=true` təyin edin. Vite bağlı ikən API-ni `--no-launch-profile --urls https://localhost:5173` ilə başladın. Bu rejim React yığımını və API-ni eyni HTTPS ünvanından təqdim edir. Backend başqa lokal portda işləyirsə, Vite başlamazdan əvvəl məsələn `$env:KMS_API_ORIGIN = 'https://localhost:7245'` təyin edin. Giriş səhifəsində mövcud KMS hesabından istifadə edin. Müdirin paneli üçün hesab öz kafedrasına bağlı olmalıdır.

İstehsal yığımı üçün `frontend` qovluğunda `npm run build` işlədin. Nəticə `dist/` qovluğuna yazılır. Yerləşdirmədə veb-server `/api` sorğularını KMS backend-ə yönəltməli, tətbiq marşrutlarına `index.html` qaytarmalı və etibarlı HTTPS sertifikatından istifadə etməlidir.

Brauzer sınaqlarını `frontend` qovluğunda hər iki ölçü üçün ardıcıl başladın. Masaüstü rejimi 1360 × 920, telefon rejimi 390 × 844 ölçüsündə işləyir. Telefon rejimi toxunma girişini də emulyasiya edir.

```powershell
$env:KMS_BROWSER_LAYOUT = 'desktop'
npm test
$env:KMS_BROWSER_LAYOUT = 'phone'
npm test
Remove-Item Env:KMS_BROWSER_LAYOUT
```

Windows-da Microsoft Edge, PowerShell 7, SQL Server LocalDB, .NET 10 SDK və ASP.NET Core development sertifikatı tələb olunur. Playwright 5179 və 7259 portlarında frontend və API-ni başladır. Hər sınaq icrası ayrıca bazada müvəqqəti hesablar yaradır və iş bitəndə sınaq bazasını silir.

## Lokal işə salma

Tətbiqdaxili bildirişləri aktivləşdirmək üçün bazanı aşağıdakı database update əmri ilə `InAppNotifications` miqrasiyasına qədər yeniləyin. İstifadəçi `GET /api/v1/notifications?unreadOnly=true` ilə oxunmamış bildirişlərini görə bilər. [Şəxsi bildiriş API-ləri](docs/API_CONTRACTS.md#şəxsi-bildirişlər)

Kafedra müdiri `GET /api/v1/departments/{departmentId}/dashboard` ilə təsdiq gözləyən sənədləri və elmi fəaliyyət göstəricilərini oxuya bilər. [Dashboard cavabı və hesablama qaydaları](docs/API_CONTRACTS.md#kafedra-dashboardu)

Kafedra müdiri elmi fəaliyyət hesabatını PDF və Excel formatında endirə bilər. Excel üçün ClosedXML, PDF üçün QuestPDF istifadə edilir. QuestPDF rejiminin standart dəyəri `Community`-dir. Quraşdırmanın lisenziya rejimi `Reports__QuestPdfLicense` ilə təyin edilir. [Hesabat API-ləri](docs/API_CONTRACTS.md#kafedra-hesabatları)

Kafedra müdiri təsdiqlənmiş sənədi arxivləşdirə bilər. Katib və müdir `GET /api/v1/documents/archive` vasitəsilə öz kafedrasının arxivini açır və versiyaları əvvəlki ünvanlarından endirirlər. [Arxiv API-ləri](docs/API_CONTRACTS.md#sənəd-arxivi)

Sənədlərin təsdiq axınını aktivləşdirmək üçün bazanı aşağıdakı database update əmri ilə `DocumentApprovalWorkflow` miqrasiyasına qədər yeniləyin. [Təqdimat, qaytarma və təsdiq API-ləri](docs/API_CONTRACTS.md#sənədin-yoxlanması-və-təsdiqi)

Phase 5 sənəd reyestri üçün aşağıdakı database update əmri ilə `DocumentRegistry` miqrasiyasını tətbiq edin. PDF-lər SQL Server bazasında saxlanılır. `Documents__MaxFileBytes` ilə fayl həddini baytla təyin etmək olar (standart 5 MiB, maksimum 16 MiB). [Sənəd API-ləri və yükləmə nümunəsi](docs/API_CONTRACTS.md#kafedra-sənədləri)

Elmi fəaliyyət paketi üçün mövcud quraşdırmada aşağıdakı database update əmri ilə `ScientificActivities` miqrasiyasını tətbiq edin. Profilinə bağlı Teacher hesabı `POST /api/v1/scientific-activities` ilə qeyd yarada bilər. [Elmi fəaliyyət üzrə API müqaviləsi](docs/API_CONTRACTS.md)

Kafedra iclaslarını aktivləşdirmək üçün mövcud quraşdırmada aşağıdakı database update əmri ilə `DepartmentMeetings` miqrasiyasını tətbiq edin. Müdir və ya katib `POST /api/v1/meetings` vasitəsilə iclas yarada bilər. [Gündəlik, iştirakçılar, protokol və qərarların API müqavilələri](docs/API_CONTRACTS.md)

Phase 4 üzrə fərdi iş planlarını işə salmaq üçün aşağıdakı database update əmri ilə `IndividualWorkPlans` miqrasiyasını tətbiq edin. Müəllim profilini hesabla əlaqələndirdikdən sonra müəllim `POST /api/v1/work-plans` ilə tədris ili üçün qaralama yarada bilər. [Fərdi iş planlarının API müqaviləsi](docs/API_CONTRACTS.md)

Phase 2 tamamlanıb. Təşkilati struktur, müəllim profilləri, tədris təqvimi, fənn kataloqu və semestr təyinatları bir API ssenarisində yoxlanılıb. [Phase 2 test nəticələri](docs/PROGRESS.md) və [Phase 3 üçün tələb olunan sənədlər](docs/PHASE_3_INPUTS.md).

Semestr təyinatları üçün aşağıdakı database update əmri ilə `SemesterTeachingAssignments` miqrasiyasını tətbiq edin. Əvvəlcə student-groups kolleksiyasında kafedranın qrupunu yaradın. Sonra açıq semestrin teaching-assignments kolleksiyasına fənn, müəllim profili və qrup ID-lərini göndərin. [API müqavilələri](docs/API_CONTRACTS.md)

Fənn kataloqu üçün mövcud quraşdırmada aşağıdakı database update əmri ilə `SubjectCatalog` miqrasiyasını tətbiq edin. Kafedra yaradıldıqdan sonra `POST /api/v1/subjects` ilə ona fənn əlavə etmək olar. Axtarış nümunəsi və redaktə qaydaları [API müqavilələrində](docs/API_CONTRACTS.md) verilib.

.NET 10 SDK, HTTPS development sertifikatı və SQL Server tələb olunur. Aşağıdakı PowerShell əmrlərini layihənin kökündən başladın. Windows üçün LocalDB nümunəsi verilib.

```powershell
cd backend
dotnet restore KMS.sln
dotnet tool restore
dotnet dev-certs https --trust
$env:ConnectionStrings__Kms = 'Server=(localdb)\MSSQLLocalDB;Database=KmsDevelopment;Integrated Security=true;Encrypt=true;TrustServerCertificate=true'
$keyBytes = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($keyBytes)
dotnet user-secrets set Jwt:SigningKey ([Convert]::ToBase64String($keyBytes)) --project src/KMS.Api
dotnet ef database update --project src/KMS.Infrastructure --startup-project src/KMS.Api
```

Açarı ilk quraşdırmada yaradın. Dəyişdirilməsi cari tokenləri etibarsız edir. Production üçün bağlantını və açarı secret store vasitəsilə verin, etibarlı SQL TLS sertifikatı, HTTPS endpoint və uyğun AllowedHosts təyin edin.

**Docker ilə SQL Server.** Kök qovluqda `KMS_SQL_PASSWORD` mühit dəyişənini təyin edib `docker compose up -d` işlədin. API hostda işləyir. Development bağlantısı üçün server `localhost,14333`, baza `KmsDevelopment`, istifadəçi `sa` və seçdiyiniz paroldur. Connection string-i `ConnectionStrings__Kms` vasitəsilə verin. SQL konteyneri hazır olduqdan sonra yuxarıdakı migration əmrini işlədin.

## Sessiya idarəetməsi

Lokal demoda real bərpa məktubu üçün layihənin kökündə PowerShell vasitəsilə `./scripts/Set-LocalRecoveryMail.ps1 -SmtpHost smtp.example.edu -From kms@example.edu -UserName kms@example.edu` işlədin. Nümunə dəyərlərini STARTTLS xidmətinizin ünvanı, təsdiqlənmiş göndəricisi və istifadəçi adı ilə əvəz edin. Skript parolu ayrıca soruşur və parametrləri Development üçün .NET User Secrets-də saxlayır. IP ilə icazə verilən relay üçün `-UserName` parametrini buraxın. Standart port 587-dir. API yenidən başladıqdan sonra müdirin yaratdığı əməkdaş öz ünvanı ilə «Kod istə» düyməsini seçə bilər. Kodu həmin əməkdaşın poçtunda yoxlayın.

Sessiyanın müddəti bitəndən sonra onun texniki qeydlərini daha 30 gün saxlamaq üçün API mühitində `Sessions__EnableCleanup=true` təyin edin. Aktivləşəndə xidmət başlanğıcda və sonra gündə bir dəfə vaxtı çatmış sessiyaları və onlara bağlı refresh token qeydlərini silir. Hesab auditi ayrıca saxlanılır.

Mövcud quraşdırmada API-ni yeniləməzdən əvvəl yuxarıdakı `dotnet ef database update` əmrini işlədin. Əvvəlki versiyada verilmiş access token sahibləri yenidən daxil olmalıdır. Yeni login qısamüddətli access token və yeddi günlük HTTPS-only HttpOnly cookie yaradır. Eyni origin-də frontend refresh və logout sorğularına `X-KMS-CSRF: 1` əlavə edir. Rotation və xəta cavabları [API müqaviləsində](docs/API_CONTRACTS.md) təsvir olunub.

## İlk administrator

Tədris təqvimini aktivləşdirmək üçün mövcud quraşdırmada `AcademicCalendar` miqrasiyasını yuxarıdakı database update əmri ilə tətbiq edin. SuperAdmin universitet üçün ili `POST /api/v1/academic-years` ilə yaradır və alınmış ID ilə `POST /api/v1/academic-years/{yearId}/semesters` yoluna semestr əlavə edir. Semestrləri daxil etdikdən sonra il bağlana bilər. Son tarixi artıq keçmiş il yaradıldığı andan yalnız oxunur.

Müəllim profilləri üçün mövcud bazaya yuxarıdakı database update əmri ilə TeacherProfiles miqrasiyasını tətbiq edin. Profil yaratdıqdan sonra müəllimin öz məlumatlarına baxması üçün SuperAdmin mövcud hesabı `PUT /api/v1/teachers/{id}/account` ilə bağlaya bilər. Profilin tam müqaviləsi və siyahı sorğusu nümunəsi [API sənədində](docs/API_CONTRACTS.md) verilib.

Parol bərpası üçün TLS (STARTTLS) dəstəkləyən SMTP relay təyin edin. `Recovery__SmtpHost` və `Recovery__From` tələb olunur. `Recovery__Port` standart olaraq 587-dir. Autentifikasiya tələb olunursa `Recovery__User` və `Recovery__Password` dəyərlərini secret store vasitəsilə verin. Mövcud quraşdırmada əvvəlcə yuxarıdakı migration əmri ilə AccountAudit cədvəlini yaradın. Production-da ASP.NET Core Data Protection açarlarını qorunan, davamlı yerdə saxlayın və eyni tətbiqin instansiyaları arasında paylaşın.

SuperAdmin əvvəl universiteti, onun ID-si ilə fakültəni, sonra fakültənin ID-si ilə kafedranı yaradır. Hər uğurlu POST cavabında yeni ID və Location başlığı gəlir. Bundan sonra əməkdaş hesabı həmin kafedraya bağlana bilər. Əməkdaş ilk parolunu qeydiyyata alınmış ünvanına göndərilən bərpa kodu ilə təyin edir. Mövcud quraşdırmanı yeniləyərkən yuxarıdakı database update əmri ilə OrganizationAudit miqrasiyasını tətbiq edin.

Miqrasiyadan sonra `backend` qovluğunda eyni PowerShell sessiyasında aşağıdakı əmrləri işlədin. Bootstrap verilənlər bazasında istifadəçi mövcud olduqda dayanır.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:KMS_BOOTSTRAP_EMAIL = Read-Host 'Administrator email'
$credential = Get-Credential -UserName $env:KMS_BOOTSTRAP_EMAIL -Message 'İlk administrator üçün parol seçin'
$env:KMS_BOOTSTRAP_PASSWORD = $credential.GetNetworkCredential().Password
try {
    dotnet run --project src/KMS.Api --no-launch-profile -- --bootstrap-admin
} finally {
    Remove-Item Env:KMS_BOOTSTRAP_PASSWORD,Env:KMS_BOOTSTRAP_EMAIL
    Remove-Variable credential
}
dotnet run --project src/KMS.Api --launch-profile https
```

Swagger UI `https://localhost:7243/swagger` ünvanındadır. Giriş və profil müqavilələri [API sənədində](docs/API_CONTRACTS.md) verilib.

## Yoxlama

```powershell
dotnet build KMS.sln
$env:KMS_TEST_SQL = 'Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true'
dotnet test KMS.sln
```

SQL testi hər icrada ayrıca `KmsTest_<guid>` bazası yaradır və onu saxlayır. Bunun üçün test serverində baza yaratma hüququ lazımdır. `KMS_TEST_SQL` verilmədikdə həmin test skipped göstərilir. Layihənin vəziyyəti və növbəti addımlar [təhvil sənədində](docs/PROJECT_HANDOFF.md) qeyd olunub.








