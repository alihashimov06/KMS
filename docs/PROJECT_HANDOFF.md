# KMS təhvil qeydi

**30 noyabr 2026.** Forma 2 və Forma 6 nümunələri təqdim edilib. Müdirin iş yükü modulu, SQL miqrasiyası və sınaq bölgüsü layihədədir. Növbəti rəsmi keçid üçün istifadəçidən aktual Forma 3 şablonu və bölgünün təsdiq qaydaları gözlənilir. [İstifadə, mənbə uyğunluğu və yerləşdirmə](WORKLOAD.md)

**28 noyabr 2026.** Təsdiqlənmiş bənövşəyi panel dizaynı işlək tətbiqə köçürüldü. Yeni pilot paketi `.artifacts/kms-pilot-20261128.tar.gz`, React yığımı `frontend/dist` qovluğundadır. Buraxılış mövcud API-lərdən istifadə edir. [İnterfeys və sınaq qeydləri](PROGRESS.md)

**27 noyabr 2026.** Pilot buraxılışı `.artifacts/kms-pilot-20261127.tar.gz` faylındadır. Yerləşdirmə üçün serverin ayrılması və poçt xidməti parametrlərinin təyin edilməsi gözlənilir. Növbəti qəbulda əməkdaşın real poçtuna bərpa kodunun çatması və müdir, katib, müəllim ssenariləri yoxlanacaq. [Lokal buraxılışın sınaq nəticələri](PROGRESS.md)

