# 05 — تسک‌های Backend (.NET 10 / MVC / CQRS)

> صفحات Razor و endpointهای JSON با کنترلرهای MVC در **همان A98M.Web** میزبانی می‌شوند.

## Foundation
- [ ] **T-BE-01** Solution چهار لایه، DI و connection strings از secret/config per environment؛ health endpoint محافظت‌شده/حداقلی.
- [ ] **T-BE-02** EF Core SQL Server، migration و DbContext با مدل [03-database.md](03-database.md).
- [ ] **T-BE-03** CQRS commands/queries و validation برای content management؛ pagination Result type؛ error mapping.
- [ ] **T-BE-04** Route localization `/fa|/en`, culture, redirect root to default locale policy؛ switch equivalent fallback Home.
- [ ] **T-BE-05** Custom exceptions 404/410/500، redirect 301، status preservation، مسیر SEO-friendly.

## Homepage / content
- [ ] **T-BE-06** Query صفحه اصلی: هشت سکشن اجباری، locale-specific JSON/records، سه featured projects منتخب، سه latest articles, دو latest experiences.
- [ ] **T-BE-07** query list projects sort manual، ۹/صفحه، detail by slug، no search/filter، Media metadata.
- [ ] **T-BE-08** CRUD Project immediate Publish، sanitization Markdown، link validation، sort reorder atomic per locale.
- [ ] **T-BE-09** Query blog archive search across title/summary/body، category/tag filter، sort/newest/oldest/views، ۱۲/صفحه؛ GET params.
- [ ] **T-BE-10** Blog detail Published only, category/tag archives, TOC headings, related sidebar؛ localized reading time.
- [ ] **T-BE-11** Article commands: admin Save&Publish, External Draft, Unpublish, permanent delete confirmation, 301 slug history and 410 tombstones.
- [ ] **T-BE-12** Atomic ViewCount SQL UPDATE on every valid page open; no unique claims، no count double-update from extra partial requests.
- [ ] **T-BE-13** Markdown parsing and safe HTML sanitize; code line wrappers, 20-line collapsing, clipboard full code, figure caption optional; robust code fence handling.
- [ ] **T-BE-14** Category/Tag CRUD unique per language, category exactly 1 for published; archive SEO.
- [ ] **T-BE-15** Settings Contact URLs global; email format/link schemes validation، omission if blank.
- [ ] **T-BE-16** Work experience model, 2 latest homepage + all online resume + stable anchors.

## Forms / messages
- [ ] **T-BE-17** Shared ContactSubmission application service برای صفحه Contact و Homepage CTA؛ required fields، optional phone، DB، IsRead=false، server-side validation.
- [ ] **T-BE-18** reCAPTCHA verification server-side؛ unavailable-config mode uses custom 6-character challenge؛ failure of challenge **does not** switch challenge؛ message result persisted only on success.
- [ ] **T-BE-19** Contact RateLimiter/IP strategy با حفظ privacy؛ validation errors retain inputs؛ no SMTP or notifications.

## File storage and images
- [ ] **T-BE-20** Upload pipeline: whitelist image formats (not based on MIME only), validate decoded bytes/dimensions/size، safe random file names؛ reject SVG/script/image bombs.
- [ ] **T-BE-21** WebP optimized variants 320/640/1200/1600 where appropriate؛ HTML srcset؛ alt; FileStore local Plesk configurable root.
- [ ] **T-BE-22** Staged replace, transaction rollback، cleanup orphan after successful DB persist; per-entity upload forms no central library.

## n8n API (فقط دریافت محتوا/تصویر)
- [ ] **T-BE-23** API Key header scheme، compare timing-safe، key config secret، no API key logging، no Admin privileges.
- [ ] **T-BE-24** `POST /api/integrations/n8n/articles`: create Draft with unique externalArticleId، normalize locale and slug، return `id,url` 201، repeat same UUID 200 same id/url؛ collisions 409.
- [ ] **T-BE-25** `POST /api/integrations/n8n/articles/{id}/cover`: JSON Base64 decode، validate bytes/size، WebP process، replace cover safely، alt text; retry safe.
- [ ] **T-BE-26** Article completion evaluator content/metadata/cover؛ table exposes complete/incomplete per stage؛ publish guard, clear errors.
- [ ] **T-BE-27** Tests unauthorized/corrupt payload/oversize/duplicate UUID/concurrent create/retry cover; 400/401/404/409/413/415 standards.
- [ ] **T-BE-28** **DO NOT implement** LinkedIn publish, LinkedIn status, callback, polling/webhook to n8n, n8n workflow schedule. Return URL of Draft as future public URL; no implied immediate public access.

## Cross-cutting
- [ ] **T-BE-29** اتصال Queryهای عمومی به کش حافظه‌ای با کلیدهای زبان، فیلتر و صفحه‌بندی؛ تازه‌سازی همهٔ نتیجه‌های وابستهٔ موجود پس از Commit در Admin؛ TTL از `ContentCache:DefaultTtl`؛ داده خصوصی و شمارندهٔ بازدید خارج از کش.
- [ ] **T-BE-30** Static page SEO configurable FA/EN، article SEO overrides, structured data, Sitemap and robots.
- [ ] **T-BE-31** Hangfire SQL Server setup **فقط برای وظایف زمان‌بندی‌شده واقعاً لازم**؛ بدون job برای اتصال LinkedIn؛ endpoint dashboard admin authorization if enabled.
- [ ] **T-BE-32** NLog filesystem daily rolling 30 days، structured context، redact secrets/PII.
- [ ] **T-BE-33** Query optimization AsNoTracking, projections, avoid N+1, stable sorting tie-breaker, cancellation tokens.
- [ ] **T-BE-34** Unit/Integration tests for CQRS validators, redirects, tombstones, permissions, cache purge, views and contact.

## Definition of done per backend task
- رفتار مثبت و منفی تست شده؛ خطاهای کنترل‌شده و بدون stacktrace برای کاربر؛ عدم افشای کلید/PII؛ کارکرد برای هر دو زبان؛ Migration و query performance بررسی؛ ثبت پذیرش مرتبط در فایل 11.
