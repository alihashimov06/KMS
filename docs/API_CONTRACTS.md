# API müqavilələri

Biznes endpoint-ləri URL-də major versiya daşıyır. Uyğunsuz müqavilə dəyişikliyi yeni major versiya tələb edir. Sorğular HTTPS üzərindən göndərilir.

## Şəxsi bildirişlər

| Yol | Cavab |
| --- | --- |
| `GET /api/v1/notifications` | Cari hesabın cari kafedrasına aid şəxsi qutusu. `unreadOnly=true` yalnız oxunmamış bildirişləri seçir. `page` standart olaraq 1, `pageSize` 25-dir (maksimum 100). Cavabda `items`, `total`, `page`, `pageSize` gəlir. Ən yeni bildiriş birinci göstərilir. |
| `PUT /api/v1/notifications/{id}/read` | Gövdəsiz sorğu. İlk oxunma vaxtını yazır və 204 qaytarır. Təkrar sorğu da 204 qaytarır və ilkin vaxtı qoruyur. |

Hər elementdə `id`, `kind`, `resourceId`, `version`, `message`, `createdAt`, `readAt` var. `readAt: null` oxunmamış bildiriş deməkdir. Əvvəlki tapşırıq bildirişləri şəxsi qutudan çıxarılıb. `DocumentSubmitted`, `DocumentApproved`, `DocumentReturnedForRevision` və `DocumentArchived` hadisələrində təqdim edilmiş PDF versiyası göstərilir. Resursu açmaq üçün sənəd API-sinin cari giriş qaydaları tətbiq edilir.

Sessiyasız sorğu 401 qaytarır. Başqasının, keçmiş kafedranın və ya mövcud olmayan bildirişin ID-sini oxunmuş kimi işarələmək 404 qaytarır.

## Kafedra dashboardu

`GET /api/v1/departments/{departmentId}/dashboard` kafedra müdirinə öz kafedrasının cari göstəricilərini bir JSON cavabında verir. Hesablama bütün dövrləri əhatə edir.

| Sahə | Mənası |
| --- | --- |
| `departmentId`, `asOfDate` | Kafedra ID-si və göstəricilərin hesablandığı Bakı tarixi (`yyyy-MM-dd`). |
| `pendingDocumentCount`, `pendingDocuments` | Cari statusu `Submitted` olan sənədlərin sayı və siyahısı. Hər elementdə `id`, `title`, `version` qaytarılır. Siyahı başlığa, sonra ID-yə görə sıralanır. |
| `scientificActivities` | Kafedra kataloqunda birləşdirilmiş əsərlərin kateqoriyalar üzrə sayı və cəmi. |

Məlumatı olmayan kafedraya 200, sıfır saylar və boş sənəd siyahısı qaytarılır. Sessiyasız sorğu 401, katib və ya müəllim rolu 403, başqa kafedranın və ya mövcud olmayan kafedranın ID-si 404 cavabı alır.

## Kafedra hesabatları

Kafedra müdiri Bearer token ilə öz kafedrasının hesabatını endirir. GET sorğusunda `format=pdf` və ya `format=xlsx` verilir. Cavab endirilən fayldır. Hesabatda kafedranın adı, qeydlərin sayı və hər qeyd üçün bir sətir var.

| Yol | Sütunlar və sıralama |
| --- | --- |
| `/api/v1/departments/{departmentId}/reports/scientific-activities` | Fəaliyyətin adı, müəlliflər, kateqoriya, çıxış tarixi və nəşriyyat. Fəaliyyət tarixinə görə azalan sıra. Müəllimin adı boşdursa, profilin e-poçtu göstərilir. |

Eyni tarixli qeydlər ID ilə sıralanır. İxrac bütün sətirləri əhatə edir. Excel tarixləri tarix tipində, mətnləri mətn xanalarında saxlayır. Sorğuda format buraxıldıqda və ya dəstəklənməyən format verildikdə 400, giriş edilmədikdə 401, uyğun olmayan rola 403, başqa kafedra və ya naməlum kafedra ID-si üçün 404 qaytarılır.

## Kafedra sənədləri

Bu reyestrə kafedra müdiri və katibi Bearer token ilə daxil olur. Server kafedranı və müəllif hesabını sessiyadan müəyyən edir.

