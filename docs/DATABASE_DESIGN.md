# Verilənlər bazası

`InAppNotifications` miqrasiyası şəxsi qutular üçün `Notifications` cədvəlini yaradır. Alıcı, resurs, hadisə növü və versiya birlikdə unikaldır. Təyinat və ya sənəd qərarı onun bildirişləri ilə eyni tranzaksiyada saxlanılır. Miqrasiya tətbiq ediləndən sonra baş verən hadisələr üçün bildiriş yaradılır.

`DocumentApprovalWorkflow` miqrasiyası `DocumentReviewEvents` cədvəlini əlavə edir. Hər təqdimat və qərar xarici açarla konkret `(DocumentId, Version)` cütünə və əməliyyatı aparan hesaba bağlanır. Status dəyişikliyi və tarixçə qeydi bir tranzaksiyada saxlanılır. Mövcud sənədlər əvvəlki status və faylları ilə işləməyə davam edir.

`DocumentRegistry` miqrasiyası `Documents` və `DocumentVersions` cədvəllərini yaradır. Versiyanın birləşik açarı sənəd ID-si və versiya nömrəsidir. PDF məzmunu SQL Server-də `varbinary(max)` kimi saxlanılır. Siyahı və detal sorğuları fayl məzmununu cavaba daxil etmir. Versiya sayı şərtli SQL yeniləməsi ilə artırılır. Bu dəyişiklik, yeni versiyanın məzmunu və `OrganizationAudit` qeydi eyni tranzaksiyaya daxildir.

EF Core 10 Code First və SQL Server istifadə olunur. InitialFoundation migration və model snapshot KMS.Infrastructure/Migrations daxilindədir. API avtomatik migration tətbiq etmir. Yeniləmə əmri README-dədir.

| Cədvəl | Açar və məhdudiyyət |
|---|---|
| University | GUID PK, unikal Name |
| ScientificActivities | GUID PK, TeacherId FK (Restrict), beş kateqoriya üzrə CHECK, Title, ActivityDate, seçimli Organization, Reference və Description, paralel dəyişikliklər üçün Version. TeacherId və ActivityDate üzrə indeks |
| TaskItems | GUID PK, DepartmentId və AssigneeId məcburi FK, DecisionId nullable FK, StartsOn, DueOn, Priority, Status, Version. FK-lərdə silinmə məhdudlaşdırılıb |
| TaskHistory | TaskId, planlaşdırılmış son tarix, həmin andakı icraçı və status, əməliyyatı edən hesab, UTC vaxtı və qeyd. TaskId + Version unikaldır |
| Meetings | GUID PK, DepartmentId FK, Title, UTC StartsAt, Minutes və paralel yazıları yoxlayan Version. Kafedra və tarix üzrə indeks |
| MeetingAgenda | MeetingId FK, Position və Topic. Sıra göndərilən gündəliyə uyğun saxlanılır |
| MeetingParticipants | MeetingId və AccountId üzrə unikal cüt, hesab üçün məhdudlaşdırıcı FK, Attendance |
| MeetingDecisions | GUID PK, MeetingId FK, qərar mətni |
| IndividualWorkPlans | GUID PK, TeacherId və AcademicYearId üzrə unikal cüt, məhdudlaşdırıcı FK-lər, Status, Version |
| WorkPlanActivities | PlanId FK, sıralama, fəaliyyət kateqoriyası, təsvir, planlaşdırılan və faktiki nəticə |
| WorkPlanHistory | PlanId FK, plan daxilində unikal versiya, status, icraçının ID-si, UTC vaxtı və seçimli rəy |
| StudentGroups | GUID PK, DepartmentId FK, kafedrada unikal Code |
| TeachingAssignments | GUID PK, məcburi SemesterId, SubjectId, TeacherId və GroupId FK-ləri. Dörd sütunun kombinasiyası unikaldır. Bütün valideynlərdə silinmə məhdudlaşdırılıb |
| Subjects | GUID PK, DepartmentId FK (Restrict), kafedrada unikal Code, Name, Credits decimal(9,2) və qeyri-mənfilik yoxlaması, nullable Description, IsActive, Version rowversion. DepartmentId və Name üzrə indeks |
| AcademicYears | GUID PK, UniversityId FK, universitet daxilində unikal Name, StartsOn və EndsOn SQL date, ClosedAt nullable datetimeoffset |
| Semesters | GUID PK, məcburi AcademicYearId FK, il daxilində unikal Name, StartsOn və EndsOn SQL date |
| OrganizationAudit | bigint PK, ActorId, ResourceId, ResourceType, Action, UTC At. ResourceId və At üzrə indeks. Silinmiş resursların tarixçəsi saxlanılır |
| Faculty | GUID PK, UniversityId FK, universitet daxilində unikal Name |
| Department | GUID PK, FacultyId FK, fakültə daxilində unikal Name |
| Teachers | GUID PK, məcburi DepartmentId, nullable unikal ApplicationUserId, kafedra üzrə unikal Email, kafedra və soyad/ad indeksi. Status üçün CHECK, UpdatedAt üçün concurrency yoxlaması |
| AspNetUsers | GUID PK, optional DepartmentId FK, unikal normalized email və username, IsActive, Identity password hash və concurrency/security stamp |
| AspNetRoles, AspNetUserRoles | Rol və istifadəçi üzvlüyü |
| AspNetRoleClaims | Rolun permission claim-ləri |
| AccountAudits | bigint PK, AccountId, optional ActorId, Action, UTC At. AccountId və At üzrə indeks. Tarixçə hesabın həyat dövründən asılı deyil |
| RefreshSessions | GUID PK, UserId FK, login vaxtındakı SecurityStamp, mütləq ExpiresAt və optional RevokedAt |
| RefreshCredentials | SHA-256 hex hash PK, SessionId FK, optional UsedAt. İstifadə tarixi təkrar təqdim olunan tokeni tanımağa imkan verir |
| AspNetUserClaims, AspNetUserLogins, AspNetUserTokens | Standart Identity sxeminin digər cədvəlləri |

Təşkilati FK-lərdə silinmə məhdudlaşdırılıb. Qlobal administratorun DepartmentId sahəsi boş ola bilər. TeacherProfiles miqrasiyası ayrıca Teachers cədvəli yaradır. Hesab silinərsə profilin ApplicationUserId sahəsi boşalır. Müəllimin bir neçə kafedrada fəaliyyəti üçün sonradan tarixli üzvlük cədvəli əlavə edilə bilər.

AcademicCalendar miqrasiyası hər iki tarix intervalına CHECK və valideyn əlaqələrinə məhdudlaşdırıcı FK əlavə edir. Semestrin il daxilində qalması API yazma tranzaksiyasında yoxlanır. Gələcək tədris təyinatının ili seçilən semestrin AcademicYearId dəyərindən müəyyən edilə bilər. Sistem hadisələrinin vaxtı UTC saxlanılır.
