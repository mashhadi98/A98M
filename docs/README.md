# a98m.ir — مشخصات نهایی و نقشه اجرای پروژه

> نسخه 1.0 — ۱۲ نوامبر ۲۰۲۶  
> خروجی نیازسنجی ۱۶۰ تصمیمی؛ تصمیم ۱۶۰: مستندات تخصصی + فازبندی اجرایی + معیار پذیرش.

## معرفی
وب‌سایت شخصی دو‌زبانه برای معرفی تجربه و پروژه‌های توسعه‌دهنده .NET و انتشار مقالات فنی، با تمرکز بر SEO، جذب فرصت‌های شغلی فارسی و فرصت‌های همکاری بین‌المللی انگلیسی. نسخه‌های `/fa` و `/en` **محتوای مستقل** دارند؛ ترجمه اتوماتیک یا اجبار به وجود همتای هر رکورد در زبان مقابل نداریم.

## فناوری‌های قطعی
- .NET 10 / ASP.NET Core MVC برای صفحات Razor و کنترلرهای JSON در یک برنامهٔ وب واحد، بدون SPA، Blazor یا اپ API جدا.
- Clean Architecture به صورت Modular Monolith با `Domain`, `Application`, `Infrastructure`, `Web`؛ EF Core + SQL Server؛ کش محتوای عمومی با `IMemoryCache` و تازه‌سازی بعد از Commit؛ Hangfire با SQL Server همراه اولین کار زمان‌بندی‌شده؛ NLog فایل‌محور.
- Frontend: Bootstrap 5.3 RTL/LTR، HTML/CSS، Vanilla JavaScript؛ قلم Vazir برای فارسی و فونت انگلیسی مناسب/monospace در Terminal.
- Admin: AdminLTE 4 در Area اختصاصی، ASP.NET Core Identity با Cookie و یک حساب مدیر.
- استقرار: Windows IIS/Plesk، انتشار دستی از Visual Studio، بدون دسترسی RDP فرضی.

## فایل‌ها و ترتیب مطالعه
1. [01-requirements.md](01-requirements.md): محدوده، تصمیمات نهایی، قواعد محصول.
2. [02-architecture.md](02-architecture.md): لایه‌ها، مسیریابی، امنیت/کش، جریان درخواست‌ها.
3. [03-database.md](03-database.md): مدل داده و روابط، ایندکس‌ها، حذف و ریدایرکت.
4. [04-frontend-ui-ux.md](04-frontend-ui-ux.md): UI همه صفحات، Responsive، تعاملی.
5. [05-backend-tasks.md](05-backend-tasks.md): تسک‌های بک‌اند و مسیرهای MVC/API.
6. [06-adminlte-tasks.md](06-adminlte-tasks.md): تمام بخش‌های پنل مدیریت.
7. [07-seo-performance.md](07-seo-performance.md): SEO و Performance و کش.
8. [08-security-deployment.md](08-security-deployment.md): حفاظت، تست، Plesk، پشتیبان و لاگ.
9. [09-ai-frontend-prompt.md](09-ai-frontend-prompt.md): پرامپت عملی برای تولید frontend.
10. [10-implementation-roadmap.md](10-implementation-roadmap.md): فازها، اولویت‌ها، وابستگی‌ها.
11. [11-acceptance-criteria.md](11-acceptance-criteria.md): معیارهای پذیرش آزمون‌پذیر.
12. [12-content-seed-and-resume.md](12-content-seed-and-resume.md): محتوای اولیه و دستورالعمل بازآفرینی رزومه از PDF.

## قرارداد تسک
`[ ] T-XXX` شناسه پایدار؛ هر تسک باید مالکِ لایه، خروجی قابل بررسی و معیار پذیرش داشته باشد. «فاز ۱» به معنی پیاده‌سازی هسته، نه حذف الزام‌های نهایی است.

## مرزهای قطعی
- صفحات عمومی: Home, Blog listing/detail/category/tag, Projects listing/detail, Resume, Contact, خطاهای 404/410/500؛ About فقط سکشن Home.
- هشت سکشن Home ثابت و همیشه حاضرند؛ عدم وجود محتوا با Empty State نشان داده می‌شود.
- فقط یک حساب ادمین؛ بدون ثبت‌نام عمومی، 2FA، ایمیل/SMTP، داشبورد آماری گسترده، کامنت، Media Library یا Gallery پروژه.
- n8n صرفاً از طریق API ثابت با API Key مقاله Draft ایجاد و تصویر Base64 اضافه می‌کند؛ `id` و `url` دریافت می‌کند. مسئولیت تولید پست LinkedIn **خارج از سایت** است؛ سایت Polling یا webhook/نتیجه LinkedIn ندارد.
- **نکته سازگاری:** URL مقاله Draft عمومی نیست و پیش از انتشار ادمین، قابل استفاده برای بازدید عمومی یا لینک LinkedIn نیست. اجراکننده n8n باید انتشار پست را به مرحله قابل دسترس شدن URL موکول کند؛ هیچ مکانیسم جدیدی در سایت بدون درخواست جداگانه فرض نشده است.
- مشخصات رزومه آنلاین باید از دو PDF ارسالی و با کنترل اختلافات محتوایی استخراج شود؛ از انتشار اطلاعات شخصی غیرضروری خودداری کنید.

## معیار پایان پروژه
پیاده‌سازی تمام تسک‌های مربوط، پاس شدن معیارهای [11-acceptance-criteria.md](11-acceptance-criteria.md)، اجرای مهاجرت دیتابیس، تست روی IIS/Plesk و انتشار کامل هر دو زبان.
