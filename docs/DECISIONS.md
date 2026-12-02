# Texniki qərarlar

| Qərar | Səbəb |
|---|---|
| Elmi fəaliyyəti müəllim profilinə bağlamaq | Qeydin sahibini hesab–profil əlaqəsindən, müdirin oxuma sərhədini müəllimin kafedrasından müəyyən etmək |
| Tapşırıqda seçimli DecisionId və hər versiyada icraçı/son tarix | Ayrıca rəhbər tapşırığını və iclas qərarından yaranan tapşırığı eyni axında izləmək, yenidən təyinatın tarixçəsini saxlamaq |
| İclas üzrə ortaq versiya və qərar üçün sabit ID | Paralel redaktədə köhnə versiyanı aşkar etmək və qərarın mətninə düzəliş ediləndə ona verilən istinadları qorumaq |
| Fərdi iş planına qərar verərkən cari versiya tələb edilir | Köhnə məzmun üzrə təsdiqi və paralel sorğuların iki qərar yazmasını önləmək |
| Qrup kafedraya aid ayrıca kataloq qeydidir | Təyinatda sabit qrup ID-si saxlamaq və eyni kodu fərqli kafedralarda işlətmək |
| Təyinat üçün tədris ili SemesterId üzərindən müəyyən edilir | Təyinatda bir-birinə uyğun gəlməyən il və semestr cütü saxlanmasının qarşısını almaq |
| Kafedraya aid fənn kataloqu və ayrıca semestr təyinatı | Eyni fənnin növbəti semestrlərdə istifadəsi üçün sabit identifikator saxlamaq |
| Fənnin passivləşdirilməsi | İstifadədən çıxarılan fənnin ID-sini və kodunu gələcək tarixi istinadlar üçün qorumaq |
| Təqvim universitet səviyyəsindədir | Eyni universitetin kafedraları il və semestr identifikatorlarını paylaşır |
| DateOnly və Bakı təqvim günü, bağlanma anı UTC | Son günü tam istifadə etmək və serverin saat qurşağından asılılığı aradan qaldırmaq |
| Açıq şəkildə bağlanma və son tarix üzrə avtomatik qoruma | Tarixçəni saxlamaq, növbəti ilin yaradılmasının əvvəlki ili dəyişməsinin qarşısını almaq |
| Profil və hesab arasında könüllü, açıq şəkildə təyin olunan əlaqə | Hesabı olmayan müəllimi qeydiyyata almaq və profil email-inə əsaslanan avtomatik sahiblikdən yayınmaq |
| Müəllim profilinin tarixçəsi üçün Inactive statusu | Əmək münasibətinin bitməsini qeyd etmək və gələcək tədris təyinatlarının profil əlaqəsini qorumaq |
| Strukturun yenilənməsi ad dəyişikliyi ilə məhdudlaşır | Fakültənin və ya kafedranın köçürülməsi əməkdaşların məlumat dairəsini dəyişir və ayrıca biznes qərarı tələb edir |
| Görünməyən təşkilati qeyd üçün 404 | Birbaşa ID sorğusu başqa kafedradakı qeydin mövcudluğunu açıqlamır |
| Modular Monolith və dörd backend qatı | Bir kafedra üçün vahid deployment, sonradan funksional sahələr üzrə genişlənmə |
| .NET və EF Core 10, SQL Server | Layihənin LTS xəttinə və Code First tələbinə uyğunluq |
| EF DbContext və Identity manager-lərindən birbaşa istifadə | Dəyişiklik izləməsi, tranzaksiya və parol idarəsini təkrarlayan abstraksiyaları azaltmaq |
| Identity role claim əsasında permission | Hüquqları cədvəl və policy səviyyəsində idarə etmək |
| Qısa JWT və hər qorunan sorğuda hesab yoxlaması | Hesabın deaktiv edilməsinin və hüquq dəyişikliklərinin dərhal qüvvəyə minməsi |
| İlk auth iterasiyasında login və me | Token rotation, reuse detection, logout və cookie/CSRF müdafiəsini növbəti vahid dəyişiklikdə sınaqdan keçirmək |
| Sabit 7 günlük müddət və hər giriş üçün sessiya ailəsi | Rotation sessiyanı müddətsiz uzatmır, logout və replay həmin cihazın girişini ləğv edir |
| SameSite=Strict və xüsusi CSRF başlığı | Eyni origin-də işləyən frontend üçün cookie əsaslı yazma əməliyyatlarını brauzerin origin/preflight qaydası ilə qorumaq |
| Development SQL seçimi kimi LocalDB və ya Compose | Windows-da sadə yoxlama və konteynerli development imkanı |
| 15 dəqiqəlik Identity reset token və security stamp | Parol yenilənəndə əvvəlki kodları və JWT-ləri etibarsız etmək |
| 128 sorğulu prosesdaxili email növbəsi | Ünvanın sistemdə olmasını HTTP cavabından gizlətmək və SMTP gözləməsini API-dən ayırmaq. Proses yenidən başladıqda gözləyən sorğular itə bilər |
| Parol dəyişməsi, sessiya ləğvi və audit üçün vahid tranzaksiya | Uğursuz dəyişiklikdə işlək sessiyaları qorumaq, uğurlu dəyişiklikdə hesab tarixçəsini saxlamaq |
| Şablonlar təqdim olunana qədər dərs yükü konseptual qalır | Akademik nəticəyə təsir edən çevrilmələri real sənədlərlə təsdiqləmək |
