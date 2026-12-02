# Pilot istifadəçiləri üçün qəbul sınağı

Koordinator [server yoxlamalarını](PILOT_DEPLOYMENT.md) bitirdikdən sonra müdir, katib və müəllim eyni qeyd dəsti ilə aşağıdakı sınaqları sıra ilə icra edir. Hər iştirakçı öz hesabı və ayrıca brauzer profili ilə daxil olur. Başlıqlarda eyni sınaq kodunu işlədin, məsələn `PILOT-01`. Fayllar və elmi fəaliyyət qeydləri uydurma pilot məlumatı olsun.

## Başlamazdan əvvəl

- SuperAdmin Production API-də universitet, fakültə, A və B kafedraları, A üçün aktiv müdir, katib və müəllim, B üçün ayrıca müdir hesabı yaradır. Hesabın ilk parolu üçün əməkdaşın real pilot poçtuna bərpa kodu gəldiyini yoxlayın. `POST /api/v1/auth/forgot-password` sorğusundan sonra `POST /api/v1/auth/reset-password` ilə parol təyin edilir. Kod və parolu protokola yazmayın. [Hesab və təşkilati struktur müqavilələri](API_CONTRACTS.md)
- A kafedrasında müəllim profilini yaradın və `PUT /api/v1/teachers/{id}/account` ilə həmin müəllimin istifadəçi hesabına bağlayın. Universitetdə son tarixi gələcəkdə olan açıq tədris ili olmalıdır. Hazırda bu ilkin inzibati əməliyyatlar üçün API istifadə olunur.
- Katib `v1.pdf` və məzmununda aydın dəyişiklik olan `v2.pdf` hazırlasın. Hər fayl üçün adı, ölçünü və SHA-256 nəticəsini qeyd edin. Başlanğıcda müdir gözləyən sənəd və elmi fəaliyyət saylarını yazsın.
- Koordinator buraxılış ID-si, cihaz, brauzer versiyası və ekran ölçüsünü qeyd etsin. İş axınını masaüstündə keçin. Telefonla yoxlayarkən menyu düyməsindən istifadə edin və yeni qeydlər üçün fərqli sınaq kodu seçin. Fərdi planı yenidən sıfırdan sınamaq üçün ayrıca müəllim və ya başqa açıq tədris ili seçin.

Pilotda A kafedrasının müdiri Əməkdaşlar → Əlavə et ilə ayrı ünvanlarda bir müəllim və bir katib yaratsın. Hər ikisi ilk giriş keçidindən kod istəsin, poçtuna gələn kodla parol təyin edib öz rolunda daxil olsun. Müəllimin həmmüəllif seçimində və əməkdaşlar siyahısında bir dəfə göründüyünü yoxlayın. B kafedrasının müdiri bu əməkdaşları öz siyahısında görməməlidir.

## Birgə iş axını

