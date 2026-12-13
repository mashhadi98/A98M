# 07 — SEO، چندزبانگی و Performance

## On-page SEO
- [ ] **T-SEO-01** URL و Slugهای یکتا در هر زبان؛ canonical absolute self-reference برای هر صفحه (مگر override قابل‌قبول در مقاله)، title و description per locale.
- [ ] **T-SEO-02** Static Page SEO قابل ویرایش Admin: Homepage, Blog, Projects, Resume, Contact؛ عنوان/توضیح/OG image هر زبان مستقل؛ بدون بردن به Settings لینک‌ها.
- [ ] **T-SEO-03** Article SEO: editable title/description/slug/OG/canonical override/noindex/search preview؛ Article schema و social meta.
- [ ] **T-SEO-04** Category/Tag archive SSR و title/description per language؛ BreadcrumbList؛ SEO index policy برای صفحات بی‌محتوا.
- [ ] **T-SEO-05** XML sitemap خودکار فقط URLهای Published و مجاز به index؛ Page URL, article, project, category, tag, static pages؛ URL تغییر یافته حذف، 301 history؛ Deleted 410 حذف.
- [ ] **T-SEO-06** hreflang صرفاً برای صفحات دارای counterpart واقعی؛ عدم لینک‌کردن FA/EN با صرف تشابه مسیر؛ default language switch to Home.
- [ ] **T-SEO-07** robots.txt و سئو Pagination/query filter (canonical/noindex policy برای پارامترهای تکراری)، جلوگیری از sitemap کردن query permutations.
- [ ] **T-SEO-08** Structured Data: `Article` (datePublished/time zone appropriate ISO UTC, headline, image), `BreadcrumbList`، `Person`/`WebSite` در حد داده واقعی و به‌دور از fake reviews/claims.
- [ ] **T-SEO-09** Markdown heading semantic hierarchy H1 یکتا، H2/H3 درست؛ heading anchors پایدار و TOC; OG images with descriptive alt where relevant.

## Redirects و HTTP
- Slug changes return `301 Location` به URL نهایی بدون loop؛ مسیرهای قدیمی مدیریت‌شده در DB؛ حذف دائمی: `410 Gone` و HTML Terminal همراه status 410؛ 404 صرفاً ناموجود؛ صفحات خطا با proper status.
- SEO Meta برای Draft عمومی منتشر نمی‌شود؛ URL draft ممکن است 404/unauthorized نمایشی باشد، نه public page؛ NoIndex برای admin.

## Media & Core Web Vitals
- [ ] **T-PERF-01** WebP Responsive variants و `srcset/sizes` برای cards/article؛ image aspect ratio و width/height از قبل؛ `loading=lazy` برای تصاویر خارج viewport.
- [ ] **T-PERF-02** تصویر ابتدای مقاله/Hero در صورت LCP، eager/priority به‌جا؛ محدودسازی فونت و CSS blocking؛ preload فقط دارایی‌های ضروری.
- [ ] **T-PERF-03** Static CSS/JS minified/versioned و caching headers؛ Cache busting؛ JavaScript defer؛ عدم وابستگی به CDN غیرقابل دسترس در محیط ایران برای critical assets.
- [ ] **T-PERF-04** اتصال homepage/blog/projects/static settings به کش حافظه‌ای با کلیدهای زبان، Query و صفحه‌بندی؛ بازخوانی همهٔ ترکیب‌های وابستهٔ موجود بلافاصله بعد از Commit؛ TTL قابل تنظیم از `ContentCache:DefaultTtl`؛ تست تازه‌سازی و انقضا.
- [ ] **T-PERF-05** SQL AsNoTracking projections، indices، pagination و atomic article views؛ no N+1؛ response time profiling در production-like dataset.
- [ ] **T-PERF-06** Progressive enhancement، anti-CLS design، no full page loader، IntersectionObserver fade once/visit و reduced motion.

## Localized date/SEO
- Storage UTC؛ تاریخ کارت/مقاله فارسی PersianCalendar و digits FA، انگلیسی Gregorian؛ زمان مطالعه فقط detail؛ datePublished machine-readable ISO 8601 مستقل از قالب نمایش.
- `html lang="fa" dir="rtl"` یا `lang="en" dir="ltr"`؛ Meta description/canonical/OG از محتوای زبان موردنظر.

## Benchmarks / validation (targets، نه ادعای نتیجه)
- Lighthouse mobile/desktop performance and accessibility baseline و بررسی regression.
- Core Web Vitals: LCP ≤ 2.5s، CLS ≤ 0.1، INP ≤ 200ms در شرایط آزمون متعارف هدف‌گذاری شوند؛ تحقق در هاست Plesk و شبکه واقعی سنجیده می‌شود.
- Site crawler: sitemap duplicates، broken links، redirects chains، incorrect status/canonical/hreflang.
- Browser: Chrome/Firefox/Edge/Safari mobile, 320px narrow viewport؛ no horizontal overflow except table/code inner scrollers.
