# Biznes qaydaları

- Yeni tapşırıq yaradıldıqda və icraçı dəyişdikdə bildiriş təyin edilmiş icraçıya çatır. Təkcə son tarixin və ya icra statusunun dəyişməsi təyinat bildirişi yaratmır.
- Sənəd təqdim ediləndə həmin kafedranın aktiv müdirlərinə bildiriş göndərilir. Təsdiq, düzəlişə qaytarma və arxivləşdirmə zamanı həmin kafedrada aktiv olan sənəd müəllifi və müvafiq versiyanı təqdim edən hesab məlumatlandırılır. Müəllif və təqdim edən eyni hesabdırsa, bir bildiriş yaranır.

- Dashboard göstəriciləri kafedra müdirinin öz kafedrasına aiddir. Gecikmiş tapşırıq aktiv tapşırıqların alt çoxluğudur. Son tarixi bu gün olan tapşırıq vaxtındadır. Sənəd təsdiqlənən və ya düzəlişə qaytarılan kimi gözləmə siyahısından çıxır. Elmi fəaliyyətin hər qeydi müəllimin kafedrasında öz kateqoriyasında bir dəfə sayılır.

- Kafedra üzrə tapşırıq və elmi fəaliyyət hesabatlarını kafedra müdiri endirir. Tapşırıqlar tapşırığın kafedrasına, elmi fəaliyyətlər müəllim profilinin kafedrasına görə seçilir. PDF və Excel eyni sütun və sıralama qaydalarından istifadə edir.

- Kafedra müdiri yalnız öz kafedrasının təsdiqlənmiş sənədini arxivləşdirir. Arxiv yekun statusdur. Müdir və katib arxivdə bütün PDF versiyalarını, təsdiq qərarını və arxivə köçürülmə tarixçəsini oxuya bilir.

- Katib öz kafedrasının qaralama sənədinin cari versiyasını yoxlamaya göndərir. Həmin kafedranın müdiri təqdim olunan versiyanı təsdiqləyir və ya səbəb göstərərək düzəlişə qaytarır. Yenidən təqdimat üçün düzəldilmiş fayl ayrıca versiya kimi yüklənir. Təsdiqlənmiş sənədin versiyaları və qərar tarixçəsi oxuna bilir.

- Kafedra katibi və müdiri öz kafedrasının sənədini qaralama kimi qeydiyyata alır və versiyalarını endirə bilir. Fayl dəyişikliyi növbəti nömrə ilə ayrıca saxlanılır. Hər versiya ilkin müəllif və məzmun məlumatını qoruyur.

- Müəllim elmi fəaliyyəti öz kafedrasında hesabına bağlı profil adından qeyd edir və yalnız həmin profilin qeydlərini yeniləyir. Kafedra müdiri öz kafedrasındakı müəllimlərin qeydlərini oxuya bilir. Siyahı, nəticə sayı və ID üzrə baxış eyni səlahiyyət sərhədindən istifadə edir.

- Tapşırığın mənbə qərarı və aktiv icraçı hesabı tapşırıqla eyni kafedraya aid olmalıdır. Kafedra və qərar əlaqəsi yaradılarkən müəyyən edilir. Bir qərardan bir neçə tapşırıq yarana bilər.
- Müdir və katib öz kafedrasında, SuperAdmin bütün kafedralarda tapşırıq yaradır, icraçını, son tarixi və icra vəziyyətini dəyişir. Digər əməkdaş yalnız özünə təyin edilmiş tapşırığı oxuyur və statusunu yeniləyir. Yenidən təyinatdan sonra əvvəlki icraçının bu hüququ başa çatır.
- Son tarix Bakı vaxtı ilə bitdikdə açıq tapşırıq gecikmiş görünür. Tamamlanmış tapşırıq yalnız oxunur. Status qeydləri, icraçı və tarix dəyişiklikləri tarixçədə saxlanılır.

- SuperAdmin bütün kafedraların iclaslarını, müdir və katib öz kafedralarının iclaslarını idarə edir. Digər istifadəçi yalnız öz kafedrasında iştirakçı siyahısına daxil edildiyi iclası görə bilir. Siyahıdan çıxarıldıqda giriş də bağlanır.
- İclasın kafedrası yaradılarkən müəyyənləşir. İştirakçılar həmin kafedranın hesablarından seçilir. Protokol və qərarların redaktəsi üçün iclasın cari versiyası tələb olunur.

- Hər müəllimin öz universitetinin tədris ili üçün bir fərdi iş planı ola bilər. Müəllim öz planını, müdir isə öz kafedrasının müəllimi üçün plan yarada bilər. Hər iki rol Draft və ReturnedForRevision statuslarında fəaliyyətləri dəyişə və planı silə bilir. Boş plan göndərilə bilməz.
- Yalnız həmin kafedranın müdiri Submitted planını Approved və ya ReturnedForRevision statusuna keçirə bilər. Qaytarma səbəbi məcburidir. Öz planını təsdiqləmək və ya özünə qaytarmaq qadağandır. Açıq ildə müəllim və ya müdir Submitted və ya Approved planını ayrıca əməliyyatla Draft vəziyyətinə qaytara bilər. Təsdiq üçün dəyişdirilmiş plan yenidən göndərilir.
- Plan saxlandıqca hər dəyişiklik versiyalaşdırılır və status, vaxt, icraçı və varsa müdirin rəyi tarixçədə saxlanılır. Plan silindikdə fəaliyyətləri və tarixçəsi də silinir. Bağlanmış və bitmiş illərdə plan yalnız oxunur.