| Metod və yol | Giriş və cavab |
| --- | --- |
| `POST /api/v1/documents` | Multipart sahələr `title` (1–200 simvol), `category` (1–80 simvol), `file` (PDF). 201 cavabında `id`, `version: 1` və detalın Location ünvanı gəlir. |
| `GET /api/v1/documents` | `category`, `page`, `pageSize` seçimlidir. `items`, `page`, `pageSize`, `total` qaytarılır. Ən yeni sənədlər əvvəl gəlir, vaxt bərabərdirsə ID ilə sıralanır. |
| `GET /api/v1/documents/{id}` | `document` daxilində müəllif, kafedra, yaradılma vaxtı, status və cari versiya gəlir. `versions` nömrəyə görə sıralanır və hər faylın adını, tipini, bayt ölçüsünü, yükləyən hesabı və vaxtını göstərir. |
| `POST /api/v1/documents/{id}/versions` | Multipart sahələr `expectedVersion` və `file`. 201 cavabı yeni nömrəni və endirmə ünvanını verir. Cari versiya dəyişibsə 409 qaytarılır. |
| `GET /api/v1/documents/{id}/versions/{number}/file` | 200 cavabı seçilmiş versiyanın PDF baytlarını endirmə əlavəsi kimi qaytarır. |

Səlahiyyətsiz rol 403, sessiyasız sorğu 401, başqa kafedranın sənədi və ya mövcud olmayan versiyanın endirilməsi 404 qaytarır. Boş və ya uyğunsuz sahə, PDF uzantısı, MIME tipi və ya imzası üçün 400, fayl həddini aşdıqda 413 qaytarılır. Standart hədd 5 MiB-dir. Nümunədə `$api` HTTPS baza ünvanı, `$token` isə katibin giriş tokenidir.

```powershell
curl.exe -H "Authorization: Bearer $token" -F "title=İclas protokolu" -F "category=Protokol" -F "file=@protokol.pdf;type=application/pdf" "$api/api/v1/documents"
```

### Sənədin yoxlanması və təsdiqi

Aşağıdakı yollar `/api/v1/documents/{id}` ünvanına əlavə olunur. Sorğu gövdəsi JSON-dur. `expectedVersion` istifadəçinin baxdığı PDF-in müsbət tam nömrəsidir.

| POST yolu | Rol | Sorğu nümunəsi | Status keçidi |
| --- | --- | --- | --- |
| `/submit` | Kafedra katibi | `{"expectedVersion":2}` | Draft → Submitted |
| `/approve` | Kafedra müdiri | `{"expectedVersion":2}` | Submitted → Approved |
| `/return` | Kafedra müdiri | `{"expectedVersion":2,"comment":"İclas tarixini düzəldin."}` | Submitted → ReturnedForRevision |

Uğurlu keçid 204 qaytarır. Başqa kafedranın sənədi üçün 404, uyğun olmayan rol üçün 403, səhv status və ya köhnə versiya üçün 409 qaytarılır. Qaytarma səbəbi məcburidir və 2000 simvoladək ola bilər. Etibarsız gövdə üçün cavab 400-dür.

Qaytarılmış sənədə yeni PDF versiyası əlavə edildikdə status `Draft` olur. Katib bu versiyanı yenidən təqdim edə bilər. `Submitted` və `Approved` statuslarında fayl əlavə etmək cəhdi 409 qaytarır. Detal cavabının `reviewHistory` siyahısı təqdimat və qərarları yazılma ardıcıllığı ilə göstərir. Hər qeyddə `version`, `status`, `actorId`, `at` və `comment` sahələri var.

### Sənəd arxivi

