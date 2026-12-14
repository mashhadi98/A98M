# 08 — امنیت، استقرار، پشتیبان‌گیری و تست

## سطح انتخاب‌شده و حداقل‌های غیرقابل حذف
امنیت پنل: گزینه **A (پایه)**. این انتخاب به معنی حذف کنترل‌های پایه ضروری نیست:
- Identity Cookie login یک ادمین، PasswordHasher، HTTPS، Cookie Secure/HttpOnly/SameSite مناسب، AntiForgery در POSTهای Admin و فرم‌ها، `[Authorize]` همه مسیرهای Admin، no signup.
- هیچ الزامی برای 2FA، CAPTCHA Login، Lockout سفارشی، IP allowlist یا هم‌زمانی نشست‌ها در فاز توافق‌شده وجود ندارد؛ از تضعیف عمدی default secure protections خودداری شود.
- Password recovery بدون SMTP: فقط عملیات کنترل‌شده توسط دسترسی معتبر سرور/Plesk یا فرآیند مجاز بازنشانی؛ لینک recovery عمومی بی‌احراز هویت نسازید.
- API Key ثابت n8n با طول تصادفی امن، secret storage محیط سرور، timing-safe comparison، عدم commit/log؛ محدودسازی scheme به routes n8n؛ HTTPS و محدودیت اندازه Request.
- Contact Rate Limit، Google reCAPTCHA primary (availability fallback 6-character independent CAPTCHA)، server-side validation، encode output، SQL parameterization/EF، markdown sanitization، CSP/headers در حد سازگاری.
- جلوگیری از Stored XSS در Markdown/Caption و URL JS scheme، SSRF با انتخاب Base64 به‌جای URL fetch، image bomb/ZIP bomb و path traversal.

## Files/backup/log
- [ ] **T-OPS-01** تنظیم IIS/Plesk برای .NET 10 hosting bundle/runtime و App Pool مناسب، permissions writable upload/log directories و HTTPS.
- [ ] **T-OPS-02** Publish از Visual Studio به Release folder و Plesk UI deploy؛ `appsettings.Production.json` بدون secret در repo؛ connection string/API key secure server-side.
- [ ] **T-OPS-03** EF Core migrations deployment process + predeploy backup and rollback notes؛ بدون نیاز RDP فرضی.
- [ ] **T-OPS-04** NLog daily log file with rolling/retention **۳۰ روز**، structured event context، redact PII/API key/password/contact message payload.
- [ ] **T-OPS-05** Plesk backup **هفتگی با نگهداری چهار نسخه**؛ restore rehearsal برای DB + content files؛ توجه به تراز زمانی DB و فایل‌ها.
- [ ] **T-OPS-06** مدیریت IIS idle/always running بر اساس امکانات واقعی Plesk و Host؛ **هنگام Deployment بررسی**، الزامی که بدون RDP قابل اجرا نیست به‌عنوان شرط تحمیل نشود.
- [ ] **T-OPS-07** HTTPS, HSTS for production after testing, secure headers, static file MIME policies, identity cookie persistence across app restarts via Data Protection key persistence.
- [ ] **T-OPS-08** محافظت AntiForgery/Authorization در Admin و Hangfire dashboard if exposed؛ مسیرهای Identity errors بدون user enumeration.
- [ ] **T-OPS-09** امنیت Media pipeline، upload root non-executable، file type magic validation و max pixels/size؛ orphan cleanup and rollback.

## تست‌ها
- [ ] **T-QA-01** Unit: domain rules/slug uniqueness/read time/redirect decisions/date culture/mapping.
- [ ] **T-QA-02** Integration: n8n API key invalid, duplicate UUID concurrency, draft, base64 malformed/oversize, missing stage and publish guard.
- [x] **T-QA-03** Integration: contact reCAPTCHA availability behavior, rate limit, validation, DB save, read/unread and deletion; no sending email.
- [ ] **T-QA-04** MVC: FA/EN route, language fallback, search/filter/page, view counters, sitemap, 301 chains and 410 tombstones.
- [ ] **T-QA-05** UI E2E: navigation, keyboard/focus, mobile drawer, theme mode, Terminal every entry, reduced motion, Toc, Expand code, Copy code, Share icons.
- [ ] **T-QA-06** Cross browser and performance baseline؛ WCAG 2.2 AA target audit؛ production smoke tests.

## تحویل سرور
1. تایید Runtime .NET 10 و hosting support روی Plesk؛ اتصال SQL Server 2022 و تنظیم firewall.
2. آماده‌سازی Secretها، paths، backup، certificate و اجازه نوشتن فایل.
3. انتشار نسخه Release، DB Migration، Seed admin via secret، upload logo/media/pdf assets از مسیرهای تایید شده.
4. Smoke Test: Login, forms, media, n8n API, 301/410, both locales, Sitemap, no public Draft, NLog writes.
5. Verify reCAPTCHA واقعی از جغرافیای مخاطب؛ اگر Google واقعاً در دسترس نیست، fallback سفارشی طبق تصمیم.
6. Restore runbook و تست یک Backup، بررسی logout/cookie و Data Protection پس از restart.
