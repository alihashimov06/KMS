# İrəliləyiş

## 3 dekabr 2026 — GitHub reposu

KMS üçün [özəl GitHub reposu](https://github.com/alihashimov06/KMS) yaradıldı. Əsas qol `main` adlanır. İlkin versiyaya backend, frontend, testlər, skriptlər və layihənin sənədləri daxildir.

## İş yükü modulunda axtarış sahələri

Forma 2 və Forma 6 cədvəllərində, iş yükü bölgüsündə və bölgü tarixçəsində lupa üçün ayrıca yer ayrıldı. Brauzerdə cədvəlin axtarış sahəsində işarə ilə mətn arasında 10 piksel ölçüldü. Playwright testi cədvəl axtarışını 390, 768, 1440 və 1920 piksel enlərində, eləcə də fənn və tarixçə axtarışlarını yoxlayır.

## 30 noyabr 2026 — iş yükünün bölüşdürülməsi

Müdirin menyusuna Forma 2 idxalı, Forma 6 hesablanması, illik Excel ixracı, müəllim üzrə sınaq bölgüsü və versiya tarixçəsi əlavə olundu. Mənbədəki patokun iki qrupu üçün nəticə 56 və 26 saatdır. Forma 3 rəsmi şablonu gözləyir. [Saatların mənbə sətirləri və istifadə qaydası](WORKLOAD.md)

## 30 noyabr 2026 — fərdi iş planında düymələrin düzülüşü

Redaktə olunan planda **Fəaliyyət əlavə et**, **Dəyişiklikləri saxla**, **Müdirə göndər** və **Planı sil** bir sətirdə yerləşir. Müdirin görünüşündə ona aid üç düymə göstərilir. Dar ekranda nişanların altında **Əlavə et**, **Saxla**, **Göndər** və **Sil** yazılır. Ekran oxuyucusu hər düymənin tam adını oxuyur. Silmə təsdiqi sətrin altında açılır. İstifadəçi əməliyyatı ləğv edəndə fokus silmə düyməsinə qayıdır.

React yığımı tamamlandı. Müəllim və müdirin plan yaratmaq, fəaliyyət əlavə etmək, saxlamaq, təsdiqə göndərmək və silmək sınaqları masaüstündə və telefon emulyasiyasında keçdi. Playwright ilə müəllimin demo planında 320, 390, 699, 848 və 1360 piksel enlərdə dörd düymənin bir sətirdə panelə sığdığı ölçüldü. 390 × 844 telefon emulyasiyasında toxunaraq silmə təsdiqini açmaq və ləğv etmək də yoxlanıldı.

## 30 noyabr 2026 — müəllim paneli, filtrlər və fərdi plan düymələri

Müəllim panelində elmi fəaliyyət, fərdi iş planları və iclas kartlarının bütün səthi müvafiq siyahını açır. Son qeydlərin sətirlərində keçid oxu görünür. Kartlar, sətirlər və əməliyyat düymələri siçan üzərinə gələndə və toxunanda rəngini dəyişir. Klaviatura ilə seçilən keçid və düymə konturla göstərilir.

Elmi fəaliyyət bölməsində hər iki rol üçün **Filtrləri təmizlə** düyməsi açıq bənövşəyi fon, çərçivə və sıfırlama işarəsi aldı. Müdirin **Əməkdaşlar** bölməsinə eyni düymə əlavə edildi. Bir basışla ad, rol, yaş və iş stajı üzrə seçimlər birlikdə təmizlənir.

Fərdi iş planında **Fəaliyyət əlavə et** düyməsi “+” işarəsi ilə göstərilir. **Planı sil** və **Fəaliyyəti sil** düymələrində açıq qırmızı fon və zibil qutusu işarəsi var. Planı silmək ayrıca qırmızı **Bəli, planı sil** düyməsi ilə təsdiqlənir. Həmmüəllif seçimi, iclas redaktəsi və ləğv əməliyyatlarının düymələrinə də görünən fon verildi.

React yığımı uğurla tamamlandı. Edge-də 1360 × 920 masaüstü ölçüsündə bütün 7 ssenari keçdi. 390 × 844 telefon emulyasiyasında ayrıca sınaq bazası ilə müəllim və müdirin iş axını da keçdi. Testlər düymələrin adi fonunu, hover və toxunma rənglərini, əvvəlki rəngə qayıtmasını, filtrlərin sıfırlanmasını, plana fəaliyyət əlavə edilməsini və təsdiqdən sonra silinməsini yoxlayır. Playwright MCP ilə lokal demo hesablarında da müəllimin kart keçidi, filtr düyməsinin klaviatura fokusu, azaldılmış hərəkət rejimi və müdirin əməkdaş filtrlərini təmizləməsi yoxlanıldı.

## 30 noyabr 2026 — düymələrin siçan və toxunma ilə davranışı

Giriş, şifrə təyini və iş panelindəki düymələr siçan üzərinə gələndə rəngini dəyişir. Əsas əməliyyatlarda yumşaq kölgə, «Daxil ol» düyməsində isə oxun qısa hərəkəti görünür. Düymə kimi işləyən keçidlər, menyu, nişanlar və fayl seçimi də vizual reaksiya verir. Klaviatura fokusu konturla göstərilir. Hərəkəti azaltma seçimi aktiv olanda rəng və fokus işarəsi qalır, hərəkətli keçidlər söndürülür.

React yığımı uğurlu oldu. Edge-də giriş, şifrənin göstərilməsi, kod sorğusu, geri qayıtma, yeni şifrənin saxlanması, hesabat ixracı, üst zolaq və yan menyu yoxlanıldı. Sınaq sorğusu gözləyərkən deaktiv düymənin hover rəngi almadığı təsdiqləndi. 390 × 844 telefon emulyasiyasında düymə toxunulan anda reaksiya verdi və toxunuş buraxılanda və ya ləğv ediləndə adi vəziyyətinə qayıtdı.

## 28 noyabr 2026 — müdir panelinin yeni dizaynı

Təsdiqlənmiş [masaüstü maketi](design/kms-kafedra-paneli.png) React tətbiqinə uyğunlaşdırıldı. Müdir, müəllim və katib öz rollarına uyğun menyudan istifadə edir. Üst zolaqdan bölmə axtarmaq, bildiriş qutusuna keçmək və yığcam görünüşü seçmək olur.

Müdir panelində kartlar kafedranın əməkdaşlarını, elmi işlərini, cari tədris ilinin fərdi iş planlarını və təsdiq gözləyən sənədlərini göstərir. Elmi fəaliyyətin halqavari qrafiki kafedra kataloqundakı bölgünü istifadə edir. Sütun qrafiki cari ilə aid planların bütün səhifələrini hesablayır. Tədris ili müəyyən edilməyəndə panel bunu ayrıca bildirir. Yoxlamada olan sənədin adına basmaqla onun səhifəsi açılır.

Edge-də 1360 × 920 masaüstü ölçüsündə 7 ssenari, 390 × 844 telefon emulyasiyasında 7 ssenari keçdi. Əhatəyə hər üç rolun iş axınları, çoxsəhifəli planların hesablanması, bölmə axtarışı və yığcam görünüş daxildir. Nümunə məlumatla 1440 × 900 və 390 × 844 ekran görüntülərində kartlar, qrafiklər və üfüqi daşma ayrıca yoxlanıldı.

## 27 noyabr 2026 — pilot buraxılışının lokal yoxlanması

- SMTP xidməti kod sorğusunu qəbul edə bilməyəndə giriş ekranı səbəbi izah edir və eyni ünvanla təkrar cəhdə imkan verir. Yerli SMTP parametrləri üçün `scripts/Set-LocalRecoveryMail.ps1` əlavə edildi. Ayrı Development konfiqurasiyasında mövcud parametrlərin qorunduğu yoxlandı.
- Buraxılmış API-nin bərpa məktubu ayrıca sınaq hesabı üçün localhost üzərindən STARTTLS ilə alındı. Məktubdakı kod şifrəni dəyişdi (204), yeni şifrə ilə giriş açıldı (200), kodun təkrar istifadəsi rədd edildi (400).
- Gündəlik sessiya təmizlənməsi `Sessions__EnableCleanup=true` ilə aktivləşir. SQL testində müddəti 30 gün əvvəl bitmiş sessiya və ona bağlı token qeydləri silindi, aktiv sessiya işləməyə davam etdi. Təkrar təmizləmədə əlavə sətir silinmədi.
- 4 vahid və 19 SQL inteqrasiya testi keçdi. Edge-də 6 masaüstü və 6 telefon ölçülü brauzer ssenarisi keçdi. Telefon sınağında 390 × 844 piksel və toxunma emulyasiyası istifadə edildi.
- ODBC sqlcmd üçün yerləşdirmə əmrinə `-I` əlavə edildi. Paketdəki SQL skripti boş LocalDB bazasına iki dəfə tətbiq edildi və 18 miqrasiya qeydə alındı. Miqrasiyalar tətbiq olunmuş boş sınaq bazasının ehtiyat nüsxəsi ayrıca bazaya bərpa edildi və `DBCC CHECKDB` keçdi.
- `.artifacts/kms-pilot-20261127.tar.gz` paketinə API, Linux x64 PDF kitabxanaları, React yığımı, SQL skripti və iki pilot təlimatı daxildir. SHA-256 dəyəri `a631683fd794e7c14ca0ed3bb81fe082b532111512e5533a73758570d8d740a1`-dir.
- Pilot serveri ayrıldıqdan sonra domen, HTTPS və pilot SQL bağlantısı həmin mühitdə yoxlanmalıdır. Qurumun poçt xidməti üzrə göndərici sazlandıqdan sonra əməkdaşın həqiqi ünvanına çatdırılma və üç rol üzrə istifadəçi qəbulu keçiriləcək. Docker Compose alternativi bu kompüterdə Docker CLI olmadığı üçün işə salınmayıb.

## 24 noyabr 2026 — giriş ekranları

Giriş və «Şifrə təyin et» ekranlarında əsas və ikinci düymə arasına 12 piksel boşluq əlavə edildi.

## Sənədlər bölməsinin rollar üzrə yoxlanması

Edge-də katib protokolu yoxlamaya göndərdi, müdir səbəb yazıb düzəlişə qaytardı. Katib yeni versiyanı təqdim etdikdən sonra müdir onu təsdiqləyib arxivləşdirdi. Arxivdən endirilən hər iki versiyanın məzmunu əvvəl yüklənmiş faylla uyğun gəldi. Müdir kafedranın elmi fəaliyyət hesabatını «Hesabatlar» bölməsindən, müəllim isə şəxsi hesabatını «Sənədlər» bölməsindən PDF və Excel formatlarında endirdi.

Müəllim rolunun rəsmi sənədi qeydiyyata almaq, versiya faylını endirmək və kafedra arxivini açmaq cəhdlərinə API 403 qaytardı. Rəsmi sənədi yoxlamaya göndərmək səlahiyyəti katibə verilib. Sənədlər və hesabatlar üzrə seçilmiş 2 brauzer ssenarisi və LocalDB üzərində 2 inteqrasiya testi keçdi.

## Bildiriş alıcısının axtarışı və fərdi iş planının idarə edilməsi

Müdirin “Əməkdaş axtar” sahəsi boş olanda nəticələr göstərilmir. Adın başlanğıcı yazıldıqda sahənin altında uyğun əməkdaşlar görünür. Məsələn, “n” Nigar Hüseynovanı tapır. E-poçt üzrə axtarış üçün ünvanın başlanğıcını @ işarəsi ilə yazmaq olar. Siçanla və ya ox düymələri və Enter ilə seçim ediləndə siyahı bağlanır. Escape və sahədən kənara keçmək də siyahını bağlayır.

Açıq tədris ilində müəllim öz fərdi iş planını, müdir isə öz kafedrasından seçdiyi müəllimin planını yarada, dəyişə və silə bilir. Hər müəllim üçün ildə bir plan saxlanılır. Müdir qaralamaları da görə bilir. Göndərilmiş və təsdiqlənmiş planı dəyişmək üçün əvvəl “Qaralamaya qaytar” seçilir. Bu keçid tarixçəyə düşür. “Planı sil” ayrıca təsdiq istəyir və planı fəaliyyətləri və tarixçəsi ilə birlikdə silir. Köhnəlmiş versiya və bağlanmış il üzrə yazı rədd edilir.

Bu paketdə 4 vahid və 19 inteqrasiya testi keçdi. Edge-də 6 masaüstü və 6 telefon ölçülü brauzer ssenarisi keçdi. Real API ilə hər iki rolda planın yaradılması, dəyişdirilməsi, silinmə təsdiqi, təsdiqlənmiş planın yenidən açılması və icazə sərhədləri yoxlanıldı. Canlı demoda Playwright MCP ilə boş axtarış sahəsi, “n” üzrə Nigar Hüseynovanın göstərilməsi və klaviatura ilə alıcı seçimi də yoxlanıldı.

## Telefon ölçüsündə yekun sınaq

24 noyabr 2026-da `frontend` qovluğunda `KMS_BROWSER_LAYOUT=phone` ilə Playwright sınaqları təkrar icra edildi. Microsoft Edge-də 390 × 844 piksel və toxunma dəstəyi ilə telefon emulyasiyasında 6 ssenarinin hamısı keçdi. İcra müddəti 1,4 dəqiqə oldu.

Əvvəl uğursuz olan çıxış ssenarisi də keçdi. Sınaq indi “Çıxış” düyməsinə basdıqdan sonra giriş ekranının açılmasını gözləyir, səhifəni yeniləyir və istifadəçinin sessiyadan çıxmış qaldığını yoxlayır. Eyni icrada fərdi bildirişin çatması, daxili və kənar həmmüəllif seçimi, şəxsi PDF və Excel hesabatlarının endirilməsi və Excel-dən təkrar idxal yoxlanıldı.

## Fərdi bildirişlər və həmmüəllif axtarışı

Müdir Bildirişlər ekranında öz kafedrasının bir və ya bir neçə aktiv əməkdaşını adı və ya e-poçtu ilə seçir. “Bütün kafedra” göndərən istisna olmaqla həmin kafedranın aktiv hesablarını əhatə edir. Mesaj şəxsi qutuya yazılır. Açıq qutu 30 saniyədən bir yenilənir. Seçilmiş alıcılardan biri kafedraya aid deyilsə, mesaj heç kimə göndərilmir.

Yeni elmi iş, düzəliş və idxal formaları eyni həmmüəllif sahəsini istifadə edir. Yazılan ad kafedradakı profilə uyğundursa həmin profil seçilə bilir. Digər əməkdaşların adları və əvvəl saxlanmış kənar adlar da təklif edilir. Sərbəst yazılmış ad müəllim hesabı yaratmadan qeyddə saxlanılır. Daxili və kənar adlar hər iki hesabat formatına daxil edilir. Mövcud qeydlər yeni miqrasiyada boş kənar müəllif siyahısı alır.

## Müəllimin şəxsi elmi işlərinin ixracı və idxalı

Müəllim “Sənədlər” bölməsində öz daxil etdiyi işlərin PDF və Excel hesabatını endirir. Hesabat başlıq, müəlliflər, kateqoriya, tarix, nəşriyyat və təsviri əhatə edir. Müdirin kafedra hesabatı əvvəlki qaydada işləyir.

“Elmi fəaliyyət → Fayldan idxal et” Excel (.xlsx), Word (.docx) və mətnli PDF-dən sahələri oxuyur. Ən dəqiq nəticə üçün bir iş bir sətirdə, “Başlıq”, “Kateqoriya”, “Tarix”, “Nəşriyyat”, “Müəlliflər”, “Təsvir” başlıqları ilə yazılır. Word sənədində “Başlıq: …”, “Kateqoriya: …”, “Tarix: …” abzasları da tanınır. Sərbəst mətndə istifadəçi sətirləri seçib tamamlayır. Şəkil/skan PDF üçün əvvəlcə OCR lazımdır. Bir fayl üçün hədd 5 MB və 200 qeyddir.

Önbaxış bazaya yazmır. Müəllim seçilmiş işləri təsdiqləyəndə server onları sessiyadakı müəllimə bağlayır. Kafedrada dəqiq və unikal uyğunluq olan həmmüəllif adları əvvəlcədən seçilir. Eyni müəllimin başlıq, kateqoriya, tarix və nəşriyyatı uyğun olan qeydləri təkrar idxalda keçilir. Seçim bir tranzaksiyada saxlanılır.

## Müəllim və katibin iş panelləri

Əvvəl əsas səhifə göstəriciləri yalnız kafedra müdiri üçün yükləyirdi. Digər rollara şəxsi bildirişlər göstərilirdi. Müəllim panelində öz elmi fəaliyyətlərinin, fərdi iş planlarının və iştirakçı olduğu iclasların sayı, elmi fəaliyyət əlavə etmə keçidi və qeyd siyahıları göstərilir. Katib panelində öz kafedrasının aktiv sənədləri, arxiv sənədləri və iclasları, sənəd əlavə etmə keçidi və siyahılar var. Saylar rol üzrə icazəli siyahıların ümumi nəticəsindən götürülür. Panel hər siyahıdan üç qeyd göstərir. Məlumat olmayanda sıfır və uyğun izah görünür.

Müəllimin elmi fəaliyyət ekranı kateqoriya, müəllif, həmmüəllif, çıxış tarixi və tarix aralığı üzrə birgə filtrləməni dəstəkləyir. Sərhədlər daxildir. Müəllim öz daxil etdiyi qeydləri süzür. Təmizləmə bütün filtrləri sıfırlayır.

Edge-də 6 masaüstü və 6 telefon ölçülü ssenari keçdi. Real API ilə müəllimin yeddi qeydinin paneldə sayılması, beş filtrin birlikdə tətbiqi, tarix sərhədi, filtrlərin sıfırlanması, katibin üç göstəricisinin yüklənməsi yoxlanıldı. Canlı yerli demoda Playwright MCP ilə müəllim paneli və filtr sahələri açıldı.

## Müdirin əməkdaş yaratması və ilk giriş

Əməkdaşlar ekranına “Əlavə et” forması əlavə olundu. Ad, soyad, e-poçt və rol qəbul edilir. Server kafedranı müdir hesabından müəyyən edir. Müəllim hesabı ilə profilin əlaqəsi eyni tranzaksiyada saxlanılır. Katib üçün hesab yaradılır. Təkrar e-poçt, başqa kafedra ID-si, icazəsiz rol və icazəsiz istifadəçi üçün mənfi sınaqlar əlavə olundu.

Giriş ekranından yeni əməkdaş e-poçt kodu istəyib ilk şifrəsini təyin edə bilir. Eyni forma şifrə bərpasında istifadə olunur. Pilot SMTP çatdırılması real poçtla ayrıca yoxlanmalıdır.

4 vahid və 18 SQL inteqrasiya testi keçdi. Edge masaüstündə əməkdaş qeydiyyatı daxil olmaqla 5 ssenari, telefon ölçüsündə ilk şifrə forması da daxil olmaqla 6 ssenari keçdi. Şifrə formasının brauzer sınağında API cavabları simulyasiya edildi. Playwright MCP ilə işlək lokal demoda müdir hesabına giriş və əlavə etmə formasında hər iki rol yoxlanıldı. İstifadə qaydaları README-də, API müqaviləsində və pilot qəbul ssenarilərində yeniləndi.

Forma 6, Forma 3 və dekanlıq tapşırığı üçün iş yalnız nümunələr alındıqdan və istifadəçi başlamağı bildirdikdən sonra, layihənin sonunda görüləcək.

## Elmi fəaliyyət və əməkdaşlar

Tapşırıq ekranları və API marşrutları çıxarıldı. İclas iştirakçıları ayrıca iclas sorğusu ilə seçilir. Kafedra kataloqunda eyni nəşrin müəllifləri birləşir. Müdir bir neçə meyarla nəşrləri və əməkdaşları axtara bilər.

SQL Server LocalDB ilə 4 vahid və 18 inteqrasiya testi keçdi. Edge brauzerində 1360 × 920 və 390 × 844 ölçülərinin hər birində 5 ssenari keçdi. Sınaqlarda iki müəllimin kitabının bir sətirdə görünməsi, müəlliflərin və tarixlərin birlikdə süzülməsi, əməkdaş axtarışı, kafedralararası giriş məhdudiyyəti və elmi fəaliyyət hesabatlarının endirilməsi yoxlanıldı.

## Phase 6 yekun qəbul

Microsoft Edge-də 1360 × 920 masaüstü və 390 × 844 toxunma girişli telefon emulyasiyası üçün eyni qəbul ssenariləri işlədildi. Müdir, katib və müəllim sessiyaları ayrı brauzer kontekstlərində açıldı. Hər ölçü üçün canlı API ayrıca SQL Server LocalDB sınaq bazasından istifadə etdi.

| Rol | Hər iki ölçüdə yoxlanan iş axınları |
| --- | --- |
| Müdir | Kafedra göstəricilərini oxudu, sənədi düzəlişə qaytardı, təsdiqlədi və arxivləşdirdi. PDF və Excel hesabatlarını endirdi. Tapşırıq təyin etdi, elmi fəaliyyət qeydlərini oxudu, fərdi iş planını qaytardı və təkrar təqdimatdan sonra təsdiqlədi. İclasın iştirakçılarını, protokolu və qərarını yenilədi. |
| Katib | PDF yüklədi, sənədi yoxlamaya göndərdi və qaytarma səbəbinə əsasən yeni versiya təqdim etdi. İclas yaradıb gündəliyi və qərarı saxladı. Müdirin hesabatlarına və fərdi iş planlarına birbaşa keçidlə giriş məhdudiyyəti yoxlandı. |
| Müəllim | Bildirişi oxudu, şəxsi tapşırığı tamamladı, beş növ elmi fəaliyyət yaratdı və yenilədi. Tədris ili üçün fərdi iş planı hazırladı, düzəltdi və təkrar göndərdi. İclası iştirakçı siyahısına əlavə olunduqdan sonra oxudu. |

Ayrıca olaraq lokal istehsal yığımında hər ölçüdə müdir üçün 8, katib üçün 6, müəllim üçün 7 səhifə açıldı. Gözlənilən marşrut və başlıq, səhifə xətaları və üfüqi daşma yoxlandı. Telefon nəticələri Edge emulyasiyasına aiddir. Masaüstündə menyunun daraldılması və genişləndirilməsi, telefonda açılması və Escape ilə bağlanması da hər üç hesabda yoxlandı. Müdir 8, katib 4, müəllim 6 menyu keçidi gördü.

İstehsal yığımı uğurla tamamlandı. Telefon rejimində 5/5, masaüstündə 5/5 Playwright sınağı keçdi. İlk telefon sınağında çıxışdan dərhal sonra səhifənin yenilənməsi sorğunu yarımçıq kəsə bilirdi. Çıxış sorğusunda `keepalive` aktivləşdirildi və eyni ssenaridə səhifənin giriş ekranına qayıtdığı təsdiqləndi. [Təkrar icra qaydası](../README.md#react-tətbiqini-işə-salmaq)

## Phase 6 — kafedra iclaslarının ekranları

Microsoft Edge-də müdir və katib ayrı-ayrılıqda iclas yaratdı. Katib gündəliyi iki mövzu ilə saxladı. Müdirin köhnə versiyadan protokol yazmaq cəhdi rədd edildi. Cari versiyanı açdıqdan sonra müdir öz kafedrasından müəllimi iştirakçı seçdi, iştirak vəziyyətini və protokolu saxladı. Katib qərar əlavə etdi, müdir onu dəyişdi və müəllim son mətni oxudu.

Müəllim iştirakçı siyahısına əlavə edilməzdən əvvəl həmin iclası birbaşa ünvanla aça bilmədi. İştirakçı olduqdan sonra iclası oxudu, yaratma və redaktə əməliyyatları bağlı qaldı. Başqa kafedranın müəllimi iştirakçı seçimində görünmədi. Başqa kafedranın müdiri iclası nə siyahıda gördü, nə də birbaşa ünvanla aça bildi. [Brauzer ssenarisi](../frontend/tests/meeting-workflow.ts) · [İstifadə qaydası](../README.md#react-tətbiqini-işə-salmaq)

## Phase 6 — fərdi iş planı ekranları

Edge-də müəllim açıq tədris ili üçün qaralama yaratdı. Boş planı göndərmək düyməsi bağlı idi. Müəllim fəaliyyət və gözlənilən nəticəni saxlayıb planı göndərdi. Müdir səbəb göstərərək planı qaytardı. Müəllim səbəbi tarixçədə gördü, nəticəni dəyişib yenidən göndərdi. Müdir düzəldilmiş mətni oxuyub planı təsdiqlədi. Müəllim səhifəni yeniləyəndə təsdiqlənmiş plan yalnız oxumaq üçün açıldı.

Müdir birbaşa ünvanla müəllimin qaralamasını aça bilmədi. Katibə və başqa kafedranın müdirinə planın məzmunu göstərilmədi. Müəllimin ekranında təsdiq əməliyyatı görünmədi. [Brauzer ssenarisi](../frontend/tests/work-plan-workflow.ts)

## Phase 6 — elmi fəaliyyət ekranları

Edge brauzerində müəllim məqalə, konfrans, layihə, qrant və metodik vəsait yaratdı. Hər qeydin başlığını və tarixini dəyişdi, təşkilat, istinad və təsvir əlavə etdi. Kateqoriya filtrində yalnız seçilmiş növün qeydi göründü.

Müdir öz kafedrasının qeydlərini oxudu. Detalda müəllimin adı, yenilənmiş istinad və təsvir yoxlandı. Müdir yaratma və redaktə formalarını, müəllim isə həmkarının qeydini birbaşa keçidlə aça bilmədi. Başqa kafedranın müdiri qeyd ünvanından məlumat ala bilmədi. Katib üçün həm menyu keçidi, həm də birbaşa marşrut yoxlandı. [Brauzer ssenarisi](../frontend/tests/research-workflow.ts) · [İstifadə qaydası](../README.md#react-tətbiqini-işə-salmaq)

Eyni məqalə iki brauzer vərəqində açıldı. Birinci vərəqdə saxlanan dəyişiklik qorundu. İkinci vərəqdən köhnə versiya göndəriləndə API 409 qaytardı, daxil edilmiş mətn formada qaldı və müəllim keçiddən son versiyanı aça bildi.

Frontend-in istehsal yığımı uğurla tamamlandı. Edge-də 5 brauzer sınağının, backend-də 4 vahid və 18 inteqrasiya testinin hamısı keçdi.

## Phase 6 — tapşırıqların idarə edilməsi ekranları

Microsoft Edge-də müdir öz kafedrasından müəllimi seçdi, tapşırıq yaratdı və son tarixi təyin etdi. Yaradılan tapşırığın detalında icraçının e-poçtu və tarix seçilmiş dəyərlərlə tutuşduruldu. Müəllim tapşırığı şəxsi siyahısından açdı, icraya götürdü və qeydlə tamamladı. Müdir səhifəni yeniləyəndə yekun statusu və icra qeydini gördü.

Digər kafedranın hesabı icraçı seçimində görünmədi. Həmin kafedranın müdiri tapşırığın birbaşa ünvanından onu aça bilmədi. Müəllim eyni kafedrada başqasına verilmiş tapşırığı siyahıda görmədi və birbaşa keçidlə oxuya bilmədi. Müəllim üçün yeni tapşırıq forması da bağlı idi.

Frontend-in istehsal yığımı tamamlandı və 5 Playwright sınağının hamısı keçdi. Backend üzrə 4 vahid və 18 inteqrasiya testi keçdi. İcraçı siyahısı sessiyasız istifadəçi, müəllim, yerli və xarici kafedra müdiri ilə yoxlandı. [Brauzer ssenarisi](../frontend/tests/task-workflow.ts) · [İstifadə qaydası](../README.md#react-tətbiqini-işə-salmaq)

## Phase 6 — kafedra hesabatlarının endirilməsi

Microsoft Edge-də müdir öz kafedrasının tapşırıq və elmi fəaliyyət hesabatlarını PDF və Excel formatlarında endirdi. Brauzerin saxladığı dörd fayl açıldı. Kafedra adı, tapşırıq və fəaliyyət başlıqları, icraçı və müəllim sınaq qeydləri ilə tutuşduruldu. Hər Excel faylında bir məlumat sətri vardı. Digər kafedranın qeydləri ixraca düşmədi.

Sessiyasız istifadəçi giriş səhifəsinə yönəldildi. Müəllim və katib hesablarında menyu keçidi görünmədi və birbaşa `/reports` ünvanı giriş məhdudiyyətini göstərdi. Digər kafedranın müdiri birinci kafedranın ixrac ünvanına öz sessiyası ilə müraciət edəndə canlı API 404 qaytardı və ekran xətanı göstərdi.

TypeScript və Vite istehsal yığımı uğurla tamamlandı. Canlı HTTPS API və ayrıca SQL Server LocalDB bazası ilə işləyən brauzer dəstində 5 Playwright sınağının hamısı keçdi. [Hesabat sınağı](../frontend/tests/reports.spec.ts) · [İstifadə qaydası](../README.md#react-tətbiqini-işə-salmaq)

## Phase 6 — sənəd dövriyyəsi ekranları

Edge brauzerində katib etibarsız PDF üçün xəta mesajını gördü, sonra sənədi yükləyib yoxlamaya təqdim etdi. Müdir sənədi dashboarddan açdı və səbəb göstərərək qaytardı. Başqa vərəqdə açıq qalmış köhnə təqdimatı təsdiqləmək cəhdi 409 qaytardı və ekran cari statusu göstərdi. Katib səbəbi oxudu, ikinci PDF versiyasını yüklədi və onu yenidən təqdim etdi.

Müdir ikinci versiyanı təsdiqləyib arxivləşdirdi. Sənəd aktiv reyestrdən çıxdı. Hər iki PDF arxivdən ayrı-ayrılıqda endirildi və baytları yüklənmiş fayllarla tutuşduruldu. Digər kafedranın müdiri birbaşa keçidlə sənədi aça bilmədi. Müəllim hesabı üçün menyu və birbaşa reyestr marşrutu üzrə giriş məhdudiyyəti yoxlandı.

TypeScript və Vite istehsal yığımı uğurla tamamlandı. Microsoft Edge-də 4 Playwright sınağının hamısı keçdi. Sənəd ssenarisi canlı HTTPS API və ayrıca SQL Server LocalDB bazası ilə işlədildi. [Brauzer sınağı](../frontend/tests/documents.spec.ts) · [İstifadə qaydası](../README.md#react-tətbiqini-işə-salmaq)

## Phase 6 — giriş, şəxsi bildirişlər və müdirin iş paneli

React 19 və TypeScript tətbiqinin istehsal yığımı `npm run build` ilə uğurla tamamlandı. Microsoft Edge-də üç Playwright sınağı keçdi. Canlı ssenaridə Vite HTTPS üzərindən ASP.NET Core API-yə qoşuldu. Test ayrıca SQL Server LocalDB bazasında müdir və müəllim hesabları ilə aparıldı.

- Müdir daxil oldu və öz kafedrasının tapşırığını, yoxlamada olan sənədini və məqalə sayını gördü. Səhifə yenilənəndə sessiya bərpa edildi. Çıxışdan sonra müəllim daxil oldu, şəxsi bildirişini oxunmuş kimi işarələdi. Mobil ölçüdə üfüqi daşma müşahidə olunmadı. Müəllim üçün dashboard sorğusu göndərilmədi.
- İki oxuma sorğusuna test vasitəsilə 401 cavabı verildi. Tətbiq canlı backend ilə bir refresh sorğusu icra etdi və hər iki oxumanı tamamladı. 403 və şəbəkə xətası üçün mesaj, təkrar cəhd və sessiya cookie-si silindikdən sonra giriş səhifəsinə qayıdış yoxlandı.
- Komponent ssenarisində kafedra tapılmadıqda uyğun mesaj göstərildi. Bildirişi oxunmuş kimi işarələmək ilk cəhddə uğursuz olduqda bildiriş siyahıda qaldı və təkrar cəhd uğurlu oldu.

Backend üzrə 4 vahid və 18 inteqrasiya testinin hamısı keçdi. [İşə salma qaydası](../README.md#react-tətbiqini-işə-salmaq) · [Paketin qəbul meyarları](PHASE_6_FIRST_PACKAGE.md)

## Phase 5 — yekun inteqrasiya yoxlaması

İki kafedralı SQL Server LocalDB ssenarisində müəllim təyinat bildirişini oxunmuş kimi işarələdi və tapşırığı tamamladı. Müdirin dashboardunda aktiv tapşırıq sayı 1-dən 0-a, tamamlanmış tapşırıq sayı 0-dan 1-ə dəyişdi. Excel-də həmin tapşırığın statusu `Completed` oldu. Elmi fəaliyyət hesabatında və dashboardda eyni 1 məqalə və 1 qrant üzrə cəmi 2 qeyd göründü.

Katib tamamlanmış tapşırıqlar üzrə ixrac edilən PDF-i sənəd reyestrinə yüklədi və yoxlamaya göndərdi. Müdirin bildirişində və dashboardun gözləmə siyahısında eyni sənəd ID-si və versiyası göstərildi. Təsdiqdən sonra siyahı boşaldı. Katib təsdiq və arxiv bildirişlərini aldı. Arxivdən endirilən faylın baytları ixrac edilmiş PDF-lə eyni oldu. Digər kafedranın müdiri sənədi təsdiqləyə bilmədi və arxiv siyahısında həmin sənədi görmədi.

Mövcud hesabat inteqrasiya testi bu ssenari ilə genişləndirildi. Tam dəstdə 4 vahid və 18 inteqrasiya testinin hamısı keçdi, buraxılan test sayı 0 oldu. Build 0 xəbərdarlıq və 0 xəta ilə tamamlandı. EF modeli son miqrasiyaya uyğundur. [Birgə API ssenarisi](../backend/tests/KMS.IntegrationTests/SqlReportTests.cs) · [Phase 6 üçün ilk frontend iş paketi](PHASE_6_FIRST_PACKAGE.md)

## Phase 5 — tətbiqdaxili bildirişlər

SQL Server LocalDB sınağında ilk təyinat və təkrar təyinat bildirişlərində icraçı, tapşırıq ID-si və versiya yoxlandı. Eyni kafedranın digər müəllimi, müdir və başqa kafedranın istifadəçisi özgəsinin bildirişini oxunmuş kimi işarələyəndə 404 aldı. Sessiyasız siyahı və işarələmə sorğuları 401 qaytardı. Alıcının təkrar işarələməsi ilk oxunma vaxtını qorudu, oxunmamışlar siyahısının sayı sıfıra düşdü.

Sənədin ikinci və üçüncü versiyaları təqdim ediləndə müdir iki bildiriş aldı. Müəllif və təqdim edən ayrı hesablarda düzəlişə qaytarma, təsdiq və arxiv hadisələri müvafiq versiya ilə göründü. Paralel təsdiq və arxiv sorğuları hər alıcı üçün bir bildiriş yaratdı. Əlaqəsiz hesabların qutuları boş qaldı.

4 vahid və 18 inteqrasiya testinin hamısı keçdi. Build 0 xəta və 0 xəbərdarlıqla tamamlandı. EF modeli `InAppNotifications` miqrasiyasına uyğundur. [Tapşırıq və şəxsi qutu testi](../backend/tests/KMS.IntegrationTests/SqlTaskTests.cs) · [Sənəd bildirişləri testi](../backend/tests/KMS.IntegrationTests/SqlDocumentTests.cs)

## Phase 5 — dashboard statistikası

SQL Server LocalDB sınağında kafedranın 4 tapşırığından 2-si təyin edilmiş, 1-i icrada, 1-i tamamlanmış kimi sayıldı. Aktiv 3 tapşırıqdan 1-i gecikmişdi. Son tarixi həmin gün olan açıq tapşırıq və son tarixi keçmiş tamamlanmış tapşırıq gecikmə sayına düşmədi.

Beş sənəd statusundan yalnız təqdim edilmiş sənəd öz ID-si və versiyası ilə gözləmə siyahısında göründü. Müdir həmin versiyanı API vasitəsilə təsdiqlədikdən sonra siyahı boşaldı. Elmi fəaliyyət üzrə 2 məqalə və digər dörd kateqoriyanın hər birində 1 qeyd qaytarıldı. Başqa kafedranın məlumatları nəticəyə düşmədi. Boş kafedra, sessiyasız istifadəçi, müəllim, katib, başqa kafedranın müdiri və naməlum kafedra ID-si yoxlandı.

4 vahid və 18 inteqrasiya testinin hamısı keçdi. Build 0 xəta və 0 xəbərdarlıqla tamamlandı. EF modeli son miqrasiyaya uyğundur. [Dashboard inteqrasiya testi](../backend/tests/KMS.IntegrationTests/SqlDashboardTests.cs)

## Phase 5 — tapşırıq və elmi fəaliyyət hesabatları

İki kafedra üçün ayrıca tapşırıqlar və elmi fəaliyyət qeydləri yaradıldı. Müdirin endirdiyi hər iki növ PDF PdfPig ilə, Excel faylları ClosedXML ilə açıldı. Tapşırığın bütün ixrac sütunları və məqalənin adı, müəllifi, kateqoriyası, tarixi, təşkilatı və istinadı test məlumatları ilə tutuşduruldu. Əlavə qrant qeydi və Excel sətirlərinin sırası yoxlandı. Azərbaycan hərfləri və bərabərlik işarəsi ilə başlayan tapşırıq adı qorundu. Xarici kafedranın qeydləri ixraca düşmədi.

Hər iki format və hesabat üçün digər kafedranın müdirinə 404, katib və müəllimə 403, sessiyasız sorğuya 401 qaytarıldı. SQL Server LocalDB ilə 4 vahid və 17 inteqrasiya testi keçdi. Buraxılan test, build xətası və xəbərdarlıq sayı sıfırdır. EF modeli mövcud miqrasiyaya uyğundur. [İxrac testi](../backend/tests/KMS.IntegrationTests/SqlReportTests.cs)

## Phase 5 — təsdiqlənmiş sənədlərin arxivi

SQL Server LocalDB sınağında müdir üç versiyalı sənədi təsdiqdən sonra arxivə keçirdi. Paralel iki sorğudan biri 204, digəri 409 qaytardı. Sənəd aktiv siyahıdan çıxdı və katib onu arxiv siyahısında gördü. Hər üç PDF-in baytları, versiya məlumatları və əvvəlki qərar tarixçəsi tutuşduruldu. Arxiv hadisəsi təsdiqlənmiş üçüncü versiyaya və müdirin hesabına bağlandı.

Digər kafedranın arxiv siyahısı boş qaldı. Həmin kafedradan arxivləşdirmə, detal və fayl sorğuları 404 qaytardı. Katibin arxivləşdirmə cəhdi 403, köhnə versiya ilə arxivləşdirmə və arxivdəki sənədə yeni versiya əlavə etmək cəhdləri 409 qaytardı.

4 vahid və 16 inteqrasiya testinin hamısı keçdi. Build 0 xəta və 0 xəbərdarlıqla tamamlandı. EF modeli mövcud miqrasiyaya uyğundur. [Arxiv API müqaviləsi](API_CONTRACTS.md#sənəd-arxivi)

## Phase 5 — sənədin yoxlamaya təqdim edilməsi və təsdiqi

SQL Server LocalDB sınağında katib ikinci PDF versiyasını təqdim etdi. Müdir səbəb göstərib sənədi qaytardı. Katib üçüncü versiyanı yükləyib təqdim etdi və müdir həmin versiyanı təsdiqlədi. İki paralel təsdiqdən biri 204, digəri 409 qaytardı. Tarixçədə dörd əməliyyatın versiyası, icraçısı, ardıcıllığı və qaytarma səbəbi yoxlandı. Hər iki fayl öz versiya nömrəsi ilə ilkin baytlarına uyğun endirildi.

Xarici kafedranın katib və müdirinə müvafiq əməliyyatlar üçün 404, yerli kafedrada roluna uyğun olmayan əməliyyatlara 403 qaytarıldı. Köhnə versiyaya qərar vermək, düzəlişsiz təkrar təqdimat və yoxlamada olan yaxud təsdiqlənmiş sənədə fayl əlavə etmək 409 qaytardı. Boş qaytarma səbəbi 400 ilə rədd edildi.

Build 0 xəta və 0 xəbərdarlıqla tamamlandı. EF modeli `DocumentApprovalWorkflow` miqrasiyasına uyğundur. 4 vahid və 16 inteqrasiya testinin hamısı keçdi. [Sənəd üzrə inteqrasiya sınağı](../backend/tests/KMS.IntegrationTests/SqlDocumentTests.cs)

## Phase 5 — sənəd reyestri

SQL Server LocalDB testində katib sənədi qeydiyyata aldı, müdir yeni versiya əlavə etdi və hər iki faylı ilkin baytları ilə endirdi. Xarici kafedra siyahıda sıfır nəticə aldı. Həmin kafedranın detal, versiya əlavə etmə və endirmə sorğuları 404 qaytardı. Sessiyasız giriş və müəllim rolunun məhdudiyyətləri də yoxlandı.

Eyni versiya nömrəsi ilə paralel yazılardan biri 201, digəri 409 qaytardı. Bazada süni fayl yazma xətasından sonra cari nömrə 1 qaldı, ilkin fayl endirildi və növbəti yükləmə uğurla tamamlandı. Hər iki versiyanın müəllifi və vaxtı auditlə tutuşduruldu. Ölçü, PDF uzantısı, MIME tipi və imzası üçün mənfi testlər keçdi.

Build 0 xəta və 0 xəbərdarlıqla tamamlandı. EF modeli son miqrasiyaya uyğundur. 4 vahid və 16 inteqrasiya testi keçdi, buraxılan test sayı 0 oldu. [SQL inteqrasiya testi](../backend/tests/KMS.IntegrationTests/SqlDocumentTests.cs)

## Phase 4 — yekun yoxlama

SQL Server LocalDB üzərində müəllim açıq tədris ili üçün fərdi planına məqalə hazırlamağı daxil etdi və planı təqdim etdi. Müdir planı təsdiqlədi, müəllimi iclas iştirakçısı kimi qeyd etdi və planın gözlənilən nəticəsini qərar mətni kimi saxladı. Müəllim qərarı iclas API-si vasitəsilə oxudu.

Müdir həmin qərardan müəllimə tapşırıq yaratdı. Müəllim icraya başladı, məqaləni elmi fəaliyyət kimi qeyd etdi və tapşırığı tamamladı. Test tapşırığın qərar və icraçı ID-lərini, planla məqalədəki müəllim profilinin eyniliyini və tamamlanma tarixçəsini yoxladı. Məqalənin ID-si icraçının yazdığı tamamlanma qeydində saxlanıldı. Eyni fakültənin digər kafedra müdiri dörd qeydin hər birini ID ilə oxumağa çalışdıqda 404 aldı.

Tam yoxlamada 4 vahid və 15 inteqrasiya testi keçdi, buraxılan test sayı 0 oldu. Build 0 xəta və 0 xəbərdarlıqla tamamlandı. EF modeli son miqrasiyaya uyğundur. [Birgə ssenarinin test kodu](../backend/tests/KMS.IntegrationTests/SqlManagementWorkflowTests.cs)

## Phase 4 — elmi fəaliyyət

ScientificActivities miqrasiyası təcrid edilmiş SQL Server LocalDB bazalarına tətbiq edildi. Müəllim beş kateqoriyanın hər biri üçün qeyd yaratdı və öz məqaləsini yenilədi. Həmkarın və başqa kafedra müəlliminin dəyişiklik cəhdi 404 qaytardı. Müdir öz kafedrasının qeydlərini oxudu, başqa kafedranın qeydinə baxış 404, yazma cəhdi isə 403 qaytardı. Hesabla əlaqələndirilməmiş müəllim profili, saxta sahiblik sahəsi, naməlum kateqoriya və köhnəlmiş versiya üzrə mənfi ssenarilər yoxlandı.

İlk tam yoxlamada Swagger sxemində ad toqquşması aşkarlandı. Elmi fəaliyyətin giriş modelinə ayrıca ad verildikdən sonra build 0 xəta və 0 xəbərdarlıqla tamamlandı. Swagger yoxlaması daxil olmaqla 4 unit və 14 inteqrasiya testinin hamısı keçdi. EF modeli son miqrasiyaya uyğundur.

## Phase 4 — tapşırıqlar

DepartmentTasks miqrasiyası təcrid edilmiş SQL Server LocalDB bazalarına tətbiq edildi. EF modeli son miqrasiyaya uyğundur. Build 0 xəta və 0 xəbərdarlıqla bitdi. 4 unit və 13 inteqrasiya testi keçdi, buraxılan test olmadı.

Qərarla bağlı və ayrıca tapşırıq API vasitəsilə yaradıldı. Xarici kafedranın qərarına, icraçısına və tapşırığına giriş rədd edildi. İcraçı dəyişəndən sonra əvvəlki icraçı tapşırığı görə və tamamlaya bilmədi. Son tarix, status, gecikmə filtri, tarixçə və köhnəlmiş versiya yoxlandı. İki paralel tamamlanma sorğusundan biri 204, digəri 409 qaytardı.

## Phase 4 — kafedra iclasları

DepartmentMeetings miqrasiyası ayrıca SQL Server LocalDB bazasına tətbiq edildi. EF modeli son miqrasiyaya uyğundur. Build 0 xəta və 0 xəbərdarlıqla bitdi. 4 unit və 12 inteqrasiya testi keçdi, buraxılan test olmadı.

Müdir iclas yaratdı. Katib gündəliyi və protokolu yazdı, iştirak vəziyyətini və qərarı yenilədi. Məlumatlar iştirakçı hesabı ilə bazadan yenidən oxundu. Xarici kafedranın müdiri iclası görə və dəyişə bilmədi. Başqa kafedradan iştirakçı əlavə etmək 404, müəllimin protokola yazması 403, köhnə versiya ilə yazma 409 qaytardı. Siyahıdan çıxarılan iştirakçının girişinin bağlanması və audit yazılarının sayı təsdiqləndi.

## Phase 4 — fərdi iş planları

IndividualWorkPlans miqrasiyası ayrıca SQL Server LocalDB bazasında tətbiq edildi. Build 0 xəta və 0 xəbərdarlıqla bitdi. EF modeli son miqrasiyaya uyğundur. 4 unit və 11 inteqrasiya testi keçdi, buraxılan test olmadı.

Müəllim planı yaratdı, fəaliyyət əlavə edib göndərdi, müdirin rəyi ilə düzəliş etdi və yenidən göndərdi. Paralel iki təsdiqdən biri 204, digəri 409 qaytardı. Tarixçə, yekun nəticə, başqa müəllim və kafedra müdirinin giriş məhdudiyyətləri, köhnə versiya və təsdiqlənmiş planın dəyişiklikdən qorunması yoxlandı.

## Phase 2 yekunu

SqlAcademicWorkflowTests təcrid edilmiş SQL Server LocalDB bazasında miqrasiyaları tətbiq edib ilk administratoru yaratdı. Test bütün akademik qeydləri HTTPS test klienti ilə API-dən yaratdı. Universitet və fakültənin ID-ləri ilə kafedra, həmin kafedrada müəllim, fənn və qrup, universitetdə isə il və semestr yaradıldı. Bu nəticələrdən qurulan təyinat üç filtr ilə tapıldı. İl bağlandıqdan sonra silmə 409 qaytardı və eyni təyinat bütün əlaqələri ilə oxundu.

Yekun build 0 xəbərdarlıq və 0 xəta ilə bitdi. EF modeli son miqrasiyaya uyğundur. 4 unit və 10 inteqrasiya testi keçdi, buraxılan test olmadı. Bu yekunlaşdırma üçün əlavə miqrasiya tələb olunmur.

Layihə menecerinin qərarı ilə dərs yükü bölgüsü layihənin sonuna saxlanılıb.

## Phase 2 semestr təyinatları

SemesterTeachingAssignments miqrasiyası ayrıca SQL Server LocalDB bazasında tətbiq olundu. Build 0 xəta və 0 xəbərdarlıqla bitdi. EF modeli son miqrasiyaya uyğundur. 4 unit və 9 inteqrasiya testi keçdi, 0 test buraxıldı.

İki kafedra eyni qrup kodu ilə ayrı təyinat yaratdı. Başqa kafedranın fənni, müəllimi və ya qrupu ilə təyinat yaratmaq, başqa kafedranın təyinatını dəyişmək və silmək 404 qaytardı. Müəllim yalnız öz təyinatını gördü. Açıq dövrdə yeniləmə və silmə keçdi. Bitmiş ildə yaratma, il bağlandıqdan sonra isə yaratma, yeniləmə və silmə 409 qaytardı. Qorunan qeyd yenidən oxunaraq bütün dörd əlaqənin saxlandığı yoxlandı.

## Phase 2 fənn kataloqu

SubjectCatalog miqrasiyası ayrıca LocalDB bazasında tətbiq olundu. EF modeli miqrasiyaya uyğundur. Build 0 xəta və 0 xəbərdarlıqla bitdi. 4 unit və 8 inteqrasiya testi keçdi, 0 test buraxıldı.

İki kafedrada eyni fənn kodu yaradıldı, kafedradaxili təkrar kod 409 qaytardı. Müəllim öz kataloqunu oxudu, yazma cəhdi 403 qaytardı. Kənar kafedranın fənni üçün oxuma və dəyişiklik 404, filtr isə boş səhifə və total=0 qaytardı. Kod/ad axtarışı, status filtri, ikinci səhifə, kredit dəqiqliyi və təkrar passivləşdirmə yoxlandı. İlk testdə kredit yeniləməsinin saxlanmaması aşkar edildi. Yazma sorğularına AsTracking tətbiq ediləndən sonra kreditin yeni dəyəri və passiv status bazadan təkrar oxunaraq təsdiqləndi.

## Phase 2 tədris illəri və semestrlər

AcademicCalendar miqrasiyası ayrıca SQL Server LocalDB bazasına tətbiq olundu. Build 0 xəta və 0 xəbərdarlıqla tamamlandı. EF modeli son miqrasiyaya uyğundur. 4 unit və 7 inteqrasiya testinin hamısı keçdi.

SqlCalendarTests semestrin ID-sini başqa ilin yolu ilə oxuma və yeniləmə cəhdlərinin 404 qaytardığını yoxladı. Semestri ilin sərhədindən kənara çıxarmaq və ili mövcud semestri kənarda qoyacaq qədər qısaltmaq 400 qaytardı. Test saatı Bakı vaxtı ilə növbəti günə keçiriləndə əvvəlki ilin yazıları 409 qaytardı. Yeni ildə eyniadlı semestr yaradıldıqdan sonra əvvəlki ilin və semestrin məlumatları yenidən oxunub ilkin dəyərlərlə tutuşduruldu. Erkən bağlanmış il üçün də semestr yeniləməsi rədd edildi.

## Phase 2 müəllim profilləri

TeacherProfiles miqrasiyası test bazasında tətbiq edildi. Build 0 xəta və 0 xəbərdarlıqla bitdi. EF modelinin son miqrasiyaya uyğunluğu təsdiqləndi. 4 unit və 6 inteqrasiya testinin hamısı keçdi, 0 test buraxıldı.

SQL Server LocalDB üzərində iki kafedrada üç profil yaradıldı. Müəllimin yalnız öz profilini görməsi və telefonunu dəyişməsi, katibin kafedra sərhədi, müdirin oxuma hüququ, hesaba bağlama, təkrar email və hesab konfliktləri yoxlandı. Axtarış, sıralama, filtr və ikinci səhifə sınaqdan keçdi. Başqa kafedra üzrə filtr 0 nəticə qaytardı.

## Phase 1-in başlanğıcı

Phase 1-in ilk işlək iterasiyası tamamlandı. Solution, təşkilati model, Identity, migration, HTTPS API, rate limiting, logging, ProblemDetails, Swagger və health endpoint-ləri yaradıldı.

| Yoxlama | Nəticə |
|---|---|
| dotnet build | 0 xəta, 0 xəbərdarlıq |
| InitialFoundation → SQL Server LocalDB | Ayrı yoxlama bazasına tətbiq olundu |
| xUnit | 4 unit və 2 integration testi keçdi, 0 skipped |
| SQL auth ssenarisi | Migration, bootstrap, təkrar bootstrap-un rəddi, yanlış parol, uğurlu giriş, profil, rol geri alındıqdan sonra 403 və deaktiv hesab üçün 401 |
| HTTPS Kestrel | /health/live, /health/ready, /swagger/index.html və /swagger/v1/swagger.json üçün HTTP 200 |
| Docker Compose | Konfiqurasiya yaradıldı. Docker CLI bu mühitdə tapılmadı |
| Git | Yerli repository yaratmaq üçün icazə sorğusu rədd edildi |

İlk restore zamanı transitive Microsoft.OpenApi paketinə görə NU1903 alındı. Swashbuckle 10.3.1-ə yeniləndikdən sonra build xəbərdarlıqsız keçdi. İlk tam SQL testində bootstrap scope-unda izlənən istifadəçi login-dən sonra köhnəlmişdi. Rol dəyişikliyi yeni scope-a keçirildikdən sonra bütün testlər keçdi.

## Sessiya idarəetməsi

RefreshSessions miqrasiyası, atomik rotation, replay zamanı ailənin ləğvi, təhlükəsiz cookie, CSRF yoxlaması və logout tamamlandı. Son build 0 xəta və 0 xəbərdarlıqla bitdi. Tam test icrasında 4 unit və 3 integration testi keçdi, 0 test buraxıldı.

SQL Server LocalDB üzərində yeni test cookie atributlarını, CSRF başlığı olmayan sorğuları, dəyişməyən son tarixi, köhnə cookie-nin təkrar istifadəsini, iki paralel refresh sorğusunu, digər sessiyanın qorunmasını, təkrar logout-u və müddəti bitmiş sessiyanı yoxladı. İstifadəçi bazasına tətbiq üçün README-dəki migration əmri mövcuddur.

## Phase 1 yekunu

Parol dəyişdirmə, e-poçtla bərpa, əvvəlki sessiyaların ləğvi, əməkdaş hesabı və rol idarəsi, hesab auditi tamamlandı. Yekun build 0 xəta və 0 xəbərdarlıqla bitdi. EF modelinin son miqrasiyaya uyğunluğu təsdiqləndi. 4 unit və 4 integration testi keçdi, buraxılan test olmadı.

SQL sınağında həm adi dəyişiklikdən, həm də bərpadan sonra iki ayrı login-in access və refresh tokenləri 401 qaytardı. Uğursuz dəyişiklikdən sonra işlək sessiya qorundu. Köhnə parol və işlənmiş reset kodu rədd edildi, yeni parolla giriş uğurlu oldu. Test poçt qutusu vasitəsilə bərpa, SuperAdmin tərəfindən hesab yaradılması, rol dəyişməsi, icazəsiz idarəetmənin rəddi və audit qeydləri yoxlandı.

SMTP relay və Docker Compose ilə canlı yoxlamalar müvafiq mühit tələb edir. Phase 2 üçün ilk iş paketi və qəbul meyarları PROJECT_HANDOFF.md sənədindədir.

## Phase 2 — təşkilati struktur

Üç resursun API-si, kafedra üzrə məhdudlaşdırılmış oxuma və təşkilati dəyişikliklərin auditi tamamlandı. Build 0 xəta və 0 xəbərdarlıqla bitdi. EF modelinin son miqrasiyaya uyğunluğu təsdiqləndi. 4 unit və 5 inteqrasiya testi keçdi, buraxılan test olmadı.

SQL Server LocalDB sınağında iki ayrı kafedranın istifadəçiləri eyni fakültədə qonşu kafedranı görə bilmədi. Digər universitet və fakültə də ID üzrə 404 qaytardı. SuperAdmin üçün yaratma, ad dəyişdirmə, səhifələmə, unikal ad, yanlış valideyn, asılı qeydin silinməsinə məhdudiyyət və uğurlu silmə yoxlandı. Növbəti paket müəllim profilləridir.




