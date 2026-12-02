# Forma 3 üzrə ilkin mənbə yoxlaması

**30 noyabr 2026 yeniləməsi.** Aşağıdakı qeydlər əvvəlki araşdırmaya aiddir. İstifadəçinin son təqdim etdiyi Forma 2 və Forma 6 artıq müqayisə edilib. Cari Forma 3 üçün istifadəçidən rəsmi nümunə gözlənilir. [Mənbə sətirləri və nəticələr](WORKLOAD.md)

**Nəticə.** Forma 3-də bir müəllimin auditoriya saatlarından forma daxilindəki ümumi cəmə qədər əlaqə izlənir. Dekanlığın tapşırığı, Forma 6 və ayrıca təsdiqlənmiş yekun hesabat əlçatan olmadığından konkret fənn və qrup üzrə sənədlərarası fərq hələ müəyyən edilməyib.

## Mənbələr və müqayisənin sərhədi

| Mərhələ | Mövcud sübut | Açıq qalan əlaqə |
|---|---|---|
| Dekanlığın tədris tapşırığı | Mənbə faylı müəyyən edilməyib | Fənn, qrup, semestr, dərs növü və ilkin saatın sətri |
| Forma 6 | Mənbə faylı müəyyən edilməyib | Həmin fənn və qrup üçün tapşırıqdan daşınan və ya dəyişən saatlar |
| Forma 3 | Desktop və Downloads qovluqlarındakı Forma-3-A.xls. Hər iki nüsxədə Лист1!A8-də 2021/2022 tədris ili göstərilir | Лист1!A13:AN17 başlıqları və B20:C20 müəllim üzrə bölgünü göstərir. 20-ci sətirdə fənn və qrup identifikatoru yoxdur |
| Yekun hesabat | Forma daxilində cəm Лист1!AL151-də görünür. Ayrıca hesabat müəyyən edilməyib | AL151-in təsdiqlənmiş hesabata hansı göstərici kimi keçdiyi |

İki faylın SHA-256 izləri fərqlidir. Aşağıda istinad edilən 20-ci sətir dəyərləri və düsturları, AL69, AL116 və AL151 cəmləri hər iki nüsxədə eynidir. Bu yoxlama yalnız göstərilən xanalara aiddir. Son təsdiqli versiyanın hansı olduğu açıqdır.

## Forma daxilində saatların izi

Mənbə hər iki nüsxənin **Лист1** vərəqidir. Seçilmiş vahid 18-ci sətirdə başlayan ştat üzrə akademik yük bölməsində 20-ci sətirdəki müəllimdir. Sütunların mənası 13–16-cı sətirlərdə verilir.

| Göstərici | Payız | Yaz | Mənbə xanaları |
|---|---:|---:|---|
| Mühazirə | 210 | 30 | L20, O20 |
| Məşğələ | 45 | 15 | R20, U20 |
| Laboratoriya | 45 | 30 | X20, AA20 |
| Auditoriya cəmi | 300 | 75 | F20, I20. Hər semestrdə yuxarıdakı üç dərs növünün cəmi ilə fərq 0 saatdır |
| Əlavə DY | 114,7 | 11,3 | AH20, AI20 |
| Bİ, MD | — | 100 | AE20 yaz sütunudur |
| Semestr cəmi | 414,7 | 186,3 | AJ20, AK20 |

**375 auditoriya saatından 601 saata keçid.** F20 + I20 = 375. AJ20 + AK20 = AL20 = 601. Aradakı **226 saat** AH20 + AI20 + AE20 = 114,7 + 11,3 + 100 ilə tam izah olunur. Bu üç xana ədədi girişdir. Onların hansı ilkin sənəd sətrindən götürüldüyü həmin xanalardakı məlumatdan görünmür.

**Cəmdə yeri.** AL69-un düsturu `SUM(AL20:AL68)` olduğundan müəllimin 601 saatı 21 072 saatlıq bölmə cəminə daxildir. AL151-in düsturu `AL69+AL116+AL149` olub 35 600,3 saat qaytarır. Beləliklə, 601 saatın forma daxilində cəmə daxil olması təsdiqlənir. 16-cı sətirdə ayrıca «İllik yük» başlığı olan AN sütununun AN20 xanası boşdur.

## Mənbə ilə cavablandırılacaq suallar

1. **Fənn və qrup.** Лист1!L20-dəki 210 payız mühazirə saatını hansı fənn və qruplar təşkil edir? Onlardan biri üçün dekanlıq tapşırığının və Forma 6-nın faylını, vərəqini və uyğun sətrini göstərin. Bu əlaqə təqdim olunanda tək qrupun payını ayırmaq mümkün olacaq.
2. **Əlavə saatların əsası.** Лист1!AH20, AI20 və AE20-dəki 114,7, 11,3 və 100 saat hansı sənəd və ya bölgü sətirlərinə əsaslanır? Bunların hansı hissəsi seçiləcək qrupa, hansı hissəsi bütöv müəllim yükünə aiddir?
3. **Yekun göstərici.** Лист1!AL20-də 601 görünür, AN20 boşdur. Təsdiqlənmiş hesabatda bu müəllim üçün hansı göstərici istifadə edilir? Müəllim sətri ilə yanaşı AL151-dəki 35 600,3 saatın qarşılaşdırılacağı yekun sətri də təqdim edin.
4. **Versiya və dövr.** Лист1!A8-də 2021/2022, AF5 və AI5-də fərqli il mətnləri görünür, A7-də kafedra adı üçün yer saxlanılıb. Bu fayllardan hansı nəzərdə tutulan kafedra və dövr üçün təsdiqlənmiş Forma 3-dür?
