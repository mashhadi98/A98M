# A98M

وب‌سایت دو‌زبانه با .NET 10، معماری Modular Monolith و یک میزبان وب. چهار لایه در Solution قرار دارند. ASP.NET Core MVC میزبان صفحات Razor، پنل مدیریت و endpointهای JSON است. Identity، Blog و Portfolio تاریخچهٔ Migration جدا دارند.

## اجرا در ویندوز

پیش‌نیازها .NET 10 SDK، Node.js 24، npm، یک SQL Server قابل دسترس و گواهی HTTPS توسعه هستند. اتصال پیش‌فرض Development از Windows Authentication روی نمونهٔ `DESKTOP-VV19P79\SQL2025` و پایگاه `A98M_Development` استفاده می‌کند. برای نمونهٔ دیگر، `ConnectionStrings:A98M` را در User Secrets پروژهٔ Web تنظیم کنید.

```powershell
dotnet dev-certs https --trust
dotnet restore a98m.sln
dotnet tool restore
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool run dotnet-ef database update --project src/A98M.Infrastructure --startup-project src/A98M.Web --context IdentityContext
dotnet tool run dotnet-ef database update --project src/A98M.Infrastructure --startup-project src/A98M.Web --context BlogContext
dotnet tool run dotnet-ef database update --project src/A98M.Infrastructure --startup-project src/A98M.Web --context PortfolioContext
dotnet tool run dotnet-ef database update --project src/A98M.Infrastructure --startup-project src/A98M.Web --context ContactContext
dotnet run --project src/A98M.Web
```

- `https://localhost:7188/` به `/fa` هدایت می‌شود. `http://localhost:8088/` به HTTPS هدایت می‌شود.
- `/fa` و `/en` هر هشت بخش صفحهٔ اصلی را با داده‌های کش‌شدهٔ همان زبان رندر می‌کنند. تعداد بازدید مقاله‌ها در هر درخواست جداگانه خوانده می‌شود. `/Admin` ورودی بخش مدیر است.
- تصویر Hero هر زبان از `/Admin/Homepage/fa/Portrait` و `/Admin/Homepage/en/Portrait` مدیریت می‌شود. آپلود برای پیش‌نمایش موقت است و تا ذخیرهٔ فرم در صفحهٔ عمومی نمایش داده نمی‌شود.
- `/fa/blog` و `/en/blog` آرشیو عمومی هستند. مقاله، دسته، برچسب و SEO آرشیو در منوی پنل مدیریت قرار دارند.
- `/fa/projects` و `/en/projects` فهرست عمومی پروژه‌ها هستند. از `/Admin/Projects` می‌توان پروژه‌ها، ترتیب نمایش، انتخاب پروژه‌های شاخص و SEO فهرست را مدیریت کرد.
- سوابق شغلی از `/Admin/Experiences` مدیریت می‌شوند. صفحهٔ اصلی دو سابقهٔ اخیر هر زبان را نشان می‌دهد و `/fa/resume` و `/en/resume` همهٔ سوابق همان زبان را با لینک مستقیم به هر سابقه نمایش می‌دهند.
- `/health/live` وضعیت اجرای برنامه را برمی‌گرداند. `/Admin/Health/Ready` با نشست مدیر اتصال SQL و Migration را بررسی می‌کند.
- صفحهٔ تماس و فوتر لینک‌ها را از `ContactSettings:GithubUrl`، `ContactSettings:LinkedInUrl`، `ContactSettings:TelegramUrl` و `ContactSettings:Email` می‌خوانند و موارد خالی را نشان نمی‌دهند.

### Seed ماژول‌ها و ایجاد اولین مدیر

پس از Migrationهای Identity، Blog و Portfolio، Seed ماژول‌های ثبت‌شده را با دستور زیر اجرا کنید. Seed نقش `Admin` و تنظیمات پایهٔ فهرست پروژه‌های هر زبان را ثبت می‌کند. در Development دسته‌های `عمومی` و `General` بلاگ و محتوای آزمایشی بخش‌های ثبت‌نشدهٔ صفحهٔ اصلی نیز اضافه می‌شوند. اجرای دوباره رکورد تکراری نمی‌سازد. سوابق شغلی تأییدشده را از پنل وارد کنید.

