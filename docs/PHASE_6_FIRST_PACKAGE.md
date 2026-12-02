# Phase 6-nın ilk frontend iş paketi — giriş, sessiya və şəxsi başlanğıc səhifəsi

**Tətbiq.** Giriş forması `/login`, rol üzrə iş paneli `/`, şəxsi bildirişlər `/notifications` ünvanındadır. Kod `frontend/src/` daxilindədir. Token səhifənin yaddaşında saxlanılır. Brauzer sessiyanı HTTPS cookie ilə bərpa edir. Uğurlu çıxışda şəxsi sorğu keşi təmizlənir. [Lokal quraşdırma](../README.md#react-tətbiqini-işə-salmaq)

**İstifadəçi nəticəsi.** İstifadəçi Azərbaycan dilində giriş formasından öz hesabına daxil olur, rolunu və oxunmamış bildirişlərini görür, səhifəni yenilədikdə sessiyasına qayıdır və sistemdən çıxır. Kafedra müdiri həmin səhifədə öz kafedrasının canlı dashboard göstəricilərini də görür.

## İcra ardıcıllığı

1. Repozitoriyanın `frontend/` qovluğunda React 19, TypeScript və Vite tətbiqini qurmaq. Marşrutlar üçün React Router, server məlumatları üçün TanStack Query, giriş forması üçün React Hook Form və Zod istifadə etmək. Ortaq səhifə quruluşunu Tailwind CSS ilə hazırlamaq. Lokal HTTPS ünvanında `/api` sorğularını backend-ə yönəltmək.
2. `/login` və qorunan başlanğıc marşrutunu hazırlamaq. Giriş forması `POST /api/v1/auth/login` sorğusuna `email` və `password` göndərir. Cavabdakı `accessToken` yaddaşda saxlanılır. Şəxsi sorğulara Bearer başlığı əlavə olunur. `GET /api/v1/auth/me` cavabından istifadəçi adı və rollar oxunur.
3. Səhifə yenilənəndə sessiyanı `POST /api/v1/auth/refresh` ilə bərpa etmək. Brauzer HttpOnly cookie-ni göndərir. Refresh və logout sorğularında `X-KMS-CSRF: 1` başlığı tələb olunur. Paralel 401 cavablarını bir refresh sorğusunda birləşdirmək və uğurlu cavabdan sonra ilkin oxuma sorğularını bir dəfə təkrarlamaq. `POST /api/v1/auth/logout` uğurla tamamlandıqda sessiyanı və şəxsi sorğu keşini təmizləmək.
4. Bütün hesablar üçün `GET /api/v1/notifications?unreadOnly=true` ilə şəxsi siyahını göstərmək. `PUT /api/v1/notifications/{id}/read` uğurlu olduqda siyahını yeniləmək. Müdir rolunda `GET /api/v1/departments` ilə görünən kafedranın ID-sini götürüb `GET /api/v1/departments/{departmentId}/dashboard` çağırmaq. Kafedra tapılmadıqda bunu ayrıca göstərmək.

## Qəbul sınaqları

Paket tamamlanıb. Edge brauzerində iş paneli, giriş və bildiriş axınları üçün üç Playwright sınağı keçdi. Canlı API ssenarisi ayrıca LocalDB bazasında işləyir. Xəta və boş məlumat vəziyyətlərini təkrarlamaq üçün ayrıca idarə olunan brauzer cavabları istifadə edilir. [Ətraflı nəticələr](PROGRESS.md)

| Ssenari | Gözlənilən nəticə |
| --- | --- |
| Müdir və müəllim ayrı-ayrılıqda daxil olur | Hər biri öz istifadəçi adını və bildirişlərini görür. Müdirin panelində tapşırıq sayları, gözləyən sənədlər və elmi fəaliyyət göstəriciləri API cavabına uyğundur. Müəllim üçün dashboard sorğusu göndərilmir. |
| Müəllim bildirişi oxuyur və səhifəni yeniləyir | Bildiriş oxunmamış siyahıdan çıxır. Sessiya cookie ilə bərpa olunur. |
| İki sorğu zamanı access token-in müddəti bitir | Bir refresh icra edilir. Uğurlu rotasiyadan sonra hər iki oxuma tamamlanır. Sessiya bitibsə istifadəçi giriş səhifəsinə yönəlir. |
| İstifadəçi çıxıb başqa hesabla daxil olur | Əvvəlki istifadəçinin məlumatları ekranda və sorğu keşində görünmür. |
| Səhv parol, boş siyahı, 403 və şəbəkə xətası | Hər vəziyyətin öz mesajı göstərilir. Şəbəkə xətasında yenidən cəhd etmək mümkündür. |

**Təhvil.** Frontend build-i, komponent sınaqları və lokal HTTPS backend ilə brauzerdə giriş, yeniləmə, bildirişi oxuma və çıxış ssenarisi işlədilməlidir. README-yə işə salma əmrləri, tələb olunan mühit parametrləri və sınaq nəticələri əlavə edilməlidir. Sənəd redaktoru və hesabat endirmə ekranları sonrakı paketlərə aiddir.