| Metod və yol | İcazə və nəticə |
| --- | --- |
| `POST /api/v1/documents/{id}/archive` | Kafedra müdiri. JSON nümunəsi `{"expectedVersion":3}`. Öz kafedrasının həmin nömrəli təsdiqlənmiş sənədini `Approved` statusundan `Archived` statusuna keçirir və 204 qaytarır. |
| `GET /api/v1/documents/archive` | Kafedra müdiri və katibi. Öz kafedrasının arxivindən kateqoriyaya görə filtrlənən, səhifələnən siyahı. `category`, `page`, `pageSize` və cavab formatı aktiv reyestrlə eynidir. |
| `GET /api/v1/documents/{id}` | Arxiv siyahısındakı ID ilə sənədin məlumatlarını, versiyalarını və arxivləşdirmə daxil olmaqla tarixçəsini oxuyur. |
| `GET /api/v1/documents/{id}/versions/{number}/file` | Arxivdəki sənədin seçilmiş PDF versiyasını endirir. |

Arxivə keçən sənəd aktiv siyahıdan və onun ümumi sayından çıxır. Arxivləşdirmə tarixçədə müdirin hesabı, vaxt və təsdiqlənmiş versiya ilə görünür. Köhnə versiya, təsdiqdən əvvəlki sorğu və təkrar arxivləşdirmə 409 qaytarır. Katibin arxivləşdirmə cəhdi 403, başqa kafedra müdirinin eyni əməliyyatı 404 qaytarır.

## Elmi fəaliyyət

Müəllim şəxsi qeydlərini yaradır və versiya ilə yeniləyir. POST və PUT üçün əsas sahələr `category`, `title`, `activityDate`, `publisher`, `description` və `coauthorIds` (kafedra müəllim profillərinin ID-ləri) şəklindədir. Kateqoriyalar Article, Conference, Grant, MethodicalGuide, MethodicalInstruction, TeachingAid və Book-dur. Əvvəlki Project qeydi oxuna və redaktə edilə bilər. Yeni Project yaradılması 400 qaytarır.

`GET /api/v1/scientific-activities/authors` kafedranın müəllif seçimlərini qaytarır. Siyahı sorğusu `teacherId`, `coauthorId`, `category`, `publishedOn`, `from` və `to` filtrlərinin kəsişməsini götürür. Hər iki sərhəd daxildir. Həmmüəllif filtri ən azı iki fərqli müəllifi olan işi seçir. Kafedra kataloqunda başlıq, kateqoriya, çıxış tarixi və nəşriyyat uyğun olduqda şəxsi qeydlər bir sətirdə birləşir. Ad və nəşriyyat müqayisəsi hərf registrini və əlavə boşluqları nəzərə almır. Müəlliflər profil ID-si üzrə bir dəfə sayılır.

## Əməkdaşlar

Yalnız kafedra müdiri `GET /api/v1/staff` ilə öz kafedrasının hesablarını və müəllim profillərini görür. Hesabla əlaqəli profil bir dəfə göstərilir. Ad, rol, yaş və iş stajı filtrləri brauzerdə bu siyahıya birlikdə tətbiq olunur. `PUT /api/v1/staff/{kind}/{id}` yalnız öz kafedrasında doğum və işə başlama tarixlərini, profilə bağlanmamış hesab üçün adı yeniləyir. Tarixi məlum olmayan əməkdaş yaş/staj filtrinə daxil edilmir.

İclas iştirakçıları üçün müdir və katib `GET /api/v1/meetings/eligible-participants?departmentId=...` istifadə edir. Tapşırıq marşrutları ləğv edilib.

## Kafedra iclasları

Kolleksiya yolu `/api/v1/meetings`-dir. Bütün əməliyyatlar Bearer token tələb edir.

| Metod və yol | Sorğu | Cavab |
|---|---|---|
| POST kolleksiya | departmentId, title, startsAt (UTC fərqi ilə ISO tarix və saat) | 201, id və Location. İlkin versiya 1 |
| GET kolleksiya | departmentId seçimlidir, page və pageSize | items, total, page, pageSize. Ən yeni tarix birinci |
| GET /{id} | | meeting, agenda, participants, minutes, decisions |
| PUT /{id}/agenda | version, items massivi. Hər elementdə topic | 204. Gündəlik göndərilən ardıcıllıqla əvəz olunur |
| PUT /{id}/participants | version, participants massivi. Hər elementdə accountId və attendance | 204. Siyahı əvəz olunur, boş massiv bütün iştirakçıları çıxarır |
| PUT /{id}/minutes | version, text | 204. Protokol mətni saxlanılır |
| POST /{id}/decisions | version, text | 201 və qərarın id-si |
| PUT /{id}/decisions/{decisionId} | version, text | 204. Qərarın ID-si saxlanılır |

