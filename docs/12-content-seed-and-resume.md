# 12 — محتوای اولیه و تطبیق رزومه‌های PDF

## منابع واقعی بررسی‌شده
- [دانلود فارسی](https://a98m.ir/Resume/persian.pdf) و [چاپ فارسی](https://a98m.ir/Resume/persian-print.pdf)
- [دانلود انگلیسی](https://a98m.ir/Resume/english.pdf) و [چاپ انگلیسی](https://a98m.ir/Resume/english-print.pdf)
- نسخه‌های دانلود هر کدام یک صفحهٔ بلند و نسخه‌های چاپ هر کدام پنج صفحه دارند. نسخه‌های دانلود منبع متن و پرترهٔ HTML هستند.

## طراحی Resume مطابق PDF
- پس‌زمینه تقریباً `#002D34` / Dark Teal با متن روشن و تیترهای بنفش روشن؛ نوار بنفش عمودی در کناره (در انگلیسی چپ، فارسی راست)، کادر/برچسب بنفش عنوان بخش‌ها؛ خطوط جداکننده باریک؛ عکس چهره در قاب لوزی با حاشیه چندلایه بنفش/سفید.
- در دسکتاپ layout دارای left/right sidebar بصری؛ در موبایل محتوای اصلی stacked و نوار به تزئین مختصر تبدیل شود تا تمام متن خوانا بماند. تم عمومی سایت بر رنگ Resume اثر نگذارد.
- بخش‌ها از خود PDF استخراج شوند: معرفی/خلاصه، سوابق تحصیلی، سوابق شغلی، مهارت‌ها و سایر بخش‌های موجود. از ساده‌سازی مفصل یک‌باره PDF به چند bullet خودداری شود.
- مسیرهای هر چهار فایل را مالک تأیید کرده است. فایل‌ها از پوشهٔ `wwwroot/Resume` در Plesk سرو می‌شوند.
- فرآیند چاپ PDF از طریق مرورگر می‌تواند browser-dependent باشد؛ UI باید لینک نسخه چاپی داشته باشد و در صورت امکان از قابلیت print مرورگر استفاده کند، بدون تضمین silent printing.

## محتوای شغلی مستند از رزومه انگلیسی
| شرکت | عنوان ثبت‌شده در PDF EN | بازه PDF EN | استفاده |
|---|---|---|---|
| Veera Omid | .NET Backend Developer | January 2025 – Present | اولین Career Journey |
| Sadgan | Mid Level Backend Developer | May 2023 – December 2024 | دومین Career Journey |
| YesnaPars research and development | Mid Level Backend Developer | August 2021 – August 2023 | Resume full |

- Veera Omid: platform AI-powered video surveillance/real-time safety; Clean Architecture/SOLID، .NET 8, FastEndpoints, RabbitMQ/MassTransit, Redis, SignalR, gRPC, MySQL/MariaDB, OIDC/Zitadel, JWT, RBAC. جزئیات محرمانه را **در پروژه عمومی و Case Study افشا نکنید**.
- Sadgan: ERP, NopCommerce, Blazor, MAUI, MVVM, DDD, FastEndpoints, xUnit, ABP, Radzen.Blazor.
- YesnaPars: سیستم‌های مدیریت/ارزیابی عملکرد، تجربه ارتقای نقش، فعالیت روی سامانه‌های سازمانی.
- تحصیل: کارشناسی مهندسی کامپیوتر-نرم‌افزار ۲۰۱۷–۲۰۱۹ و کاردانی مهندسی کامپیوتر-نرم‌افزار ۲۰۱۵–۲۰۱۷ در مؤسسه اقبال لاهوری (طبق EN PDF).

## اختلاف منابع و تصمیم مالک
- نسخهٔ چاپی انگلیسی پایان همکاری Veera Omid را **February 2026** نشان می‌دهد. مالک تأیید کرد همکاری همچنان ادامه دارد. رزومهٔ HTML و دادهٔ اولیه برای هر دو زبان همین وضعیت را ثبت می‌کنند.
- عنوان و بازهٔ سایر سوابق از نسخهٔ دانلود همان زبان گرفته شده‌اند. رکوردهای موجود در پنل برای ویرایش محتوا قابل استفاده‌اند.
- فایل PDF دارای اطلاعات تماس خصوصی و جزئیات شخصی فراتر از نیاز عمومی سایت است؛ در متن Homepage/Case Study یا فایل‌های seed عمومی **بدون انتخاب آگاهانه صاحب محتوا** منتشر نشوند. Resume HTML نیز قبل از انتشار مرور شود.
- فایل واقعی لوگوی AM در دو PDF به‌عنوان لوگوی هدر ارائه نشده است؛ منبع اصلی لوگو باید از asset واقعی ارسالی/موجود پروژه گرفته شود. عکس PDF را نباید با عکس مصنوعی جایگزین کرد.

## پیشنهادهای قابل ویرایش (نه داده قطعی)
- چهار Expertise: `Backend Development`, `Software Architecture`, `Distributed Systems`, `Enterprise Solutions`.
- چهار Service: `Backend Development`, `Software Architecture`, `System Integration`, `Technical Consulting`.
- About stats: `9+` years experience, `.NET` main stack, `3` industries؛ عدد صنایع نمونه است و باید ویرایش‌پذیر باشد.
- سه Case Studies باید صرفاً با اطلاعات **مجاز انتشار** و تصاویر مفهومی غیرمحرمانه ساخته شوند؛ از تحویل Demo/GitHub اختراعی خودداری شود.
- Content per locale باید از Admin اصلاح شود؛ هیچ متن Starter به‌عنوان تایید قطعی صاحب سایت معرفی نشود.

## Seed/Content Tasks
- [x] T-CONT-01: تطبیق تصویر و محتوای حرفه‌ای HTML با PDF هر زبان و ثبت تاریخ تأییدشدهٔ ویرا امید.
- [x] T-CONT-02: تأیید PDFهای انگلیسی و اتصال پیوندهای چاپ و دانلود.
- [ ] T-CONT-03: افزودن عکس/لوگوی AM واقعی و مجوز استفاده از آن در Hero/Header.
- [ ] T-CONT-04: تأیید عمومی‌بودن اطلاعات شغلی و حذف اسرار/PII از Case Studies.
- [ ] T-CONT-05: ورود Seed فارسی/انگلیسی مستقل برای هشت بخش و SEO Pages و دسترسی social واقعی.