**Qaldığımız yer.** Müdirin bildiriş alıcısı üçün adın başlanğıcı üzrə axtarış və hər iki rol üçün fərdi planın yaradılması, redaktəsi və silinməsi əlavə edildi. [Cari davranış](PROGRESS.md#bildiriş-alıcısının-axtarışı-və-fərdi-iş-planının-idarə-edilməsi). Müdirin fərdi və ümumi bildirişləri, daxili və kənar həmmüəllif seçimi əlavə olundu. Müəllimin şəxsi elmi işlərinin ixracı və fayldan idxalı əlavə edildi. [Fayl formatları və idxal qaydaları](PROGRESS.md#müəllimin-şəxsi-elmi-işlərinin-ixracı-və-idxalı). Müəllim və katib üçün rol üzrə iş panelləri, müəllim üçün birgə elmi fəaliyyət filtrləri hazırdır. [Panellərin məlumat mənbələri və yoxlamalar](PROGRESS.md#müəllim-və-katibin-iş-panelləri). Kafedra müdiri Əməkdaşlar bölməsindən müəllim və katib yaradır. Yeni əməkdaş ilk şifrəsini giriş ekranından e-poçt kodu ilə təyin edir. Pilot mühitində SMTP çatdırılması real poçt ünvanı ilə təsdiqlənməlidir. Dekanlıq tapşırığı, Forma 6 və Forma 3 ən sona saxlanılır. Nümunələr təqdim edilib istifadəçi davam etməyi bildirdikdən sonra həmin işə başlanacaq.

**24 noyabr yeniləməsi.** Müdirin əməkdaş kataloqu və ortaq müəllifli nəşrlərin birləşdirilmiş siyahısı istifadəyə verilib. Tapşırıqların ekranları, API-si və hesabatı çıxarılıb. Cari davranış və filtrlər [API müqavilələrində](API_CONTRACTS.md) göstərilib. Aşağıdakı mərhələ qeydləri əvvəlki buraxılışları təsvir edir.

**Pilot hazırlığı.** [Server təlimatı](PILOT_DEPLOYMENT.md) buraxılış, SQL miqrasiyası, TLS, ilkin hesablar, yoxlama və geri dönüşü əhatə edir. [Qəbul protokolu](PILOT_ACCEPTANCE.md) real iştirakçılar tərəfindən pilot serverində doldurulur.

**Phase 6 təhvili.** Masaüstü və telefon rejimləri eyni iş axınlarını ayrı test bazalarında icra edir. Rejim `KMS_BROWSER_LAYOUT` ilə seçilir. İstehsal yığımı lokal HTTPS ünvanında açılır. İlkin yol xəritəsindəki xarici mühitə yerləşdirmə və real istifadəçilərlə pilot ayrıca qəbul gözləyir. [Qəbul nəticələri](PROGRESS.md#phase-6-yekun-qəbul) · [Sınaqların icrası](../README.md#react-tətbiqini-işə-salmaq)

**Phase 6 kafedra iclasları.** React tətbiqinin [iclas ekranları](../frontend/src/Meetings.tsx) siyahı, yaratma və iclasın detalları üçün `/meetings` marşrutundan istifadə edir. İştirakçı seçimi kafedranın aktiv hesablarını `meetings/eligible-participants` sorğusundan oxuyur. Gündəlik və iştirakçılar siyahı olaraq, protokol və hər qərar ayrıca saxlanılır. Hər yazı sorğusu redaktə açılarkən oxunan iclas versiyasını göndərir. [Brauzer ssenarisi](../frontend/tests/meeting-workflow.ts)

**Phase 6 fərdi iş planları.** React tətbiqindəki [ekranlar](../frontend/src/WorkPlans.tsx) qorunan `/work-plans` marşrutunda açılır. Tədris ilinin adı və redaktə icazəsi təqvim API-sindən oxunur. Hər dəyişiklik planın göstərilən versiyası ilə göndərilir. Müdirin nəzərdən keçirə biləcəyi planları backend onun kafedrasına görə seçir. [Brauzer sınağı](../frontend/tests/work-plan-workflow.ts)

**Phase 6 elmi fəaliyyət ekranları.** `/scientific-activities` marşrutunda müəllimin şəxsi siyahısı və müdirin kafedra siyahısı mövcud API-dən yüklənir. `frontend/src/Research.tsx` siyahı, detal, yaratma və düzəliş formalarını idarə edir. Yaratma zamanı API müəllifi giriş hesabından müəyyənləşdirir. Yeniləmə formanın açıldığı versiya ilə göndərilir. 409 zamanı yazılan mətn ekranda qalır və istifadəçi son saxlanmış versiyanı aça bilər. [İstifadə qaydası](../README.md#react-tətbiqini-işə-salmaq)

**Cari vəziyyət.** Phase 1, Phase 2, Phase 4 və Phase 5 tamamlanıb. Phase 6 üzrə üç rolun frontend və API inteqrasiyasının lokal qəbulu yekunlaşıb. Son miqrasiya `InAppNotifications`-dır. `SqlReportTests` iki kafedralı API ssenarisində hesabatı ixrac edir, həmin PDF-i sənəd kimi arxivə qədər izləyir, dashboard və şəxsi bildirişləri yoxlayır. [Yoxlama nəticələri](PROGRESS.md)

**Phase 6 frontend.** İlk React tətbiqi `frontend/` qovluğundadır. `src/session.ts` giriş, token rotasiyası və çıxışı idarə edir. `Inbox` şəxsi bildirişləri, `Dashboard` müdirin kafedrasının API göstəricilərini göstərir. Brauzer sınaqları `frontend/tests/` qovluğundadır. [Paket və qəbul sınaqları](PHASE_6_FIRST_PACKAGE.md) · [İşə salma](../README.md#react-tətbiqini-işə-salmaq)

**Bildirişlər.** `DepartmentTasks` və `DocumentRegistry` hadisənin alıcılarını müəyyən edir. `NotificationInbox` bildirişləri şəxsi qutudan oxuyur və ilk oxunma vaxtını saxlayır. [API müqaviləsi](API_CONTRACTS.md#şəxsi-bildirişlər)

**Phase 6 sənəd ekranları.** `frontend/src/Documents.tsx` aktiv reyestri, arxivi, PDF yükləmə formasını və sənədin versiyalarla birlikdə detalını göstərir. `/documents/:id` həm reyestrdən, həm müdirin dashboardundan açılır. Qərar sorğusuna ekrandakı versiya nömrəsi əlavə edilir. 409 alındıqda ekran aktual status və versiyanı yenidən oxuyur. `frontend/tests/documents.spec.ts` katib və müdirin canlı API ilə ortaq ssenarisini icra edir. [İstifadə qaydası](../README.md#react-tətbiqini-işə-salmaq)

**Dashboard.** `DashboardController` müdir rolunu, `DepartmentDashboard` hesabın kafedrasını yoxlayır. Statistikalar və gözləyən sənədlər mövcud cədvəllərdən bir oxuma tranzaksiyasında alınır. [Dashboard müqaviləsi](API_CONTRACTS.md#kafedra-dashboardu)

**Phase 6 tapşırıq ekranları.** `frontend/src/Tasks.tsx` siyahı, yaratma forması və tarixçəli detal ekranını təqdim edir. Müdir üçün icraçı seçimi `tasks/assignees` sorğusuna bağlıdır. Müəllimin status sorğusu tapşırığın cari versiyasını göndərir. Köhnəlmiş versiya ilə 409 alındıqda ekran məlumatları yenidən oxuyur. [İstifadə qaydası](../README.md#react-tətbiqini-işə-salmaq)

**Hesabatlar.** `ReportsController` rol icazəsini yoxlayır. `DepartmentReports` sorğuları cari hesabın kafedrası ilə məhdudlaşdırır, `ReportExport` nəticəni PDF və XLSX kimi yazır. [API müqaviləsi](API_CONTRACTS.md#kafedra-hesabatları)

**Phase 6 hesabat ekranı.** Qorunan `/reports` marşrutu müdir üçün `frontend/src/Reports.tsx` komponentini açır. Dashboard və hesabat ekranı hesabın kafedrasını eyni sorğudan alır. Hesabat və sənəd endirmələri sessiyanı bərpa edən ortaq API müştərisindən istifadə edir. [Brauzer sınağı](../frontend/tests/reports.spec.ts)

**Sənəd axını.** `DocumentsController` rol icazələrini, `DocumentRegistry` kafedra, versiya və status şərtlərini tətbiq edir. `SqlDocumentTests` iki kafedra ilə düzəliş və təkrar təqdimatdan təsdiqədək prosesi yoxlayır. [API müqaviləsi](API_CONTRACTS.md#sənədin-yoxlanması-və-təsdiqi)

**Elmi fəaliyyət.** ScientificActivitiesController və ScientificActivities müəllim profilinin mövcud görünmə qaydasını tətbiq edir. Yaratma və yeniləmə audit yazısı ilə birlikdə saxlanılır. Giriş ssenariləri SqlResearchTests daxilindədir. Dərs yükü bölgüsü layihənin sonuna saxlanılıb.

**Tapşırıqlar.** TasksController və DepartmentTasks icraçını, kafedranı və mənbə qərarı yoxlayır. TaskItem icazəli status keçidlərini müəyyən edir. Hər yazı tapşırığın versiyası və tarixçəsi ilə eyni tranzaksiyada saxlanır. SqlTaskTests qərardan yaradılma, ayrıca tapşırıq, təkrar təyinat və tamamlanma ssenarilərini yoxlayır.

**İclaslar.** MeetingsController və MeetingService iclası, gündəliyi, hesablar üzrə iştirakı, protokol mətnini və qərarları idarə edir. İclas və audit eyni SaveChangesAsync əməliyyatında saxlanılır. SqlMeetingTests bir fakültədə iki kafedranın və dəvət olunmuş müəllimin hüquqlarını yoxlayır.

**Fərdi iş planları.** WorkPlansController istifadəçi rolunu yoxlayır, WorkPlanService müəllim və kafedra sərhədini SQL sorğusuna tətbiq edir. IndividualWorkPlan icazəli status keçidlərini müəyyən edir. Submit, return və approve əməliyyatları versiya və tədris ilinin kilidi ilə qorunur. SqlWorkPlanTests rol, tarixçə, yenidən təqdimat və paralel təsdiq ssenarilərini əhatə edir.

**Başlanğıc nöqtəsi.** backend/KMS.sln altı .NET 10 layihəsini birləşdirir. src altında Api, Application, Domain və Infrastructure, tests altında UnitTests və IntegrationTests yerləşir. DI və middleware ardıcıllığı KMS.Api/Program.cs-də, Identity konfiqurasiyası və təşkilati mapping-lər KmsDbContext-dədir. Texnologiyalar ASP.NET Core, Identity, EF Core, SQL Server, JWT, Serilog, Swashbuckle və xUnit-dir.

**Hazır imkanlar.** Serializasiya olunan tranzaksiyada ilk admin yaradılır. POST /api/v1/auth/login token verir. GET /api/v1/auth/me cari hesabı göstərir və profile.read hüququnu yoxlayır. Qorunan sorğu hesabın DB-dəki son vəziyyətini oxuyur. Təşkilati sxem University → Faculty → Department və optional istifadəçi-kafedra əlaqəsindən ibarətdir.

**İşə salma.** README-dəki ardıcıllıqla secret təyin edin, tool restore və database update işlədin, ilk admini bootstrap edin, HTTPS profilini başladın. Smoke testdən sonra yoxlama API prosesi dayandırılıb. SQL testləri ayrıca bazalarda işləyib. Nəticələr PROGRESS.md-dədir.

**Sessiyalar.** RefreshSessions miqrasiyasını API yeniləməsindən əvvəl tətbiq edin. Əvvəl verilmiş sid-siz JWT ilə istifadəçi yenidən daxil olur. Login refresh cookie yaradır. POST /api/v1/auth/refresh və POST /api/v1/auth/logout xüsusi CSRF başlığını yoxlayır. Paralel rotation və replay üçün SQL inteqrasiya testi var.

**Phase 1 yekunu.** change-password, forgot-password və reset-password istifadəyə hazırdır. AccountAudit miqrasiyası uğurlu hesab və parol dəyişikliklərini tarixçədə saxlayır. SuperAdmin əməkdaş hesabı yarada, kafedra və rol təyin edə, hesabın aktivliyini dəyişə bilir. API müqavilələri və README quraşdırma parametrlərini göstərir.

**Pilot hazırlığı.** Pilot serveri hələ ayrılmayıb. Qurumun SMTP xidməti ilə əməkdaşın poçtuna çatdırılma və real istifadəçi qəbulu gözlənilir. Lokal SMTP konfiqurasiya skripti və vaxtı bitmiş sessiyaların avtomatik təmizlənməsi README-də təsvir edilib. SQL sınaqları LocalDB ilə aparılır. Alternativ Docker Compose mühitinin icrası Docker CLI tələb edir.

## Phase 2 üçün ilk iş paketi

UniversitiesController, FacultiesController və DepartmentsController siyahı, ID üzrə baxış, yaratma, ad dəyişdirmə və silmə əməliyyatlarını təqdim edir. OrganizationAudit miqrasiyasını mövcud bazaya tətbiq edin. Struktur və audit qeydi atomik yazılır. SqlOrganizationTests iki universitet və üç kafedra üzərində görünmə sərhədlərini və verilənlər bazası məhdudiyyətlərini yoxlayır.

## Phase 2 — müəllim profilləri

TeacherProfiles miqrasiyası, TeachersController və SqlTeacherTests əlavə olunub. Profilin yaradılması, inzibati yeniləmə, hesaba bağlama, şəxsi telefonun yenilənməsi və görünmə sərhədində axtarış/səhifələmə işləyir. Mövcud hesablar üçün profil yaratmaq və sahiblik əlaqəsini təyin etmək ayrıca inzibati əməliyyatdır.

## Phase 2 — tədris təqvimi

AcademicCalendar miqrasiyası AcademicYears və Semesters cədvəllərini yaradır. Audit üçün mövcud OrganizationAudit istifadə olunur. Oxuma səlahiyyəti universitetə görə yoxlanır. Yazma hüququ SuperAdmin rolundadır. Keçmiş və bağlanmış illərdə təqvim dəyişiklikləri bloklanır.

## Phase 2 — fənn kataloqu

SubjectCatalog miqrasiyası, SubjectsController və SqlSubjectTests əlavə edildi. Kod kafedra daxilində unikaldır. Passivləşdirmədən sonra ID ilə oxuma mümkündür. Kafedra sərhədi siyahı, say, filtr və dəyişikliklərdə tətbiq olunur.

## Phase 2 — semestr təyinatları

SemesterTeachingAssignments miqrasiyası qrupları və fənn–müəllim–qrup təyinatlarını əlavə edir. TeachingAssignmentsController və SemesterAssignments tətbiq nöqtələridir. Qorunan dövrlərin yoxlanması tədris təqvimi ilə ortaqdır.

Əlaqəli sənədlər: [arxitektura](ARCHITECTURE.md), [sxem](DATABASE_DESIGN.md), [API](API_CONTRACTS.md), [biznes qaydaları](BUSINESS_RULES.md), [qərarlar](DECISIONS.md), [yoxlama nəticələri](PROGRESS.md) və [işə salma](../README.md).





