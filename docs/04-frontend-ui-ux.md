# 04 — فرانت‌اند، طراحی صفحات و تعاملات

## Design Tokens
```css
:root {
  --accent: #B91C1C; /* light */
  --radius-card: 12px;
  --space-unit: 4px;
  --header-sticky: true; /* concept; implement as CSS class */
}
```
- سیستم Light/Dark/System با متغیرهای رنگی، متن/Border/Surface جدا؛ رنگ contrast dark بر اساس تست تعیین شود (از قرمز light بدون بررسی استفاده نشود).
- Bootstrap 5.3 RTL و LTR وابسته زبان؛ فونت فارسی Vazir؛ انگلیسی فونت خوانای متناسب؛ فقط نمایش command/code monospace.
- سایز تایپوگرافی fluid و عرض خوانش Markdown محدود؛ خط/فاصله استاندارد؛ حداقل CLS؛ تصاویر WebP responsive.

## Layout مشترک
- Header: لوگوی اصلی تصویری AM کاربر، بدون متن دامنه؛ navigation شش مورد؛ شفاف در بالا، sticky compact after scroll؛ dropdown زبان و Theme، بدون nav خدمات.
- Mobile drawer: FA از راست/EN از چپ؛ closed on backdrop, Escape, select; keyboard focus trap + restoration.
- Footer: یک ردیف copyright با سال جاری + آیکون لینک‌های غیرخالی از Settings؛ no privacy/instagram.
- Back to Top: تنها بعد از ۵۰۰px scroll، با smooth-scroll غیرفعال برای reduced motion؛ جلوگیری از برخورد با UI.
- Error: Terminal-style برای 404,410,500 با status حقیقی؛ متن دو زبان و بدون stacktrace؛ CTA Home.
- Breadcrumb: متن و separator کوچک؛ همه صفحات داخلی به‌جز Home؛ paths قابل کلیک به جز current.

## Homepage — رفتار دقیق
1. Hero CMD window: prompt/commands با Typewriter و نمایش مرحله‌ای تمام محتوا در **هر بار ورود/Refresh**؛ CTAها مرحله آخر؛ تصویر پروفایل مربع گرد شناور به‌معنای پنجره مستقل اما **بدون انیمیشن**؛ پس‌زمینه فنی کم‌رنگ؛ Text content واقعی و indexable.
2. Expertise: ۴ کارت ۲×۲ در دسکتاپ، mobile یک‌ستون؛ آیکون و tech badges؛ URL اگر مشخص شد کارت قابل کلیک، در غیر این صورت ساده.
3. Case Studies: سه کارت دستی، دسته/عنوان/خلاصه/تصویر/حداکثر ۳ Tag؛ بدون شرکت/سال/نقش.
4. Articles: سه جدیدترین article Published، کارت‌ها تاریخ localized/بازدید/دسته/خلاصه/۲ Tag، بدون زمان مطالعه.
5. Career: timeline عمودی دو شغل آخر با سه tech; anchor رزومه.
6. Services: چهار کارت ثابت دو در دو، غیرقابل کلیک.
7. About: معرفی کوتاه + سه آمار + CTA Resume؛ بدون portrait یا About page مستقل.
8. Contact CTA: عنوان/شرح/دکمه toggle inline form؛ نه Modal، نه terminal؛ success replaces form; input preserved on failure.
- تمام سکشن‌ها همیشه هستند؛ بی‌محتوا Empty State آیکون/پیام/CTA؛ Fade-In هنگام اولین viewport intersect؛ no-JS visible.

## Blog Archive
- Header title + search/filter bar (Category/Tag + Sort newest/oldest/most-viewed) پیش از cards؛ SSR form GET و query parameters پایدار.
- Grid desktop3/tablet2/mobile1؛ ۱۲ مقاله در صفحه؛ numbered pagination + prev/next، بدون count summary.
- Cards: Cover + category + title + summary + date + <=2 tags + total views؛ بدون author/read-time.
- Empty results: Search X icon، پیام، Clear Filters؛ Empty initial: link Home.