| № | İcraçı və addımlar | Gözlənilən nəticə və sübut |
| --- | --- | --- |
| 1 | **Katib.** Sənədlər → Yeni sənəd bölməsində `PILOT-01 protokol` başlığını yazın, v1 PDF-i yükləyin və yoxlamaya göndərin. | Status **Yoxlamada** olur. Müdirin panelində sənəd görünür, paralel əməliyyat yoxdursa gözləyən sənəd sayı bir artır. Sənədin ünvanını yazın. |
| 2 | **Müdir → katib → müdir.** Sənədi “İclas tarixini dəqiqləşdirin” səbəbi ilə qaytarın. Katib bildirişi və səbəbi yoxlasın, v2-ni əlavə edib yenidən göndərsin. Müdir təsdiqləyib arxivləşdirsin. | Arxivdə hər iki versiya ayrıca endirilir. Hər faylın SHA-256 nəticəsi ilkin fayla uyğundur. Sənəd aktiv reyestrdən və gözləyən sənədlərdən çıxır. |
| 3 | **Müdir.** Əməkdaşlarda katib rolunu seçin, adı və yaş/staj aralığını daxil edin. | Siyahıda həmin kafedranın uyğun əməkdaşları qalır. Profilə bağlı hesab bir dəfə göstərilir. |
| 4 | **Müəllim → müdir.** Fərdi iş planlarında açıq ili seçin, bir fəaliyyət və planlaşdırılan nəticə əlavə edin, saxlayıb göndərin. Müdir səbəblə qaytarsın. Müəllim düzəliş edib yenidən göndərsin, müdir təsdiqləsin. | Qaralamanı müəllim və onun kafedra müdiri görür. Qaytarma səbəbi tarixçədə qalır. Müəllim son vəziyyətdə təsdiqlənmiş planı oxuyur. |
| 5 | **Müəllim → müdir.** Elmi fəaliyyət bölməsində sınaq kodlu məqalə, konfrans, qrant, kitab, metodik göstəriş, dərs və metodik vəsait qeyd edin. Məqalənin başlığını yeniləyin. İkinci müəllim eyni kitabı öz hesabında eyni çıxış tarixi və nəşriyyatla əlavə etsin. Müdir kitab kateqoriyasını, hər iki müəllifi və nəşr tarixini əhatə edən aralığı birlikdə seçsin. | Müəllim kateqoriya filtri ilə öz qeydlərini tapır. Müdir A kafedrasının siyahısında yenilənmiş başlığı və düzgün müəllifi görür. Kitab bir sətirdə hər iki müəlliflə görünür. Tarix aralığını daraltdıqda kitab siyahıdan çıxır. Panel və hesabat kitabı bir dəfə sayır. |
| 6 | **Katib → müdir → müəllim.** Katib iclas yaradır, gündəliyə iki mövzu əlavə edir. Müdir müəllimi iştirakçı seçir, iştirak vəziyyətini və protokolu saxlayır. Katib qərar yazır. | Müəllim siyahıya əlavə edildikdən sonra iclası oxuyur. Hər üç hesabda eyni gündəlik sırası, protokol və qərar görünür. Müəllimə redaktə əməliyyatı göstərilmir. |
| 7 | **Müdir.** Hesabatlardan elmi fəaliyyəti həm PDF, həm Excel formatında endirin. | İki fayl açılır. Müəllifləri, nəşriyyatı və elmi fəaliyyət başlıqlarını ekranla tutuşdurun. A hesabatında B kafedrasının qeydi görünməməlidir. |
| 8 | **Hər üç rol.** Öz menyunuzu yoxlayın. Katib və müəllim `/reports` ünvanını açsın. B müdiri A-nın sənəd, plan və iclas ünvanlarını öz sessiyasında açsın. Hər istifadəçi səhifəni yeniləsin, sonra çıxış edib əvvəlki qorunan ünvanı açsın. | Katib və müəllim müdir hesabatına daxil ola bilmir. B müdirinə A-nın məlumatı göstərilmir. Yeniləmə cari sessiyanı bərpa edir. Çıxışdan sonra giriş forması görünür. Sınaqda yalnız pilot üçün yaradılmış qeydlərin ünvanlarını istifadə edin. |

## Şəxsi hesabat, idxal və bildiriş

1. Müəllim bir işdə kafedradan müəllif seçir, bir kənar müəllifi adı ilə əlavə edir və qeydi saxlayır. Müdir kataloqda hər iki adı yoxlayır.
2. Müəllim “Sənədlər” bölməsindən Excel və PDF endirir. Fayllarda yalnız həmin müəllimin daxil etdiyi işlərin olmasını və kənar müəllifin adını yoxlayır.
3. Müəllim “Elmi fəaliyyət → Fayldan idxal et” ilə Excel hesabatını oxudur. Bir işin başlığını dəyişib bütün sətirləri saxlayır. Bir yeni iş əlavə edilməli, qalanları təkrar kimi göstərilməlidir. Word cədvəli və mətnli PDF üçün önbaxışdakı başlıq və tarixləri mənbə sətirləri ilə tutuşdurur.
4. Müdir A kafedrasından bir əməkdaş seçib ona fərdi bildiriş göndərir. Seçilən hesabda mesajı açır, digər əməkdaşın qutusunda görünmədiyini yoxlayır. Sonra ümumi mesajı bütün kafedraya göndərir və B kafedrasında mesajın görünmədiyini yoxlayır.

## Qəbul protokolu

Pilot URL-i: ___  Buraxılış/miqrasiya: ___  Tarix: ___  Koordinator: ___  
Ehtiyat nüsxə və bərpa yoxlaması: ___  HTTPS/health yoxlaması: ___  SMTP çatdırılması: ___

Hər ssenari və cihaz üçün aşağıdakı sətri doldurun. Nəticə **keçdi**, **uğursuz** və ya **icra olunmadı** ola bilər.

| Ssenari | Rol, cihaz, brauzer | Gözləniləndən fərq və ya sübut | Nəticə | Məsul şəxs və təkrar yoxlama |
| --- | --- | --- | --- | --- |
| ___ | ___ | Qeyd ID-si, status, fayl ölçüsü/heşi və ya məxfi məlumatları gizlədilmiş ekran görüntüsü | ___ | ___ |

Başqa kafedranın məlumatı görünərsə sınağı dayandırın, qeyd ID-sini və istifadəçinin rolunu koordinatora bildirin. İcazə pozuntusu, sənəd versiyası itkisi və ya əsas axının bloklanması açıq qaldıqda pilotu genişləndirməyin. Koordinator uğursuz addımları düzəlişdən sonra təkrarladır və müdir, katib, müəllimlə yekun qərarı qeyd edir.

**Pilot qərarı:** ___  **Açıq məsələlər və sahibləri:** ___  **Təsdiqləyənlər və tarix:** ___
