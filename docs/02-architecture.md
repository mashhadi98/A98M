# 02 — معماری فنی و قراردادها

## ساختار Solution
```text
a98m.sln
src/
  A98M.Domain/                # Entity, ValueObject, DomainRule
  A98M.Application/           # CQRS / UseCases, interfaces, validators, DTOs
  A98M.Infrastructure/        # EF Core, Identity, storage, caching, Markdown, integration
  A98M.Web/                   # ASP.NET Core MVC 10: Areas/Admin, Controllers, Views, wwwroot
    Areas/Admin/Controllers/
    Areas/Admin/Views/
    Controllers/
    Views/Shared/
    Views/Home/
    Views/Blog/
    Views/Projects/
    Views/Resume/
    Views/Contact/
    wwwroot/css/  wwwroot/js/  wwwroot/uploads/
tests/
  A98M.Domain.Tests/
  A98M.Application.Tests/
  A98M.Integration.Tests/
```

## قواعد وابستگی
- Domain هیچ وابستگی به EF Core، MVC یا Infrastructure ندارد.
- Application فقط Domain و قراردادهای انتزاعی را می‌شناسد؛ CQRS با handlerهای شفاف، Validator و Result برای خطاها.
- Infrastructure مسئول EF Core SQL Server، Identity، فایل WebP، NLog integration، cache implementation است.
- Web مسئول Razor View، Localization، Model Binding، Anti-Forgery و کنترلرهای MVC برای صفحات و API در **یک Host واحد** است. هر ماژول پوشه و ثبت DI مشخص در لایه‌های مرتبط دارد.
- الگوی Repository فقط جایی که ارزش دارد؛ از EF Core DbContext به‌عنوان Unit of Work استفاده شود و abstraction اضافی تحمیل نشود.

## مسیرهای اصلی
```text
/fa                         /en
/fa/blog                    /en/blog
/fa/blog/{slug}             /en/blog/{slug}
/fa/blog/category/{slug}    /en/blog/category/{slug}
/fa/blog/tag/{slug}         /en/blog/tag/{slug}
/fa/projects                /en/projects
/fa/projects/{slug}         /en/projects/{slug}
/fa/resume                  /en/resume
/fa/contact                 /en/contact
/Admin/...                  # Area محافظت‌شده؛ مسیر دقیق با route convention یکدست
/api/integrations/n8n/articles
/api/integrations/n8n/articles/{id}/cover
```
- Route language route constraint فقط `fa|en`؛ canonical URLs منحصربه‌فرد؛ برای Slugهای قدیمی 301، موارد tombstone شده 410.
- Language switch: اگر رکورد واقعی counterpart تعریف نشده، homepage زبان مقصد؛ از تطابق صرف slug یا ترجمه ماشینی استفاده نشود.

## جریان مقاله n8n — قرارداد نهایی
1. `POST /api/integrations/n8n/articles` با HTTPS و header `X-Api-Key`؛ payload حداقل `externalArticleId` (UUID پایدار)، `language`، `title`، `summary`، `contentMarkdown` و `slug` یا تولید slug توسط سرور؛ دسته و SEO در صورت ارسال قابل اعمال؛ ایجاد Draft.
2. پاسخ `201` (جدید) یا `200` (همان external ID قبلی): `{id, url}`. `url` مسیر **آتی عمومی** است و تا زمان Publish عمومی نیست؛ پاسخ هرگز به معنی Published نیست.
3. `POST /api/integrations/n8n/articles/{id}/cover` با JSON شامل `fileName`, `contentType`, `base64Data`, `altText`؛ اعتبارسنجی حد، decode، signature، پردازش WebP، ثبت مستقل از محتوای قبلی؛ Retry ایمن.
4. در Admin جدول وضعیت تکمیل Content/Metadata/Cover مشخص؛ Publish فقط اگر الزام‌های معتبر تکمیل‌اند.
5. n8n لینک مقاله را برای تهیه/ارسال LinkedIn استفاده می‌کند، اما باید خارج از سایت زمان عمومی‌شدن URL را رعایت کند؛ در سایت هیچ Callback، Polling، وضعیت LinkedIn یا Retry LinkedIn پیاده‌سازی نشود.
- خطاها `400` validation، `401` API Key، `404` article not found، `409` conflict (external UUID با payload متعارض)، `413` payload too large، `415` unsupported media و `500` بدون افشای stack trace.
- externalArticleId ایندکس Unique دارد؛ در درخواست هم‌زمان، constraint و کنترل DbUpdateException مانع Duplicate می‌شوند.
- مرحله عکس با repeated upload باید رفتار مشخص idempotent/replace با پاک‌سازی فایل قدیمی پس از Commit داشته باشد؛ از خالی شدن Draft در خطا جلوگیری شود.

## pipeline و مسائل Cross-Cutting
- HTTPS/HSTS در محیط production، Static Files، Security Headers، Exception Handler، status code pages، route localization، antiforgery، authorization، input validation، rate limit فرم تماس و API.
- Cookies تنها برای Area Admin؛ API Key auth scheme مجزا، بدون دسترسی به صفحات Admin یا سایر endpoints.
- کش عمومی با `IMemoryCache` و کلیدهای شامل زبان، نوع Query، صفحه، جست‌وجو، فیلتر و مرتب‌سازی کار می‌کند. پس از Commit، نسخهٔ گروه‌های وابسته افزایش می‌یابد و برنامه همهٔ ترکیب‌های وابستهٔ موجود در کش را فوراً از SQL Server بازخوانی می‌کند. `ContentCache:DefaultTtl` زمان انقضا را تعیین می‌کند. داده خصوصی و شمارندهٔ بازدید از این کش عبور نمی‌کنند.
- SSR و progressive enhancement: HTML معنادار حتی بدون JS؛ رفتار غیرهم‌زمان صرفاً تکمیلی.
- شمارنده بازدید با update اتمیک SQL پس از درخواست معتبر به مقاله Published، بدون کَش و بدون ادعای شمارش کاربر یکتا.
- تبدیل Markdown→HTML با whitelist sanitization؛ خروجی TOC و heading slug هم‌زمان و پایدار؛ محتوای HTML خام دلخواه کاربر غیرمجاز/پاک‌سازی.

## قرارداد مرورگر
- Theme: `light|dark|system` در sessionStorage؛ اگر مقدار ذخیره نیست system. SSR از flash شدید پیش از apply جلوگیری کند.
- Language: URL نه storage؛ UI متناسب RTL/LTR؛ `lang` در document و scoped fonts.
- `IntersectionObserver` reveal یک‌باره در هر Load؛ `prefers-reduced-motion` و no-JS fallback.
- Terminal staged در هر ورود Home، محتوا در HTML اولیه در دسترس crawler/assistive tech؛ پرهیز از CLS و صفحه خالی قبل از animation.
