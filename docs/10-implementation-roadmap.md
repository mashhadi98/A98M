# 10 — Roadmap اجرایی با اولویت‌ها و وابستگی‌ها

> اولویت: P0 ضروری برای انتشار، P1 تکمیل نسخه توافق‌شده، P2 بهینه‌سازی تکمیلی. تصمیم‌های محصول «فاز بعدی» تلقی نمی‌شوند مگر در بخش صریح خارج از محدوده.

| فاز | هدف | تسک‌های محوری | وابستگی | خروجی و Gate |
|---|---|---|---|---|
| 0 — آماده‌سازی | Verify assets/hosting | PDFs، لوگوی اصلی AM، امکانات Plesk/.NET 10/SQL، route map، نمونه محتوا | بدون وابستگی | محیط و دارایی‌ها قابل استفاده، مسیرهای چاپ و دانلود رزومه ثبت شوند |
| 1 — Foundation | Modular Monolith، SQL، Identity، MVC و کش | اسکلت T-BE-01..05، Migration اولیهٔ Identity، سرویس‌های فنی، T-OPS-01..02 | بررسی محیط محلی | Migration جداول Identity، ورود مدیر، مسیرهای دو زبان و endpointهای سلامت کار می‌کنند |
| 2 — Content Core | مدل محتوا، CRUD/Markdown/Media | T-BE-07..16، T-BE-20..22، T-DB-01/03/04، T-AD-01..08 | فاز 1 | جداول و CRUD محتوا، آپلود واقعی و اتصال Queryهای عمومی به کش |
| 3 — Public UI | UI/Pages/Theme | T-FE-01..08، T-BE-06,09,10,12,13,16 | فاز 2 + PDF | هر دو locale و هشت Home section، Blog/Projects/Resume/Contact قابل مشاهده |
| 4 — Admin Content | صفحه‌های مدیریت | T-AD-09..18، T-BE-15,17..19، T-DB-05 | فاز 2+3 | AdminLTE tabs/forms/Settings/Contact Messages و Preview پس از Save |
| 5 — n8n Integration | create draft + cover | T-BE-23..28، T-BE-26, T-QA-02 | فاز 2 | UUID idempotent، JSON Base64، Draft guard، `id,url` |
| 6 — SEO/Performance | SEO/Web Vitals/Cache | T-SEO-01..09، T-PERF-01..06، T-BE-29..33 | فاز 3..5 | Sitemap/301/410/Hreflang/SEO/CWV/cache clear تست‌شده |
| 7 — Security/QA | hardening/automation tests | T-OPS-04..09، T-QA-01..06 | همه فازها | آزمون تعامل و مسیرها/صحت امنیت پایه/WCAG target |
| 8 — Deployment | Windows Plesk | T-OPS-03,05,06، smoke checks | فاز 7 | Release deploy, backup, logs, HTTPS, restore runbook |

## تسک‌های اجرایی به صورت Sprint-style

### Sprint A — اسکلت و مسیرها [P0]
- [ ] A01: ایجاد solution/layers/DI/settings environment و README توسعه.
- [ ] A02: SQL Server/EF Core migrations/Identity admin و Area route protections.
- [ ] A03: مسیر و فرهنگ FA/EN با نمای پایه. Header/Footer/Theme در فاز UI ساخته می‌شوند.
- [ ] A04: مجموعه تست Routing/Auth/Migration/Redirect.

### Sprint B — CMS و رسانه [P0]
- [x] B01: مدیریت Article/Category/Tag با AdminLTE و Milkdown، آپلود و رندر Markdown سمت سرور، انتشار فوری و زمان‌دار، خروج از انتشار و حذف، SEO مقاله و آرشیوهای بلاگ.
- [x] B02: Project CRUD/manual sort/featured، Experience CRUD و Homepage per-language data.
  - [x] تحویل اول B02: مدیریت Case Studies، ترتیب عمومی و شاخص هر زبان، صفحات عمومی و SEO پروژه‌ها.
  - [x] تحویل دوم B02: مدیریت سوابق شغلی، دو سابقهٔ اخیر در Career Journey و رزومهٔ پایهٔ هر زبان با Anchor پایدار.
  - [x] تحویل سوم B02: مدل و Query کش‌شدهٔ هشت بخش صفحهٔ اصلی برای هر زبان، با پروژه‌های شاخص، مقاله‌های اخیر و سوابق شغلی.