```powershell
dotnet run --project src/A98M.Web -- --seed
```

بعد از اعمال Migration و پیش از اجرای برنامه، نام کاربری و رمز قوی را در User Secrets توسعه یا تنظیمات امن محیط Production ثبت کنید. تنظیمات زیر را در PowerShell توسعه می‌توان با ورودی تعاملی ثبت کرد.

```powershell
$adminName = Read-Host 'Admin username'
$adminSecret = Read-Host 'Admin password' -AsSecureString
$adminPlain = [System.Net.NetworkCredential]::new('', $adminSecret).Password
dotnet user-secrets set 'AdminBootstrap:UserName' $adminName --project src/A98M.Web
dotnet user-secrets set 'AdminBootstrap:Password' $adminPlain --project src/A98M.Web
dotnet user-secrets set 'AdminBootstrap:Enabled' 'true' --project src/A98M.Web
Remove-Variable adminName, adminSecret, adminPlain
```

با فعال بودن این تنظیمات، دستور Seed یا اجرای عادی برنامه حساب مدیر را می‌سازد. ورود را در `/Admin/Account/Login` بررسی کنید. اجرای مجدد با نام همان مدیر بی‌اثر است. پس از تأیید ورود مقادیر `AdminBootstrap:Enabled`، `AdminBootstrap:UserName` و `AdminBootstrap:Password` را از User Secrets حذف کرده و برنامه را دوباره اجرا کنید. در Production همین تنظیمات با متغیرهای محیطی `AdminBootstrap__Enabled`، `AdminBootstrap__UserName` و `AdminBootstrap__Password` تأمین می‌شوند.

برای ساخت مدیر آزمایشی با رمز ساده، `AdminBootstrap__AllowWeakDevelopmentPassword=true` را فقط برای اجرای Seed در محیط Development تنظیم کنید.

## افزودن Query و تازه‌سازی کش

- Query عمومی را با `IContentCacheQuery<TResult>` تعریف کنید. کلید استانداردشدهٔ آن همهٔ ورودی‌های اثرگذار مانند زبان، عبارت جست‌وجو، فیلتر، ترتیب و شمارهٔ صفحه را دربر بگیرد. Query و DTO خروجی تغییرناپذیر و مستقل از درخواست باشند.
- `IContentCacheLoader<TQuery,TResult>` ماژول را در DI به صورت scoped ثبت کنید و خواندن را از طریق `IContentCache.GetOrCreateAsync` انجام دهید. Loader در scope مستقل از درخواست، داده را مستقیماً از SQL بخواند. هر Query همهٔ گروه‌های محتواییِ مؤثر بر خروجی را اعلام کند. گروه‌ها شناسه‌های ثابت مجموعه‌ها در ماژول‌اند و در صورت نیاز با زبان تفکیک می‌شوند.
- بعد از Commit واقعی عملیات نوشتن، `RefreshAfterCommitAsync` را با گروه‌های تغییرکرده فراخوانی کنید و منتظر نتیجه بمانید. تمام ترکیب‌های وابسته‌ای که در کش بودند همان موقع بازخوانی می‌شوند. در صورت شکست بازخوانی، تغییر DB ثبت‌شده باقی می‌ماند و ورودی در خواندن بعدی دوباره بارگیری می‌شود. در عملیات rollback شده این متد اجرا نشود.
- `ContentCache:DefaultTtl` در `src/A98M.Web/appsettings.json` پیش‌فرض پنج دقیقه دارد. در محیط انتشار با `ContentCache__DefaultTtl` قابل تغییر است و پس از راه‌اندازی مجدد اعمال می‌شود. کش حافظه‌ای برای یک فرایند وب است. تغییر مستقیم داده از خارج برنامه پس از پایان TTL در خواندن بعدی دیده می‌شود.

