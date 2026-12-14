# 11 — معیارهای پذیرش (Acceptance Criteria)

> هر مورد Given/When/Then یا check قابل مشاهده است. وضعیت `[ ]` به معنی «هنوز اجرا/تست نشده» است، نه شکست.

## کاربری عمومی و زبان
- [x] **AC-001** Given URL `/fa`, When page loads, Then `lang=fa`, RTL, Vazir, ۸ سکشن به ترتیب مشخص و متن فارسی مستقل دیده شود.
- [x] **AC-002** Given URL `/en`, Then LTR و محتوای مستقل EN نمایش داده شود؛ هیچ ترجمه خودکار/اجباری انجام نشود.
- [ ] **AC-003** Given صفحه بدون counterpart واقعی, When زبان عوض می‌شود, Then homepage زبان مقصد باز شود، نه 404 جعلی یا URL اختراعی.
- [x] **AC-004** Header ابتدا transparent، پس از scroll sticky compact، در موبایل Offcanvas جهت درست و Escape/Backdrop/Focus بازگشت کار کند؛ تنها لوگوی اصلی AM نمایش داده شود.
- [x] **AC-005** Theme Light/Dark/System با sessionStorage در همان تب پابرجا بماند؛ متن FA/EN و شکل UI پایدار.
- [x] **AC-006** Hero animation مرحله‌ای در هر ورود و Refresh اجرا شود؛ با reduced motion/no JS متن کامل خوانا و در HTML موجود باشد؛ عکس ثابت.
- [x] **AC-007** هفت سکشن بعدی یک‌بار با scroll fade ظاهر شوند؛ reduced motion بدون animation و هیچ بخش مخفی‌شده دائمی باقی نماند.
- [x] **AC-008** هر هشت بخش عنوان و حالت خالی با آیکون و پیام دارند. اگر مقصد معتبری وجود داشته باشد، حالت خالی پیوند مرتبط هم دارد.
- [x] **AC-009** Footer یک ردیف، copyright سال جاری، فقط لینک‌های non-empty و هیچ لینک اضافی نداشته باشد.

## Blog/Markdown
- [x] **AC-010** آرشیو Blog با ۱۲ مورد در صفحه + pagination numbered قابل لینک و حفظ filter/search/sort کار کند.
- [x] **AC-011** Search در title/summary/body؛ filter Category/Tag و sort newest/oldest/most-viewed؛ نتایج فقط Published.
- [x] **AC-012** Homepage فقط ۳ Published جدید همان زبان را در کارت‌ها نشان دهد، زمان مطالعه در کارت‌ها **نباشد**.
- [x] **AC-013** جزئیات مقاله date/read-time/category در یک ردیف، Tagها ردیف بعد، تصویر در مرکز با max-width و aspect محفوظ.
- [x] **AC-014** TOC از headings خودکار، Sticky دسکتاپ، Accordion پیش‌فرض بسته در موبایل قبل از متن؛ suggestions/categories آخر مقاله روی موبایل.
- [x] **AC-015** Markdown Code block syntax highlight، line numbers، دکمه Copy *همه کد بدون شماره خطوط* و code >20 line collapse/expand کار کند؛ select عادی.
- [x] **AC-016** جدول‌های عریض فقط در خود wrapper افقی اسکرول شوند؛ تصویر Markdown بدون lightbox/click، caption optional و alt مستقل.
- [x] **AC-017** لینک خارجی new tab + icon + noopener/noreferrer، لینک داخلی همان تب؛ share فقط انتهای مقاله LinkedIn/Telegram/Copy URL.
- [x] **AC-018** Reading progress bar قرمز ۳px زیر Header، تنها صفحه مقاله و نسبت به article body تا ۱۰۰٪ افزایش یابد.
- [x] **AC-019** بازکردن/refresh مقاله Published شمارنده را یک واحد افزایش دهد؛ بازدید یکتا ادعا نشود؛ cache آن را متوقف نکند.
- [x] **AC-020** FA dates Jalali/Persian digits؛ EN Gregorian/Latin digits؛ stored UTC؛ read time فقط detail.

## Projects/Resume/Contact
- [x] **AC-021** Projects grid در دسکتاپ ۳، تبلت ۲، موبایل ۱ ستون و ۹/صفحه؛ ترتیب دستی از Admin حفظ، بدون search/filter.
- [x] **AC-022** Project detail تک‌ستونه، cover/role/tech/Markdown/optional demo/github و فقط Back to Projects در انتها؛ no related/gallery.
- [x] **AC-023** Resume با PDF اصلی از نظر dark teal/purple rail/diamond portrait/hierarchy تطبیق دارد؛ HTML selectable و موبایل usable.
- [x] **AC-024** پیوندهای دانلود و چاپ فارسی به `/Resume/persian.pdf` و `/Resume/persian-print.pdf` و پیوندهای انگلیسی به `/Resume/english.pdf` و `/Resume/english-print.pdf` منتهی می‌شوند.
- [ ] **AC-025** Contact required fields و optional phone، validation server، CAPTCHA در دسترس، rate limit، success replace form و خطا حفظ مقدار کار کند؛ هیچ ایمیلی ارسال نشود.
- [ ] **AC-026** Homepage CTA فرم را زیر CTA باز می‌کند، نه modal یا navigation؛ success state مطابق Contact.
- [ ] **AC-027** Empty State هنگام نبود Search results آیکون/پیام/پاک‌کردن فیلتر؛ Breadcrumb در صفحات داخلی.
- [ ] **AC-028** Back to Top پس از ~۵۰۰px پدیدار شود، در reduced motion حرکت ناگهانی/بدون انیمیشن مناسب داشته باشد.