İştirak üçün Invited, Present və Absent qəbul edilir. Hər uğurlu yazı iclasın versiyasını bir artırır. Cari versiyanı GET cavabındakı meeting.version sahəsindən götürün. Köhnə versiya 409, təkrar iştirakçı və ya yararsız məlumat 400, başqa kafedranın hesabını əlavə etmək 404 qaytarır.

## Müəllimin fərdi iş planı

Kolleksiya `/api/v1/work-plans` yolundadır. Müəllim öz hesabına bağlı profil üçün, müdir isə öz kafedrasından seçdiyi müəllim profili üçün plan yaradır. Hər müəllimin bir tədris ilində bir planı ola bilər.

| Metod və yol | Sorğu | Nəticə |
|---|---|---|
| POST kolleksiya | academicYearId, müdir üçün teacherId | 201, id və Location. İlkin status Draft, versiya 1 |
| GET kolleksiya | academicYearId seçimlidir, page və pageSize | Müəllimin öz planları və ya müdir üçün kafedrasının bütün planları |
| GET /{id} | Bearer | plan, activities və history. Müdir öz kafedrasının qaralamalarını da görür |
| PUT /{id} | version, activities | Müəllim və ya müdir redaktə edilə bilən planın fəaliyyət siyahısını tam əvəz edir |
| POST /{id}/submit | version | Müəllim ən azı bir fəaliyyətlə planı müdirə göndərir |
| POST /{id}/return | version, comment | Müdir səbəbi göstərərək planı düzəlişə qaytarır |
| POST /{id}/approve | version | Müdir göndərilmiş versiyanı təsdiqləyir |
| POST /{id}/reopen | version | Müəllim və ya müdir açıq ildə Submitted və ya Approved planı tarixçəni saxlayaraq Draft vəziyyətinə qaytarır |
| DELETE /{id}?version=N | cari versiya | Açıq ildə Draft və ya ReturnedForRevision planı fəaliyyətləri və tarixçəsi ilə silinir |

Hər fəaliyyətin category (Teaching, Scientific, Methodical və ya Other), description, plannedResult və seçimli actualResult sahələri var. Uğurlu dəyişiklik 204 qaytarır və versiyanı bir artırır. Cari versiyanı GET cavabındakı plan.version sahəsindən götürün. Köhnəlmiş versiya, yolverilməz keçid, təkrar illik plan və bağlanmış il üçün 409 qaytarılır. Rol uyğun deyilsə 403, plan istifadəçinin görmə dairəsindən kənardadırsa 404 qaytarılır.

## Semestr üzrə təyinatlar

Qrup yaratmaq üçün `POST /api/v1/student-groups` sorğusuna departmentId və code göndərilir. Siyahı üçün GET eyni yolu, tək qrup üçün GET həmin yolun sonunda qrup ID-sini qəbul edir. Siyahıda departmentId filtri var. Uğurlu yaratma 201, id və Location qaytarır.

Təyinat kolleksiyası `/api/v1/semesters/{semesterId}/teaching-assignments` yolundadır. Semestr URL-dən götürülür. POST və PUT üçün JSON gövdəsi subjectId, teacherId və groupId sahələrindən ibarətdir.

| Metod | Cavab |
|---|---|
| POST kolleksiya | 201, id və Location |
| GET kolleksiya | items, total, page, pageSize. teacherId, subjectId və groupId filtrləri birlikdə işləyir |
| GET /{id} | id, semesterId, subjectId, teacherId, groupId |
| PUT /{id} | Açıq semestrdə təyinatı yeniləyir, 204 |
| DELETE /{id} | Açıq semestrdə təyinatı ləğv edir, 204 |

Hər iki kolleksiya page və pageSize qəbul edir (standart 1 və 25, maksimum ölçü 100). İcazəsiz yazma 403, görünməyən və ya uyğun gəlməyən resurs 404, təkrar kombinasiya, passiv fənn/müəllim və ya qorunan dövrə yazma 409 qaytarır.

## Fənn kataloqu

