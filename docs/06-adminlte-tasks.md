# 06 — تسک‌های پنل AdminLTE 4

## Shell
- Admin Area مبتنی بر AdminLTE 4؛ یک Sidebar **تک‌سطحی** با Dashboard, Articles, Categories & Tags, Case Studies, Homepage Content, Resume & Experience, Contact Messages, Settings.
- Sidebar collapse/mobile responsive، بدون nested submenu؛ Single Admin با Identity cookie و HTTPS؛ Login/Logout و Secure password recovery (بدون SMTP؛ جریان recovery کنترل‌شده با اثبات دسترسی سرور/ادمین).
- Dashboard فقط **۳ کارت شمارنده** Articles, Projects, Contact Messages + لینک‌های سریع مدیریت؛ بدون chart/analytics/recent activity.

## Forms / tables
- **همه فرم‌های create/edit محتوا تک‌ستونه** با فیلدهای زیر هم، Save انتها؛ SEO پایین فرم. Homepage tab layout استثنا و **۸ تب دارد**.
- جدول‌های محتوا با search/filter/language/status where applicable، server-side pagination، newest default؛ عملیات هر ردیف View/Edit/Delete؛ بدون bulk operations.
- Upload تصاویر کنار فرم، Preview قبل ذخیره، Alt Text، replace/remove، محدودیت‌های backend و WebP variants؛ بدون Crop یا Media Library.
- دکمه «مشاهده در سایت» در تب جدید **پس از ذخیره**؛ Draft n8n تا Publish دکمه view عمومی ندارد؛ Markdown live preview همچنان فعال.
- دیالوگ تأیید برای Delete/Permanent Delete/Publish Draft؛ status/validation messages قابل دسترس.

## مدیریت مقاله
- [ ] **T-AD-01** جدول Article: Search, filter FA/EN/All، Published/Draft/Unpublished، date sorting/pagination؛ Completion Status در مقاله‌های n8n.
- [ ] **T-AD-02** فرم تک‌ستونهٔ مقاله با Milkdown Crepe و ذخیرهٔ Markdown، پیش‌نمایش، آپلود بدنه و تصویر شاخص الزامی با Alt، دسته و برچسب و تنظیمات SEO. تاریخ خالی یعنی انتشار فوری. زمان آینده، مقاله را تا موعد به‌صورت پیش‌نویس زمان‌دار نگه می‌دارد. تاریخ اولین انتشار پس از موعد قفل می‌شود.
- [ ] **T-AD-03** Publish مستقیم از ردیف Draft نهایی n8n با confirm؛ مقاله ناقص Publish غیرفعال/پیغام خطای واضح.
- [ ] **T-AD-04** Edit Published و Unpublish، Delete دائمی همراه تأیید و محاسبه URL tombstone؛ بدون history/versioning.
- [ ] **T-AD-05** مدیریت Category/Tag مسطح per-language، slug/SEO، validation منع حذف دسته استفاده‌شده بدون جایگزین یا قواعد معلوم.

## پروژه‌ها
- [ ] **T-AD-06** CRUD Case Study با یک cover, Markdown, role, technologies, optional demo/github, category label, SEO؛ immediate publish.
- [ ] **T-AD-07** جدول Projects search/filter language/pagination و Drag & Drop reorder per locale؛ ذخیره SortOrder transactionally.
- [ ] **T-AD-08** سه Featured Projects منتخب مستقل برای هر locale؛ انتخاب و reorder از admin، منع بیش از سه/تکراری.

## مدیریت Homepage
- [ ] **T-AD-09** یک صفحه Homepage Content با هشت تب Hero/Expertise/Case Studies/Featured Articles/Career/Services/About/Contact CTA و global FA/EN selector بالای تب‌ها.
- [ ] **T-AD-10** Language selector هنگام تعویض تب ثابت بماند؛ dirty state و confirm قبل تعویض تب/زبان/ترک صفحه.
- [ ] **T-AD-11** Save دستی جداگانه **برای هر تب و زبان**؛ تغییر فوراً در سایت دیده شود؛ no autosave/no homepage drafts.
- [ ] **T-AD-12** Hero copy، CTA، tags، portrait و محل URLها مستقل؛ Expertise چهار کارت با URL اختیاری؛ Services چهار کارت non-link؛ About سه stat/CTA؛ Contact CTA متن/پیام موفقیت.
- [ ] **T-AD-13** Featured Articles خودکار سه Published، Career دو تجربه اخیر؛ در پنل فقط تنظیمات مرتبط محتوای editable، نه انتخاب دستی مقاله یا تغییر هشت سکشن.

## Resume & Experience
- [ ] **T-AD-14** CRUD experience به تفکیک زبان با title/company/dates/summary/technologies و Anchor Key؛ reorder chronological برای homepage.
- [ ] **T-AD-15** Resume online طبق PDF و متن قابل انتخاب؛ فایل‌های PDF با مسیر ثابت **صرفاً Plesk** تعویض می‌شوند، نه Admin.

## Contact/Settings/SEO
- [ ] **T-AD-16** Contact Messages: unread/read filter، search name/email/subject، newest، pagination، detail، mark read/unread، delete؛ no bulk/export/reply/email.
- [ ] **T-AD-17** Settings فقط Github URL, LinkedIn URL, Telegram URL, Email؛ خالی = پنهان‌سازی خودکار در Footer/Contact/EN Hero CTA؛ تنظیمات مشترک زبان‌ها.
- [ ] **T-AD-18** SEO صفحات ثابت در بخش مدیریت همان صفحه/محتوا، نه Settings: title/meta/OG per language؛ canonical خودکار؛ Blog landing/Projects/Contact/Resume/Home.
- [ ] **T-AD-19** Password management/recovery کنترل‌شده، admin logout, authorization, anti-forgery and upload access.

## UX / constraints
- همه پیغام‌های save/delete/publish قابل‌دسترس؛ validation summary و inline errors؛ زمان/تاریخ با UTC store و display locale.
- امنیت انتخابی **Basic**: Identity Password Hash/Cookie Secure/HttpOnly، HTTPS، CSRF، Authorization؛ بدون CAPTCHA login، IP allowlist، 2FA، کنترل اجباری نشست موازی یا Lockout custom. تنظیمات پیش‌فرض امن فریم‌ورک تضعیف نشود.
- Redirect public view links only for Published. بعد از save cache invalidate.
