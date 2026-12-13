# 03 — طراحی دیتابیس SQL Server و ایندکس‌ها

> نام‌ها پیشنهادی‌اند؛ رفتارها و قیود قطعی‌اند. از EF Core Migrations و Fluent Configuration استفاده شود. DateTimeOffset یا UTC DateTime با convention صریح.

## جدول‌های محتوا
| Entity/Table | فیلدهای کلیدی | قواعد |
|---|---|---|
| `Articles` | Id, ExternalArticleId?, Language, Title, Slug, Summary, ContentMarkdown, CategoryId?, CoverImageId?, Status, PublishedAtUtc?, CreatedAtUtc, UpdatedAtUtc, ViewCount, IsExternalImport | `Status=Draft/Published/Unpublished`؛ ExternalArticleId فقط n8n و Unique filtered index؛ شمارنده atomic؛ Category برای Published اجباری |
| `ArticleCompletion` | ArticleId, ContentComplete, MetadataComplete, CoverComplete, LastCheckedAtUtc | برای n8n؛ derived یا ذخیره‌شده سازگار با data؛ **Publish Guard** |
| `ArticleCategories` | Id, Language, Name, Slug, SeoTitle?, SeoDescription?, OgImageId? | Unique(Language, Slug)؛ ساختار تخت |
| `ArticleTags` | Id, Language, Name, Slug, SeoTitle?, SeoDescription? | Unique(Language, Slug) |
| `ArticleTagLinks` | ArticleId, TagId | PK مرکب؛ Language article و tag باید یکسان باشند |
| `ArticleSlugRedirects` | Id, Language, OldPath, ArticleId, CreatedAtUtc | Unique(OldPath)؛ مستقیم به Canonical آخر، بدون chain |
| `DeletedUrlTombstones` | Id, Path, DeletedAtUtc, EntityType | Unique(Path)؛ 410 برای حذف قطعی |
| `Projects` | Id, Language, Title, Slug, Summary, CategoryLabel?, MarkdownBody, Role, CoverImageId, DemoUrl?, GithubUrl?, SortOrder, CreatedAtUtc, UpdatedAtUtc | انتشار فوری با کاور و Alt معتبر. Slug در هر زبان یکتا است و ترتیب فهرست مستقل از ترتیب پروژه‌های شاخص است. |
| `ProjectTechnologies` | ProjectId, TechnologyId | چندبه‌چند؛ حداکثر سه روی کارت، بیشتر در جزئیات |
| `Technologies` | Id, Name, NormalizedName | نام بدون وابستگی زبان در صورت نیاز، مرتب‌سازی |
| `FeaturedProjects` | Id, Language, ProjectId, Position | دقیقاً حداکثر سه انتخاب؛ یکتا (Language,Position)؛ Project.Language یکسان |
| `WorkExperiences` | Id, Language, Company, Title, StartMonth, EndMonth?, Summary, MarkdownDetails?, SortOrder, AnchorKey | ماه‌ها بر اساس تقویم زبان ثبت می‌شوند و مقدار SQL روز اول ماه است. Home دو سابقه و Resume همهٔ سوابق را به ترتیب ماه شروع می‌خوانند. AnchorKey از شناسهٔ سابقه ساخته می‌شود. |
| `ExperienceTechnologies` | ExperienceId, TechnologyId | سه مورد روی Home |
| `HomepageContents` | Id, Culture, SectionKey, FieldsJson?, UpdatedAtUtc | هشت SectionKey معتبر و یکتا برای هر زبان؛ دادهٔ هر بخش با مدل نوع‌دار اعتبارسنجی می‌شود |
| `HomepageExpertiseCards` | Id, Culture, Title, Summary, Icon, TagsJson, LinkUrl?, SortOrder | تا چهار کارت با ترتیب یکتا در هر زبان؛ URL اختیاری |
| `HomepageServiceCards` | Id, Culture, Title, Summary, Icon, SortOrder | تا چهار کارت با ترتیب یکتا در هر زبان |
| `HomepageStats` | Id, Culture, Label, Value, SortOrder | تا سه شاخص با ترتیب یکتا در هر زبان |
| `StaticPageSeo` | Id, Language, PageKey, Title, Description, OgImageId?, NoIndex? | Unique(Language,PageKey)، شامل Home/Blog/Projects/Resume/Contact |
| `ContactSettings` | Id, GithubUrl?, LinkedInUrl?, TelegramUrl?, Email? | یک رکورد global، مستقل از زبان؛ خالی = عدم نمایش |
| `ContactMessages` | Id, FullName, Email, Phone?, Subject, Message, Language, IsRead, CreatedAtUtc | جست‌وجو، read/unread، حذف؛ پیام‌ها HTML خام نیستند |
| `MediaAssets` | Id, RelativePath, ContentType, Width, Height, AltFa?, AltEn?, SourceEntityType, CreatedAtUtc | **فقط جدول متادیتای فایل، نه Media Library در UI**؛ parent-owned؛ variants و atomic cleanup |
| `Identity*` | جداول ASP.NET Core Identity | یک حساب ادمین Seed امن، بدون Registration عمومی |
| `Hangfire.*` | جدول‌های Hangfire SQL Storage | در همان DB با Schema جدا یا مرزبندی مناسب |

