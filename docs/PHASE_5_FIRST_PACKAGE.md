# Phase 5-in ilk iş paketi — kafedra sənədlərinin qeydiyyatı və versiyaları

**Vəziyyət.** Paket tamamlanıb. Katib və müdir öz kafedrasının sənədini qeydiyyata alır, yeni versiya əlavə edir və hər versiyanı ayrıca endirir. Saxlanma üçün SQL Server seçilib. Daxili açar sənəd ID-si və versiya nömrəsidir, ölçü faylın baytlarından götürülür. Təsdiqə göndərmə, geri qaytarma və arxivləşdirmə sonrakı iş paketinə aiddir. [İşlək API müqaviləsi](API_CONTRACTS.md#kafedra-sənədləri) · [Qəbul testinin nəticələri](PROGRESS.md)

## Təklif olunan API və məlumat modeli

| Əməliyyat | Nəticə |
| --- | --- |
| `POST /api/v1/documents` | Başlıq, kateqoriya və ilk faylı qəbul edir. Sənədi `Draft` vəziyyətində yaradır və birinci versiyanı qaytarır. |
| `GET /api/v1/documents` | İcazəli kafedranın sənədlərini kateqoriya filtri, sabit sıralama və səhifələmə ilə qaytarır. |
| `GET /api/v1/documents/{id}` | Sənədin müəllifini, yaradılma tarixini və mövcud versiyaları göstərir. |
| `POST /api/v1/documents/{id}/versions` | Gözlənilən cari versiyanı yoxlayır, yeni faylı və növbəti versiyanın metadatasını saxlayır. |
| `GET /api/v1/documents/{id}/versions/{number}/file` | İcazəni yoxlayıb seçilmiş versiyanın faylını qaytarır. |

Təklif olunan `Document` qeydi kafedranı, müəllif hesabını, kateqoriyanı, başlığı, statusu və yaradılma vaxtını saxlayır. `DocumentVersion` sənədə bağlıdır. Hər versiya üçün sıra nömrəsi, fayl adı, ölçü, fayl tipi, daxili yaddaş açarı, yükləyən hesab və vaxt saxlanılır. Sənəd daxilində versiya nömrəsi unikaldır. Server müəllifi və kafedranı cari hesabdan müəyyən edir.

## İcra və qəbul meyarları

1. EF miqrasiyasını, saxlanma xidmətini və API-ləri hazırlamaq. Faylları serverin yaratdığı adlarla veb kökdən kənarda saxlamaq. İlkin format kimi PDF təklif olunur. Ölçü həddi konfiqurasiyadan gəlir. Yükləmə zamanı ölçü, uzantı, məzmun tipi və fayl imzası yoxlanılır.
2. Katib və müdir öz kafedrasında sənəd və versiya yarada, siyahıya baxa və faylı endirə bilir. İki kafedra ilə testdə başqa kafedranın sənədi siyahıya və ümumi saya düşməməli, ID və ya versiya ilə sorğu 404 qaytarmalıdır. Sessiyasız sorğu üçün 401, müəllim rolunun bu reyestrə sorğusu üçün 403 gözlənilir. Müəllimə ayrıca sənəd paylaşılması sonrakı hüquq qaydasıdır.
3. Qəbul testində katib iki fərqli məzmun yükləyir. Müdir hər versiyanı öz nömrəsi ilə endirir və aldığı baytlar müvafiq ilkin faylla eyni olur. Hər iki yazının müəllifi və vaxtı auditdə yoxlanılır.
4. Eyni cari versiya ilə paralel yükləmələrdən biri uğur qazanmalı, digəri 409 qaytarmalıdır. Fayl yazılması və ya verilənlər bazasında saxlama uğursuz olduqda əvvəlki versiya oxunmalı, yarımçıq versiya görünməməli və müvəqqəti fayl təmizlənməlidir.
5. Ölçü həddini aşan və tipi uyğunsuz olan fayllar üçün mənfi testlər əlavə etmək. SQL Server inteqrasiya testlərini, əvvəlki test dəstini və EF model uyğunluğu yoxlamasını işlətmək. API müqavilələrinə hüquqları, cavab kodlarını və yükləmə nümunəsini əlavə etmək.