- Təyinatın aktiv fənni, aktiv müəllim profili və qrupu bir kafedraya məxsus olmalıdır. Semestr həmin kafedranın universitetinə aid olmalıdır. Eyni qrup kodu müxtəlif kafedralarda işlənə bilər.
- Müdir və katib öz kafedralarının, SuperAdmin bütün kafedraların təyinatlarını idarə edir. Müəllim öz hesabına bağlanmış profilin təyinatlarını oxuyur. Siyahı və nəticə sayı eyni sərhədi qoruyur.
- Bağlanmış il, bitmiş il və ya bitmiş semestr üzrə təyinatlar oxuna bilir. Yaratma, yeniləmə və ləğv bu dövrlərdə 409 qaytarır.

- Fənn kodu kafedra daxilində unikaldır. Ayrı kafedralar eyni koddan istifadə edə bilər. Kataloq yazısının kafedrası yaradılarkən müəyyən olunur.
- SuperAdmin bütün kataloqu idarə edir. Kafedra müdiri və katib öz kafedralarının fənlərini yarada, yeniləyə və passivləşdirə bilər. Digər hesablar təyin edildikləri kafedranın kataloqunu oxuya bilər.

- Tədris ili universitetə, semestr isə bir tədris ilinə aiddir. Başlanğıc və son tarixlər intervala daxildir. Semestr tamamilə valideyn ilin daxilində qalmalıdır. İl və ya semestrin valideyni yaradıldıqdan sonra sabitdir.
- İlin son günü Bakı vaxtı ilə başa çatdıqda bütün il və onun semestrləri yalnız oxunur. SuperAdmin açıq ili daha tez bağlaya bilər. Hələ açıq olan ildə başa çatmış semestrin də redaktəsi məhdudlaşdırılır. Keçmiş illər siyahılarda qalır.

- SuperAdmin bütün müəllim profillərini idarə edir. Kafedra müdiri öz kafedrasındakı profilləri oxuyur. Katib həmin kafedrada profil yaradır və inzibati məlumatları yeniləyir.
- Müəllim yalnız eyni kafedrada öz hesabına bağlanmış profili görür və telefonunu dəyişə bilir. Hesab bağlantısı, kafedra və iş statusu şəxsi əlaqə məlumatlarının yenilənməsinə daxil deyil.
- Profilin email-i həmin kafedrada unikaldır. Profilin yaradılması, statusu və email-inin dəyişməsi Identity hesabının giriş məlumatlarını dəyişmir.

- İlk administrator yalnız boş istifadəçi bazasında yaradıla bilər. Hesab, rol və permission eyni tranzaksiyada yazılır.
- Hər login ayrıca yeddi günlük sessiya yaradır. Rotation ilkin son tarixi saxlayır. İşlənmiş refresh token təkrar təqdim edildikdə həmin sessiyadakı bütün tokenlər qüvvədən düşür.
- Logout cari cookie-nin sessiyasını bağlayır. Digər cihazlarda ayrıca login ilə açılmış sessiyalar davam edir. Hesab deaktivdirsə, kilidlidirsə və ya security stamp dəyişibsə, refresh rədd edilir.
- Identity parolun hash-ini saxlayır. Minimum uzunluq 12 simvoldur. Beş uğursuz parol cəhdi hesabı müvəqqəti kilidləyir. Login üçün IP üzrə dəqiqədə 10 sorğu limiti var.
- Şəxsi profilin ID-si doğrulanmış hesabdan götürülür. Aktivlik, kilid, security stamp və cari rol hüquqları serverdə yoxlanılır.
- Parolu yalnız hesab sahibi cari parolunu və ya e-poçtuna çatdırılmış bərpa kodunu təqdim etməklə dəyişir. Uğurlu dəyişiklik və bərpa bütün cihazlarda əvvəlki sessiyaları bağlayır. Uğursuz cəhd tranzaksiyanı geri qaytarır.
- SuperAdmin DepartmentHead, DepartmentSecretary və Teacher rollarını mövcud kafedraya bağlı hesaba verə bilər. Bu rollar hazırda şəxsi profil hüququ daşıyır. SuperAdmin hesabları həmin inzibati endpoint-lər vasitəsilə dəyişdirilə bilməz.
- SuperAdmin bütün təşkilati strukturu görür və dəyişir. Digər hesablar yalnız təyin edildikləri kafedranı, onun fakültəsini və universitetini görə bilirlər. Kafedra təyinatı boş olan adi hesab boş siyahı alır. Filtrləmə və nəticə sayı bu sərhəd daxilində hesablanır.
- Universitet adı sistem üzrə, fakültə və kafedra adları öz valideynləri daxilində unikaldır. Adın kənar boşluqları təmizlənir. Asılı fakültə, kafedra və ya əməkdaş hesabı mövcud olduqda valideyn silinmir.
- İş planı və sənəd təsdiqləri gələcəkdə status keçidi, icraçı və UTC tarixi ilə saxlanmalıdır. Hüquqi elektron imza ayrıca inteqrasiya tələb edir.
- Dərs yükü hesablamalarının başlanması üçün dekanlıq tapşırığı, Forma 6, Forma 3, normativlər və təsdiqlənmiş nümunə nəticə tələb olunur.