## Blog Detail
```text
Breadcrumb
Article Title
Date  ·  Reading Time  ·  Category
[Tag] [Tag] [Tag]
     [Centered cover with max-width and original aspect]
+------------------------------+---------------------+
| markdown headings/paragraphs | Sticky Sidebar      |
| Code, tables, images         | TOC, suggestions,   |
|                              | categories          |
+------------------------------+---------------------+
[LinkedIn] [Telegram] [Copy Link]  # end article
```
- Mobile: collapsible TOC **before** article, default closed؛ suggestions/categories **after** article؛ no separate footer Related section.
- sticky 3px reading progress directly below sticky Header, measured against `article` content rather than entire document.
- code: default dark code theme and line numbers, copy full code (without line labels), syntax highlighting; `>20` collapse to 20 first lines + expand/collapse; allow select normal code; preserve whitespace and horizontal scroll on block.
- Markdown tables: scroll only table container on narrow viewport؛ figures with optional centered caption separate from alt؛ images non-clickable; external links target=_blank + icon + rel=noopener noreferrer.
- reading time displayed detail only; date localized with Persian digits + Jalali for FA, Gregorian for EN.

## Projects
- `/fa/projects` and `/en/projects`: simple grid with no search/filter، ۹ cards/page، numbered pagination و URL `?page=N`؛ manual SortOrder per locale.
- Detail: single column, title, one hero cover, tech badges, role, full Markdown, optional Demo/GitHub؛ *only* Back To Projects CTA at bottom.

## Resume
- بازآفرینی ساختار و سبک PDF اصلی: Dark Teal صفحه، نوار عمودی Purple، برچسب‌های قسمتی Purple، پرتره در قاب لوزی/outline، خط جداکننده افقی؛ متون قابل انتخاب.
- فارسی RTL Vazir؛ انگلیسی LTR؛ مستقل از System Theme؛ موبایل rearrangement بدون horizontal overflow؛ Print/Download PDF routes fixed; جزئیات محتوایی با فایل `12-content-seed-and-resume.md` کنترل شود.

## Contact
- دسکتاپ دو ستون: راه‌های ارتباط و متن معرفی | فرم؛ موبایل زیرهم. required name/email/subject/message, optional phone؛ Google reCAPTCHA service availability fallback؛ async loading small؛ errors in place؛ success replaces form with localized editable thank you.

## Animation and accessibility
- Hover: cards lift 3–4px + stronger shadow; CSS `@media (hover:hover)`؛ focus-visible برای clickable cards؛ non-clickable Services cursor default.
- No full-screen loaders, no animate-on-route; Hero staged، Homepage sections fade-up 300–500ms one time/load؛ motion disabled reduced motion.
- WCAG 2.2 AA **target** with manual/automated checks: contrast, labels, focus, keyboard, touch target, screen-reader announcements, no focus trap errors.

## Frontend Tasks
- [x] T-FE-01: Tokens/Theme/RTL-LTR/typography/layout/Header/Footer/BackToTop.
- [x] T-FE-02: طراحی هشت بخش صفحهٔ اصلی و حالت خالی هر بخش در دو زبان. فرم فعال تماس در C04 تحویل می‌شود.
- [x] T-FE-03: Terminal stage animation, image card stationary, no-JS + reduced-motion fallback.
- [x] T-FE-04: Blog archive responsive search/filter/pagination و کارت‌ها.
- [x] T-FE-05: Blog detail: TOC sticky/mobile accordion, code blocks, figures, tables, sharing, progress.
- [x] T-FE-06: فهرست و جزئیات پروژه‌ها و بازآفرینی رزومهٔ دو زبان از PDFهای مرجع.
- [x] T-FE-07: Contact page + inline homepage form؛ validations, CAPTCHA UI, success.
- [x] T-FE-08: Error pages 404/410/500 و کنترل ناوبری کیبورد و برچسب‌های دسترس‌پذیری.