## طراحی حذف و تغییر Slug
- تغییر Slug Article: در Transaction ثبت OldPath→ArticleId؛ update Article.Slug؛ invalidate cache، sitemap و canonical؛ redirect همیشه مستقیم به آدرس **آخر**.
- Slug حذف‌شده قابل تصاحب توسط رکورد دیگری نباشد مگر با تصمیم صریح؛ collision با Redirects/Tombstones کنترل شود.
- حذف قطعی Article: حذف رابطه tags/media و محتوا؛ درج Tombstone برای path فعلی **و همه مسیرهای قدیمی**؛ return 410، عدم حضور در archive/sitemap/search.
- Unpublish مقاله: محتوای DB باقی، URL عمومی باید پاسخ غیرموفق مناسب بدهد؛ **410 مخصوص حذف قطعی است، نه Unpublish**.
- فایل orphan: staged write → DB transaction → نهایی‌سازی/cleanup قابل جبران؛ فایل قبلی را پیش از موفقیت تعویض حذف نکنید.

## ایندکس‌ها و قیود پیشنهادی
```text
UX_Articles_Language_Slug              UNIQUE(Language, Slug)
UX_Articles_ExternalArticleId           UNIQUE WHERE ExternalArticleId IS NOT NULL
IX_Articles_Language_Status_PublishedAt (Language, Status, PublishedAtUtc DESC)
IX_Articles_Language_Status_ViewCount   (Language, Status, ViewCount DESC)
UX_Categories_Language_Slug             UNIQUE(Language, Slug)
UX_Tags_Language_Slug                   UNIQUE(Language, Slug)
UX_Projects_Language_Slug               UNIQUE(Language, Slug)
IX_Projects_Language_SortOrder          (Language, SortOrder, Id)
UX_Featured_Language_Position           UNIQUE(Language, Position)
IX_Messages_IsRead_CreatedAt            (IsRead, CreatedAtUtc DESC)
UX_Redirects_OldPath                    UNIQUE(OldPath)
UX_Tombstones_Path                      UNIQUE(Path)
UX_StaticPageSeo_Language_PageKey       UNIQUE(Language, PageKey)
```

## Rules of integrity
- همه Content Keyهای زبان‌دار `fa|en`؛ URLهای مربوط به locale متفاوت هرگز بی‌حساب وصل نشوند.
- نمایش فقط Published روی سایت؛ مقاله n8n حتی با Cover کامل Draft می‌ماند تا تأیید ادمین.
- `ViewCount` بزرگ‌تر/مساوی صفر و concurrency-safe.
- SQL UTC؛ فارسی/انگلیسی فقط در Presentation تبدیل تقویم دارند.
- اسناد شخصی رزومه **در DB به‌طور خودکار ingest نمی‌شوند**؛ اطلاعات نمایشی پس از تأیید محرمانگی seed شود.

## Tasks
- [ ] T-DB-01: طراحی Entity/EF Config، محدودیت طول و نوع ستون، Indexها و Fluent relationships.
- [ ] T-DB-02: اولین Migration و Seed Admin از Secret (نه رمز ثابت commit‌شده).
- [ ] T-DB-03: تست Integration برای URL Collision و Unique externalArticleId با Race.
- [ ] T-DB-04: Transaction و Tombstone/Redirect؛ پوشش حذف و Slug chain.
- [ ] T-DB-05: Seed هشت Section و محتواهای اولیه مستقل هر زبان.
- [ ] T-DB-06: Backup/Restore و آزمون rollback migration روی محیط آزمایش.