## Admin / CMS / DB
- [ ] **AC-029** فقط Admin موجود بتواند Login کند؛ registration عمومی/2FA/CAPTCHA login وجود نداشته باشد؛ HTTPS/Cookie/CSRF/Authorization درست.
- [ ] **AC-030** Admin dashboard فقط سه card count + quick links؛ Sidebar تک‌سطحی.
- [ ] **AC-031** فرم‌های CRUD تک‌ستونه؛ tables دارای Search/Filters/Pagination، بدون bulk؛ Homepage ۸ Tab و global lang selector و unsaved warning.
- [ ] **AC-032** Save homepage per tab/lang فوری در Public اثر کند و cache invalidation مناسب باشد.
- [ ] **AC-033** Upload image preview + alt validation + WebP responsive variants؛ فایل قبلی فقط بعد از commit حذف شود؛ no Media Library/Crop.
- [ ] **AC-034** مقالهٔ دستی با تاریخ خالی فوراً منتشر شود. مقالهٔ زمان‌دار تا موعد از صفحهٔ عمومی و sitemap خارج باشد و در موعد خودکار نمایش داده شود. تاریخ گذشته رد شود، تاریخ اولین انتشار پس از موعد قابل ویرایش نباشد و تصویر شاخص با Alt برای انتشار الزامی باشد. Draftهای n8n همچنان به تأیید مدیر و تکمیل اطلاعات نیاز دارند.
- [ ] **AC-035** Article SEO advanced و Static SEO per locale در admin مربوط؛ Settings عمومی فقط ۴ URL/contact value.
- [ ] **AC-036** Contact messages list read/unread/search(name/email/subject)/newest/page/detail/delete و بدون reply/export/bulk.
- [ ] **AC-037** Project manual sort per locale و انتخاب ۳ Featured مستقل؛ Case Study Save=Published.
- [x] **AC-038** پس از تغییر پیاپی Slug، هر URL قدیمی مستقیماً با 301 به URL نهایی می‌رود. پس از حذف، URL فعلی و آدرس‌های قدیمی 410 می‌دهند و از Sitemap و آرشیو حذف می‌شوند.
- [ ] **AC-039** Published articles must have exact one Category؛ Tag count unrestricted؛ category/tag archives localized.

## n8n receiver
- [ ] **AC-040** `POST /api/integrations/n8n/articles` با API Key valid+UUID+content Draft بسازد و 201 `{id,url}` بدهد.
- [ ] **AC-041** همان externalArticleId برای retry 200 same id/url برگرداند حتی در درخواست هم‌زمان؛ payload conflict طبق قرارداد 409.
- [ ] **AC-042** Cover endpoint JSON Base64 معتبر را validate/WebP/store کند و completion indicator را به‌روز کند؛ corrupt/oversized درخواست را بی‌اثر رد کند.
- [ ] **AC-043** Article Draft URL حتی با id/url پاسخ create **پیش از Publish** برای کاربران عمومی قابل دسترس نباشد.
- [ ] **AC-044** هیچ API/Job ثبت نتیجه LinkedIn، Polling یا Webhook خروجی n8n در سایت وجود نداشته باشد.

## SEO, ops, quality
- [ ] **AC-045** Sitemap و robots صحیح، Article و BreadcrumbList structured data، index/noindex و canonical per locale؛ no fake hreflang.
- [ ] **AC-046** 404/410/500 Terminal pages با HTTP status واقعی و بدون افشای جزئیات خطا.
- [ ] **AC-047** IMemoryCache داده public را مستقل هر زبان/cache query نگه دارد؛ save مرتبط invalidate؛ پیام/Identity و viewCount عمومی cached نادرست نشوند.
- [ ] **AC-048** Logs روزانه با retention ۳۰ روز و بدون secrets/PII؛ backup هفتگی ۴ نسخه و restore tested.
- [ ] **AC-049** روی Windows Plesk واقعی .NET 10، IIS, SQL, upload, HTTPS, cookie keys و migration smoke verified شود؛ دسترسی RDP فرض نشود.
- [ ] **AC-050** WCAG 2.2 AA هدف: keyboard, focus, contrast, errors, reduced motion, mobile 320px، screen-reader spot-check؛ انطباق پس از تست واقعی اعلام شود.