- [x] B03: آپلود امن و پیش‌نمایش تصویر Hero برای هر زبان، Alt و Caption، نمایش واکنش‌گرای WebP و پاک‌سازی فایل‌ها همراه با بررسی آپلودهای بلاگ و پروژه.
- [x] B04: تست ابطال کش و استقلال زبان‌ها، ریدایرکت مستقیم 301 پس از دو تغییر پیاپی Slug و پاسخ 410 پس از حذف. آرشیو و Sitemap دیگر URL محتوای حذف‌شده را ندارند.

### Sprint C — Public Pages [P0]
- [x] C01: صفحهٔ اصلی فارسی و انگلیسی با هشت بخش، Hero ترمینالی، حالت‌های خالی و بنر تماس. فرم فعال تماس در C04 تحویل می‌شود.
- [x] C02: آرشیو و جزئیات بلاگ هر دو زبان، جست‌وجو، فیلتر و صفحه‌بندی، فهرست مطالب، بلوک کد، اشتراک‌گذاری و نوار پیشرفت مطالعه.
- [x] C03: فهرست و جزئیات پروژه‌ها و رزومهٔ HTML هر دو زبان بر اساس PDFهای مرجع، با پیوندهای چاپ و دانلود.
- [x] C04: فرم تماس دوزبانه و فرم زیر بنر خانه، CAPTCHA اصلی و جایگزین، صندوق پیام‌ها و صفحات خطای ترمینالی.

### Sprint D — n8n integration [P1]
- [ ] D01: API key secret auth + draft create idempotency.
- [ ] D02: Base64 cover upload and completion evaluation.
- [ ] D03: Admin quick publish guard and negative tests; no LinkedIn site features.

### Sprint E — SEO & launch [P0/P1]
- [ ] E01: per-page/per-language SEO, structured data, sitemap/robots/hreflang.
- [ ] E02: IMemoryCache/response tuning/image priorities/lighthouse.
- [ ] E03: WCAG AA target audit/negative case QA, Plesk deploy/backup/restore verification.

## Dependency critical path
`Hosting feasibility → Core DB/Auth → CMS/Media → Public pages → SEO/QA → Plesk launch`.
The n8n receiver can be built in parallel with UI after CMS entities are stable. Public SEO pages cannot be considered complete until real valid media and locale data are bound.

## نیازهای محتوایی قبل از انتشار
- کاربر باید لوگوی AM اصلی و عکس مناسب سایت را به مجری توسعه ارائه دهد، یا فایل‌های موجود را از منابع واقعی پروژه تحویل دهد؛ تولید لوگوی جایگزین ممنوع.
- لینک‌های واقعی شبکه‌های اجتماعی و Email با Settings وارد می‌شوند؛ هیچ URL نباید حدس زده شود.
- مسیرهای PDF انگلیسی تأیید شده‌اند: `/Resume/english.pdf` برای دانلود و `/Resume/english-print.pdf` برای چاپ.
- مالک تأیید کرد همکاری با ویرا امید همچنان ادامه دارد. رزومهٔ HTML و دادهٔ اولیه همین وضعیت را نشان می‌دهند. نسخهٔ چاپی انگلیسی هنوز تاریخ پایان قدیمی دارد.
- URL Draft پیش از انتشار HTTP عمومی موفق نمی‌دهد؛ Workflow LinkedIn باید بیرون سایت این وابستگی را رعایت کند.