Kolleksiya yolu `/api/v1/subjects`-dir. Məsələn, `GET /api/v1/subjects?search=CS&isActive=true&sort=code&page=1&pageSize=10` görünən aktiv fənnləri kod və adda axtarır.

| Metod | Müqavilə |
|---|---|
| GET kolleksiya | items, total, page, pageSize. departmentId və isActive birlikdə tətbiq oluna bilər. Status verilməsə hər iki status görünür |
| GET /{id} | id, departmentId, code, name, credits, description, isActive |
| POST kolleksiya | departmentId, code, name, credits və isActive məcburidir. description seçimlidir. 201, id və Location |
| PUT /{id} | code, name, credits və isActive ilə tam yeniləmə. description seçimlidir. 204 |
| DELETE /{id} | Fənni passivləşdirir. Təkrar sorğu da 204 qaytarır. PUT ilə yenidən aktivləşdirmək mümkündür |

Sıralama üçün name, -name, code və -code qəbul olunur. Standart sıralama ada görədir. Bərabər nəticələri ID ayırır. Standart səhifə 1, ölçü 25, maksimum ölçü 100-dür. total icazə və filtrlər tətbiq edildikdən sonra hesablanır. Görünməyən fənn 404, oxuma hüquqlu istifadəçinin yazma cəhdi 403, təkrar kafedradaxili kod 409, yararsız kredit və ya sorğu parametri 400 qaytarır.

## Tədris təqvimi

Aşağıdakı yolların kökü `/api/v1/academic-years`-dir. Adi istifadəçi öz kafedrasının universitetinin təqvimini oxuyur. SuperAdmin bütün təqvimləri oxuya və açıq dövrləri idarə edə bilir.

| Metod və yol | Sorğu və nəticə |
|---|---|
| GET kolleksiya | universityId seçimli filtrdir. Ən yeni başlayan il əvvəl gəlir |
| POST kolleksiya | universityId, name, startsOn, endsOn. 201, id və Location |
| GET /{yearId} | 200, universitet ID-si, ad, tarixlər, closedAt və isReadOnly |
| PUT /{yearId} | name, startsOn, endsOn. Uğurlu dəyişiklik 204 |
| POST /{yearId}/close | Gövdəsiz. Açıq ili bağlayır. Eyni açıq şəkildə bağlanmış il üçün təkrar sorğu 204 |
| GET /{yearId}/semesters | Həmin ilin semestrləri başlanğıc tarixi ilə sıralanır |
| POST /{yearId}/semesters | name, startsOn, endsOn. 201, id və Location |
| GET və PUT /{yearId}/semesters/{id} | GET cavabında academicYearId qaytarılır. PUT ad və tarixləri yeniləyir, 204 qaytarır |

Siyahılar page və pageSize qəbul edir. Standart dəyərlər 1 və 25, maksimum ölçü 100-dür. Cavab items, page, pageSize və total sahələrini daşıyır. Tarixlər ISO formatındadır, məsələn `2026-09-15`. İl sərhədini aşan semestr və ya mövcud semestri kənarda qoyan il dəyişikliyi 400, yanlış il–semestr cütü 404, təkrar ad və ya qorunan dövrə yazma 409 qaytarır.

## Müəllim profilləri

Müəllim profilləri ayrıca `/api/v1/teachers` kolleksiyasında idarə olunur.

| Müəllim əməliyyatı | Giriş və cavab |
|---|---|
| GET /teachers | Görünən profillər. Cavabda items, total, page, pageSize |
| GET /teachers/{id} | Tam profil və UTC createdAt, updatedAt. Görünməyən profil üçün 404 |
| POST /teachers | SuperAdmin və ya öz kafedrasında katib. Profil sahələri və departmentId. 201, id və Location |
| PUT /teachers/{id} | Həmin redaktorlar. Profil sahələrinin tam yenilənməsi, 204 |
| PUT /teachers/{id}/account | Yalnız SuperAdmin. applicationUserId eyni kafedranın hesab ID-si olduqda əlaqə yaradır, null olduqda ayırır. 204 |
| PUT /teachers/{id}/contact | Profilə bağlı istifadəçi öz telefonunu phoneNumber ilə yeniləyir, null ilə təmizləyir. 204 |