## انتشار و SEO بلاگ

- فیلد زمان انتشار به وقت تهران است. مقدار خالی در ایجاد مقاله یعنی انتشار فوری. زمان آینده، مقاله را تا موعد در وضعیت پیش‌نویس زمان‌دار نگه می‌دارد. تاریخ اولین انتشار از آن لحظه قفل می‌شود. تصویر شاخص و Alt برای ذخیرهٔ مقاله الزامی‌اند.
- تنظیم `Blog:Origin` در Production باید دامنهٔ اصلی HTTPS سایت باشد. canonical، hreflang، Open Graph، sitemap مشترک و آدرس تصویر در دادهٔ ساختاریافتهٔ بلاگ و پروژه‌ها از این دامنه استفاده می‌کنند. نسخهٔ هم‌ارز را از فرم محتوای مربوط پیوند دهید.
- دارایی‌های AdminLTE و Milkdown از فایل قفل npm به‌صورت محلی بیلد می‌شوند. IIS فایل‌های استاتیک ساخته‌شده را سرو می‌کند. فایل‌های رسانهٔ مقاله در پوشهٔ پایدار `Storage__RootPath` ذخیره می‌شوند.

## سوابق شغلی

- فرم سابقهٔ فارسی ماه و سال شمسی و فرم انگلیسی ماه و سال میلادی می‌گیرد. پایان خالی به معنی «اکنون» است و ترتیب نمایش بر اساس جدیدترین ماه شروع تعیین می‌شود.
- فناوری‌ها از فهرست مشترک پروژه‌ها انتخاب یا در همان فرم اضافه می‌شوند. پس از ذخیره، Career Journey و رزومهٔ همان زبان تازه می‌شوند.
- رزومهٔ فارسی و انگلیسی از مسیرهای `/fa/resume` و `/en/resume` با `noindex` ارائه می‌شود. لینک هر سابقه از شناسهٔ پایدار آن ساخته می‌شود.
- دستور `--seed` سوابق مستند موجود در PDFها را برای هر زبان اضافه می‌کند. رکورد هم‌نام را با همان شناسه نگه می‌دارد و پایان سابقهٔ یکتای ویرا امید را مطابق تأیید مالک به «اکنون» برمی‌گرداند. سوابق از پنل `/Admin/Experiences` قابل ویرایش‌اند.
- چهار PDF عمومی را در Plesk داخل `wwwroot/Resume` قرار دهید. نام‌های فعلی `persian.pdf`، `persian-print.pdf`، `english.pdf` و `english-print.pdf` هستند. مسیرها از تنظیمات `Resume:Persian` و `Resume:English` خوانده می‌شوند و فایل‌های این پوشه هنگام درخواست خوانده می‌شوند.

## فرم تماس

- `/fa/contact` و `/en/contact` و فرم داخل صفحهٔ اصلی از یک مسیر ارسال استفاده می‌کنند. محدودیت مشترک ۵ درخواست در دقیقه برای هر IP اعمال می‌شود. از نشانی اتصال که ASP.NET Core می‌بیند استفاده می‌شود و IP در پیام ذخیره نمی‌شود.
- پیام‌های تأییدشده در `contact.ContactMessages` ذخیره می‌شوند. مدیر در `/Admin/ContactMessages` می‌تواند پیام‌ها را جست‌وجو، مشاهده، خوانده یا خوانده‌نشده کند و حذف کند.
- برای reCAPTCHA v2 Checkbox روی Plesk، `Recaptcha__SiteKey`، `Recaptcha__Secret` و `Recaptcha__ExpectedHostName` را در تنظیمات محیط وارد کنید. مرورگر و سرور از `www.recaptcha.net` استفاده می‌کنند. بدون تنظیمات کامل یا در صورت اختلال تأیید سرویس، چالش محلی فعال است. اگر اختلال فقط در شبکهٔ مخاطب رخ می‌دهد، مسئول استقرار می‌تواند با `Recaptcha__ForceLocal=true` و راه‌اندازی دوبارهٔ برنامه موقتاً چالش محلی را فعال کند.
- بعد از استقرار، reCAPTCHA را با کلیدهای همان دامنه و از شبکهٔ مخاطب بررسی کنید. در IIS/Plesk رفتار خطاهای سفارشی باید بدنه و کد پاسخ برنامه را عبور دهد (`existingResponse=PassThrough`).

