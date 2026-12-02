# Backend arxitekturası

KMS bir ASP.NET Core prosesi və bir SQL Server bazası ilə işləyən modular monolith-dir. Funksional sahələr qat daxilində qovluqlarla ayrılır.

| Layihə | Birbaşa layihə asılılığı | Məsuliyyət |
|---|---|---|
| KMS.Domain | Yoxdur | University, Faculty, Department |
| KMS.Application | KMS.Domain | Hesabın giriş qaydası və permission adları |
| KMS.Infrastructure | KMS.Application | Identity store, təşkilati əlaqələr, EF mapping, migration, tranzaksiyalı bootstrap |
| KMS.Api | KMS.Infrastructure | DI, HTTPS, JWT, request/response, policy, ProblemDetails, health və OpenAPI |
| KMS.UnitTests | KMS.Application | Hesab statusu qaydası |
| KMS.IntegrationTests | KMS.Api | HTTP pipeline və ayrıca SQL bazası ilə auth ssenarisi |

DI konfiqurasiyası Program.cs-dədir. Sorğu üçün DbContext scoped yaradılır. AuthController giriş modelini qəbul edir. PasswordLogin Identity vasitəsilə parolu yoxlayır, AccessTokens isə imzalı cavab yaradır. Qorunan sorğuda JWT yoxlanıldıqdan sonra hesab və aktual rol hüquqları SQL-dən oxunur.

RefreshSessions hər login üçün ayrıca sessiya ailəsi açır. SQL Server ailə sətrində update lock götürür. Tokenin işlənməsi və əvəzləyicisinin əlavə edilməsi eyni tranzaksiyada baş verir. Logout və təkrar istifadə həmin kilidlə ləğvi yazır. API hər qorunan sorğuda JWT-dəki sid, hesab, sessiyanın müddəti və ləğv tarixini yoxlayır.

PasswordUpdates Identity parol əməliyyatını, sessiyaların ləğvini və audit yazısını bir SQL tranzaksiyasında tamamlayır. RecoveryDelivery sorğunu API prosesindəki məhdud növbəyə götürür. Worker hesabı ayrıca DI scope daxilində yoxlayır, aktiv istifadəçi üçün Identity reset token yaradır və SMTP ilə göndərir. API cavabının vaxtı SMTP-dən asılı deyil.

OrganizationDirectory istifadəçinin ID-si ilə bazadakı kafedra təyinatını SQL sorğusunda əlaqələndirir. Siyahı, say və ID üzrə oxu eyni görmə sərhədindən istifadə edir. OrganizationChanges təşkilati əməliyyatı və audit qeydini bir SaveChangesAsync çağırışı ilə saxlayır. Unikal indeks və FK pozuntuları API-də uyğun konflikt və validasiya cavablarına çevrilir.

## Fənn kataloqu

SemesterAssignments xidməti hər təyinat yazısını SQL tranzaksiyasında aparır. AcademicCalendar ilə paylaşdığı LockYear əməliyyatı il bağlanmasını, semestrin dəyişdirilməsini və təyinat yazısını eyni valideyn sətrində növbələyir. Dövr və resurslar yoxlandıqdan sonra təyinat və audit qeydi birlikdə saxlanılır.

SubjectCatalog görünən kafedraları OrganizationDirectory vasitəsilə müəyyən edir. Axtarış, ID üzrə oxuma və yeniləmə həmin sərhəddən başlayır. Yazma və audit qeydi eyni SaveChangesAsync əməliyyatındadır. Subject bir kafedraya aiddir. Gələcək tədris təyinatı ayrıca modeldə SubjectId və SemesterId ilə əlaqələndirilə bilər.

## Tədris təqvimi

Tədris təqvimi üçün AcademicCalendar xidməti universitet görünüşünü OrganizationDirectory-dən götürür. API semestri həm il, həm semestr ID-si ilə axtarır. İl intervalının dəyişdirilməsi, bağlanma və semestr yazıları eyni valideyn sətrində SQL update lock alır. Qoruma yoxlaması, dəyişiklik və audit eyni tranzaksiyaya daxildir.

## Müəllim profilləri

Tədris modulları müəllimə Teachers.Id ilə istinad edə bilər. TeacherProfiles xidməti profil və hesab sahibliyini serverdə yoxlayır. Eyni görünmə sorğusu ID üzrə baxış, axtarış, nəticə sayı və səhifələmə üçün istifadə olunur. Yazı əməliyyatları təşkilati audit cədvəlinə Teacher resurs tipi ilə daxil edilir.

## Dərs yükünün gələcək inteqrasiyası

Təklif olunan axın dekanlıq tapşırığının qəbulu və yoxlanması, Forma 6-nın hazırlanması və yoxlanması, Forma 3, müəllimlərə bölgü, yoxlama, təsdiq və yekun hesabat mərhələlərindən ibarətdir. Bu ardıcıllıq sənəd sahibləri ilə dəqiqləşdiriləcək.

Real Excel nümunələri alındıqda Infrastructure daxilində şablon versiyasına uyğun oxuma/yazma, Application daxilində çevrilmə və keçid qaydaları yerləşdiriləcək. Hər nəticə ilkin sənədin versiyasına, kafedraya, tədris ilinə və semestrə bağlanmalıdır. Təsdiqdən əvvəl fərqlər, bölüşdürülməmiş saatlar və mənbə sətirləri izlənməlidir. Sütunlar, düsturlar və limitlər üçün nümunə sənədlər və universitet normativləri gözlənilir.