Cədvəldəki yolların prefiksi `/api/v1`-dir. Yaratma və yeniləmədə firstName, lastName, email, position, employmentStatus məcburidir. middleName, phoneNumber, academicDegree, academicTitle seçimlidir. employmentStatus üçün Active və Inactive qəbul olunur. Təkrar kafedradaxili email, artıq bağlı hesab və paralel yazma konflikti 409 qaytarır.

Məsələn, `GET /api/v1/teachers?search=Leyla&position=Lecturer&employmentStatus=Active&sort=-name&page=1&pageSize=10`. Axtarış ad-soyad, ata adı və email daxilində aparılır. departmentId, position və employmentStatus filtrləri birlikdə işləyir. name və -name soyad və ada görə sıralayır, ID bərabərliyi ayırır. Standart səhifə 1, ölçü 25, maksimum ölçü 100-dür. total yalnız görünən və filtrə uyğun profilləri sayır.

## Universitet, fakültə və kafedra

Üç kolleksiyanın yolları `/api/v1/universities`, `/api/v1/faculties` və `/api/v1/departments` şəklindədir.

| Əməliyyat | Sorğu | Cavab |
|---|---|---|
| GET kolleksiya | Bearer. page (1–1000000), pageSize (1–100), search, sort (name və ya -name). Fakültə üçün universityId, kafedra üçün facultyId filtri | 200, items, page, pageSize, total. Standart səhifə 1, ölçü 25 |
| GET kolleksiya/{id} | Bearer | 200, id, name, parentId. Universitet üçün parentId null-dır. Mövcud olmayan və ya görünməyən qeyd üçün 404 |
| POST kolleksiya | SuperAdmin. name, fakültə üçün universityId, kafedra üçün facultyId | 201, id və Location. Naməlum valideyn üçün 400, təkrar ad üçün 409 |
| PUT kolleksiya/{id} | SuperAdmin. Yalnız name, 1–200 simvol | 204. Təkrar ad üçün 409 |
| DELETE kolleksiya/{id} | SuperAdmin | 204. Asılı qeyd olduqda 409 |

Siyahıdakı element ID üzrə oxu ilə eyni formadadır. Ad üzrə sıralamada bərabər nəticələri ID ayırır. Girişsiz sorğu 401, adi hesabın yazma cəhdi 403 qaytarır. Xarici valideyn filtri görünən nəticələri genişləndirmir.

## Hesablar və xidmət vəziyyəti

| Metod və yol | Giriş | Nəticə |
|---|---|---|
| POST /api/v1/auth/login | JSON email, password | 200, accessToken və expiresAtUtc |
| POST /api/v1/auth/refresh | Refresh cookie və X-KMS-CSRF başlığı | 200, accessToken və expiresAtUtc, yenilənmiş cookie |
| POST /api/v1/auth/logout | Refresh cookie və X-KMS-CSRF başlığı | 204, cookie silinir |
| GET /api/v1/auth/me | Authorization Bearer token, profile.read | 200, id, userName, roles |
| POST /api/v1/auth/change-password | Bearer və JSON currentPassword, newPassword | 204, bütün sessiyalar bağlanır. Yanlış cari parol və ya siyasət pozuntusu 400 |
| POST /api/v1/auth/forgot-password | JSON email | Növbəyə qəbul 202. SMTP sazlanmayıbsa və ya növbə doludursa 503 |
| POST /api/v1/auth/reset-password | JSON email, token, newPassword | 204. Etibarsız, işlənmiş, vaxtı bitmiş kod və ya siyasət pozuntusu 400 |
| POST /api/v1/accounts | SuperAdmin, JSON email, departmentId, role | 201 və id. Təkrar hesab 409 |
| PUT /api/v1/accounts/{id}/access | SuperAdmin, JSON departmentId, role, isActive | 204. Naməlum hesab 404, uyğun olmayan rol və ya kafedra 400 |
| GET /health/live | Açıq | 200, proses cavab verir |
| GET /health/ready | Açıq | Identity cədvəli oxunursa 200, əks halda 503 |
| GET /swagger/v1/swagger.json | Development | OpenAPI |
| GET /swagger/index.html | Development | Swagger UI |