## تست و انتشار

```powershell
dotnet test a98m.sln
dotnet publish src/A98M.Web -c Release -p:PublishProfile=PleskFolder
```

تست SQL یک دیتابیس موقت با پیشوند `A98M_Tests_` می‌سازد و پس از تست حذف می‌کند. برای نمونه‌ای غیر از `DESKTOP-VV19P79\SQL2025`، تنظیم `A98M_TEST_SQL` را با اتصال مجاز به ساخت و حذف دیتابیس تنظیم کنید.

۱. روی هاست Windows، .NET 10 Hosting Bundle و دسترسی IIS به SQL Server 2022 یا جدیدتر را بررسی کنید. پروفایل `PleskFolder` در Visual Studio یک پوشهٔ انتشار Release در `artifacts/publish` تولید می‌کند. IIS و فرایند سایت را برای x64 تنظیم کنید و HTTPS دامنه را پیش از Smoke Test فعال کنید.

۲. قبل از اعمال Migration از دیتابیس پشتیبان بگیرید. اسکریپت idempotent را تولید و پس از بازبینی با حساب دارای مجوز DDL از ابزار SQL هاست یا توسط ارائه‌دهندهٔ هاست اجرا کنید.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool run dotnet-ef migrations script --idempotent --project src/A98M.Infrastructure --startup-project src/A98M.Web --context IdentityContext --output artifacts/identity.sql
dotnet tool run dotnet-ef migrations script --idempotent --project src/A98M.Infrastructure --startup-project src/A98M.Web --context BlogContext --output artifacts/blog.sql
dotnet tool run dotnet-ef migrations script --idempotent --project src/A98M.Infrastructure --startup-project src/A98M.Web --context PortfolioContext --output artifacts/portfolio.sql
dotnet tool run dotnet-ef migrations script --idempotent --project src/A98M.Infrastructure --startup-project src/A98M.Web --context ContactContext --output artifacts/contact.sql
```

۳. فایل‌های انتشار را با Plesk در مسیر برنامه قرار دهید. از طریق تنظیمات امن محیط یا با کمک ارائه‌دهندهٔ هاست، `ConnectionStrings__A98M` را برای SQL و `Storage__RootPath` را برای یک مسیر مطلق خارج از پوشهٔ انتشار تنظیم کنید. به حساب App Pool برای این مسیر مجوز نوشتن بدهید. این پوشه شامل فایل‌ها، لاگ و کلیدهای Cookie است. کلیدها با DPAPI همان ماشین محافظت می‌شوند. اتصال Production باید گواهی SQL معتبر را بررسی کند. یک فرایند worker برای برنامه تنظیم کنید.

۴. مدیر را با تنظیم یک‌باره ایجاد کنید. ریدایرکت ریشه، دو مسیر زبان، ورود، هر دو endpoint سلامت و باقی‌ماندن نشست بعد از recycle را بررسی کنید. خروجی نسخه قبلی، پشتیبان SQL و پوشهٔ داده را برای بازیابی نگه دارید. برای تنظیم‌کردن زیرساخت روی Plesk به RDP نیازی فرض نشده است.

کلید API اختیاری n8n از `Integrations__N8n__ApiKey` تأمین می‌شود. برای مسیرهای JSON، سیاست احراز هویت را متناسب با مصرف‌کننده تعیین کنید و برای عملیات مبتنی بر Cookie حفاظت CSRF را اعمال کنید.

مستندات محصول در [docs](docs/README.md) قرار دارند.

