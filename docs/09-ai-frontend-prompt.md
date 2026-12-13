# 09 — پرامپت آماده برای تولید فرانت‌اند

> این متن برای ارائه به ابزار AI تولیدکننده HTML/CSS/JS یا به عامل کدنویسی در پروژه MVC نوشته شده است. **از خودت صفحه یا تکنولوژی جدید اضافه نکن.**

## Prompt (قابل کپی)

You are a senior frontend engineer and product designer. Build the **public frontend** of `a98m.ir`, a bilingual Persian/English developer portfolio and technical blog. Deliver production-oriented **ASP.NET Core MVC 10 Razor Views (.cshtml)** plus Bootstrap 5.3 RTL/LTR, semantic HTML, maintainable CSS design tokens, and **Vanilla JavaScript only**. Do not use React, Vue, Angular, Blazor, Tailwind, SPA routing or unnecessary animation libraries. The server renders real content. Use mock strongly typed view-models only where backend is not connected; do not fake business claims. Prioritize WCAG 2.2 AA targets, mobile usability, SEO, low CLS, performance and no JavaScript fallback.

**Language architecture:** `/fa` with RTL Vazir typography; `/en` with LTR English typography, monospace for Terminal commands only. Separate content sources/SEO per language; language switch opens equivalent page only when real counterpart exists or else language homepage. Light/Dark/System theme dropdown, preference in sessionStorage; locale comes from URL. Red light accent `#B91C1C`; choose accessible matching dark palette via contrast tests. Respect prefers-reduced-motion.

**Shared layout:** header transparent at top; becomes compact sticky and theme-aware on scroll. Use the user's **actual AM image logo**, with NO website title text beside it. Navigation exactly Home, Blog, Projects, Resume, About Me (homepage anchor), Contact. No Services nav. Globe language dropdown and theme dropdown. RTL mobile offcanvas enters from RIGHT; LTR from LEFT; Escape/backdrop close with focus management. Footer SINGLE ROW year copyright + only nonempty GitHub, LinkedIn, Email, Telegram icons. Add small floating Back-to-Top after ~500px scroll.

**Homepage:** exactly 8 non-removable sections in this order:
1. HERO: one prominent authentic CMD/Terminal window with staged typewriter lines and progressive reveal of intro/content/CTAs ON EVERY page entry/refresh. Real text is present in initial HTML and available for SEO and accessibility; hide visually only with motion-safe progressive enhancement. Portrait appears as a small rounded-square floating *window in layout* but it is STATIC (no floating movement, tilt/parallax). Persian CTA to `/fa/resume`; English primary CTA LinkedIn URL if configured; secondary discuss project optional. Use professional temporary copy marked editable.
2. EXPERTISE: 4 icon/title/description/tech cards, desktop 2×2; optional per-language URL.
3. CASE STUDIES: exactly 3 manually featured project cards with conceptual cover, category/title/summary/max 3 tech tags/detail link; NO company name, role or year on cards.
4. FEATURED ARTICLES: 3 latest published cards with cover, category, title, summary, localized date, max 2 tags, total views; NO reading-time on cards.
5. CAREER JOURNEY: vertical timeline exactly 2 most recent roles, company/title/period/summary/max3 tech + links into resume anchors.
6. SERVICES: 4 static NON-CLICKABLE icon/title/summary cards, 2×2 desktop.
7. ABOUT ME: brief bio + 3 stats (9+, .NET, 3 as editable placeholders) + View Resume CTA; NO portrait.
8. CONTACT CTA: minimal banner with editable copy and one button expanding **inline contact form below banner** (NOT modal), success replaces form.
All sections remain displayed even with no data; use tasteful icon/message/context CTA Empty States. Section entrance fade-up once on first scroll visibility (IntersectionObserver); no animation if no JS/reduced motion. Interactive cards CSS hover lift 3–4px + subtle shadow, keyboard focus-visible.

**Blog archive:** full-width title and top search/filter controls (search title/summary/body, category, tag, sort newest/oldest/most viewed), desktop 3 cards per row, tablet 2, mobile 1; 12 per page SSR; numbered pagination with previous/next (preserve query params). Empty State icon/message/Clear Filters. Card includes cover, category, title, summary, date, max 2 tags, total views; NO author, NO reading time.

**Blog detail:** plain text breadcrumb; article title; one compact metadata row Date · Estimated Reading Time · Category, next row clickable Tags; centered cover with constrained max width, preserved aspect ratio. Main column rich Markdown; sticky sidebar TOC + suggestions + categories. On mobile TOC is collapsible **above** article and default closed, other sidebar blocks after article. Thin 3px red reading progress bar directly under sticky header measuring the article body. Fenced code syntax highlighting, line numbers not copied, copy full code, code blocks >20 lines initially collapse after line 20 and expand/collapse button, horizontal overflow confined to block. Tables horizontally scroll in their own wrapper. Markdown images are nonclickable and have optional centered captions separate from alt. External links open new tab + small external icon and noopener noreferrer. End of article only LinkedIn, Telegram, Copy Link sharing buttons; NO top or floating share, NO separate footer Related panel, NO user comments.

**Projects:** 3-column desktop/2 tablet/1 phone cards; NO search/filter. 9 per page with numbered pagination and manual order. Project detail is minimal SINGLE COLUMN with one image, Markdown, role, tech, optional demo/github and ONLY Back to Projects at bottom. No gallery, sidebar, previous/next or related projects.

**Contact:** minimalist desktop two columns (left intro/email/social icons; right form). Mobile stacked. Required Name, Email, Subject, Message; optional Phone. CAPTCHA component area; small async loader; on success hide form and show thank-you, error retains entered values. No terminal styling here.

**Resume:** reconstruct from supplied actual FA/EN resume PDFs, NOT generic template, using Dark Teal full background, vertical lavender/purple side rail, diamond portrait frame, purple section labels, similar hierarchy; HTML selectable text, responsive RTL/LTR stacked layout on phones. Its color scheme is independent of site Light/Dark theme. Fixed PDF Print/Download actions. Only Persian PDF URLs are confirmed `/Resume/persian-print.pdf`, `/Resume/persian.pdf`; English PDF URLs are TBD.

**Status and errors:** Terminal-styled localized 404, 410 and 500 preserving HTTP status; no technical leaks. Ordinary site loading uses browser SSR; only small spinners/skeletons for async operations. Breadcrumb simple text with links (except current) in internal pages. Show Persian dates Jalali and English dates Gregorian. Respect semantic markup, contrast, focus, aria-expanded and valid heading hierarchy.

**Deliverables:** Layout + reusable partials/components, per-page Razor view skeletons and view-model contracts, responsive CSS files, vanilla JS modules for header/theme/language/hero/toC/readingProgress/codeCopy/scrollReveal/contact/backToTop, no unresolved fake routes, developer README with manual QA. Prefer readable and maintainable source over heavy decorative effects. Do not invent owner social URLs or confidential employer demos. Do not overwrite the original AM logo with a generated illustration.

## پرامپت مرحله‌ای برای ابزار کدنویسی
1. ابتدا Design Tokens + Layout/Navbar/Footer + two locales و هر دو تم را بساز؛ تأیید UI بگیر.
2. Home هشت بخشی و responsive و motion را بساز؛ بخش‌ها را بدون حذف نگه دار.
3. Blog/Projects list/detail و Markdown UI را بساز؛ رفتار SEO/SSR را mock نکن.
4. Contact/Resume/Error صفحات را بساز؛ از PDF به‌عنوان مرجع بصری استفاده کن.
5. integration با ViewModelها، accessibility/performance tests، no-JS fallback و screenshot visual regression.