Login application/json qəbul edir. Access token 5 dəqiqə qüvvədədir və client yaddaşında saxlanılır. Login və refresh cavabları cache-lənmir. Brauzer __Host-KmsRefresh cookie-sini HTTPS ilə qəbul edir və eyni origin-də avtomatik göndərir. Cookie Secure, HttpOnly, SameSite=Strict və Path=/ atributları ilə verilir.

Parol endpoint-ləri JSON qəbul edir və eyni IP üçün dəqiqədə 10 sorğulu ortaq limit tətbiq edir. Forgot cavabı bütün düzgün formatlı ünvanlar üçün eynidir. Aktiv hesabın ünvanına göndərilən kod 15 dəqiqə qüvvədədir. Reset cavabından sonra yeni login tələb olunur. Parol minimum 12 simvoldan ibarət olmalı, böyük və kiçik hərf, rəqəm və xüsusi simvol ehtiva etməlidir.

Refresh və logout gövdəsiz POST qəbul edir. Hər ikisində `X-KMS-CSRF: 1` məcburidir. CORS aktiv deyil. Brauzer başqa origin-dən bu xüsusi başlığı göndərmək üçün preflight icazəsi tələb edir. Gələcək frontend eyni origin-də yerləşdirilməli və ya CORS siyasəti etibarlı origin-lərlə məhdudlaşdırılmalıdır.

Client eyni sessiyada tablar arasında refresh sorğularını növbələməlidir. İstifadə edilmiş cookie ilə təkrar sorğu sessiyanı ləğv edir. Şəbəkə xətasından sonra əvvəlki cookie ilə kor-koranə retry sessiyanı bağlaya bilər. Refresh 401 qaytardıqda yenidən login tələb olunur. Logout təkrarlandıqda və ya cookie olmadıqda da 204 qaytarır.

Validation 400, etibarsız hesab, token və ya sessiya 401, çatışmayan permission və ya CSRF başlığı 403, limit aşılması 429 qaytarır. Refresh və logout üçün IP üzrə ortaq limit dəqiqədə 60 sorğudur. API xətaları ProblemDetails, health cavabları qısa mətndir.

Əməkdaşlar → Əlavə et forması `POST /api/v1/staff` sorğusunda `firstName`, `lastName`, `email` və `role` göndərir. Müdir öz kafedrasına müəllim (Teacher) və ya katib (DepartmentSecretary) əlavə edir. Müəllim hesabı və profili bir tranzaksiyada əlaqələndirilir. Eyni kafedrada həmin e-poçtla tək, hesaba bağlanmamış profil varsa, o saxlanılır. Mövcud hesab üçün cavab 409-dur. Yeni əməkdaş ilk parolunu mövcud parol bərpa axını ilə təyin edir.

## Müəllimin elmi iş faylları

Yalnız Teacher rolu üçün `GET /api/v1/scientific-activities/my-report?format=pdf|xlsx` müəllimin öz qeydlərindən fayl hazırlayır. Müəllim identifikatoru sessiyadan götürülür.

`POST /api/v1/scientific-activities/import/preview` multipart sorğuda `file` qəbul edir və redaktə oluna bilən sətirlər qaytarır. Oxunmayan və ya boş mətnli fayl üçün 422 qaytarılır. `POST /api/v1/scientific-activities/import` 1–200 elmi fəaliyyət obyekti qəbul edir. Cavabda `added` və `skipped` sayları var.

## Müdirin bildiriş göndərməsi

`GET /api/v1/notifications/recipients` müdirin kafedrasında mesaj qəbul edə bilən hesabları verir. `POST /api/v1/notifications/send` 512 simvoladək `message`, `all` və `recipientIds` qəbul edir. Ümumi göndərişdə siyahı boş, fərdi göndərişdə ən az bir ID olmalıdır. Cavabda `sent` faktiki alıcı sayıdır.

Elmi fəaliyyət yazılarında `coauthorIds` müəllim profillərinə bağlanır. `externalCoauthors` ən çox 100 mətn adını saxlayır. Hər ad ən çox 200 simvoldur. `GET /api/v1/scientific-activities/coauthor-names` təklifləri, siyahıda `coauthorName` isə mətnlə saxlanmış həmmüəllif üzrə nəticələri verir.
