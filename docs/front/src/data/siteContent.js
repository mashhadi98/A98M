// Independent, editable bilingual content repository (FA & EN)
// All texts, links, projects, articles, and resume items can be edited directly here.

export const ASSETS = {
  logo: '/assets/aistudio/logo_28d553be.png',
  portrait: '/src/assets/images/developer_portrait_1796284544831.jpg',
  caseDistributed: '/src/assets/images/case_study_distributed_1796284545052.jpg',
  caseCommerce: '/src/assets/images/case_study_commerce_1796284546227.jpg',
  caseRealtime: '/src/assets/images/case_study_realtime_1796284547096.jpg',
  articleArch: '/src/assets/images/article_architecture_1796284548376.jpg',
  articlePerf: '/src/assets/images/article_performance_1796284546770.jpg',
};

// Shared Contact & Social Settings (leave any URL empty '' to automatically hide its icon)
export const CONTACT_SETTINGS = {
  github: 'https://github.com/username',
  linkedin: 'https://linkedin.com/in/username',
  telegram: 'https://t.me/username',
  email: 'hello@example-portfolio.dev',
};

// Helper to create rich Markdown with >20-line code blocks, tables, figures, and external links
function buildRichArticleMarkdown(lang, topicTitle) {
  if (lang === 'fa') {
    return `
در طراحی سیستم‌های مقیاس‌پذیر برای **${topicTitle}**، مرز بین سادگی کد و پایداری عملیاتی اهمیت حیاتی دارد. بسیاری از تیم‌ها پیش از آن‌که گلوگاه‌های واقعی حافظه یا شبکه را اندازه‌گیری کنند، به سراغ پیچیدگی‌های زودرس می‌روند.

## چرا معماری ماژولار نقطه شروع بهتری است؟

زمانی که دامنه‌های کسب‌وکار در یک هسته ماژولار و با مرزهای شفاف قرار می‌گیرند، هزینه تغییر و دیباگ به شکل چشمگیری کاهش پیدا می‌کند. پیش از تفکیک سرویس‌ها، بهتر است قراردادهای داخلی و مدیریت تراکنش‌ها را تثبیت کنید.

> سادگی در طراحی به معنای نادیده گرفتن مقیاس‌پذیری نیست؛ بلکه به معنای حذف پیچیدگی‌هایی است که هنوز مسئله‌ای را حل نمی‌کنند.

## مقایسه الگوهای پیاده‌سازی در محیط عملیاتی

در جدول زیر تفاوت رویکردهای متداول از نظر تأخیر، هزینه نگهداری و پیچیدگی استقرار مقایسه شده است:

| الگوی معماری | میانگین تأخیر (ms) | پیچیدگی استقرار | مناسب برای | بازیابی خطا |
| --- | --- | --- | --- | --- |
| ماژولار یکپارچه | ۱۲ تا ۱۸ | پایین | تیم‌های ۲ تا ۱۲ نفر | تراکنش مستقیم SQL |
| رویدادمحور با صف پیام | ۲۵ تا ۴۵ | متوسط | پردازش‌های ناهمگام | الگوی Outbox و Retry |
| میکروسرویس توزیع‌شده | ۴۰ تا ۹۵ | بالا | سازمان‌های چندتیمی | Saga و Circuit Breaker |

## پیاده‌سازی الگوی Outbox بدون قفل طولانی

قطعه کد زیر یک نمونه تمیز و عملیاتی از پردازشگر پیام‌های خروجی را نشان می‌دهد که با مکانیزم قفل‌گذاری خوش‌بینانه و کنترل هم‌زمانی پیاده‌سازی شده است:

\`\`\`csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Architecture.Messaging
{
    public sealed class OutboxRelayWorker
    {
        private readonly IOutboxStore _store;
        private readonly IMessageBus _bus;
        private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(2);

        public OutboxRelayWorker(IOutboxStore store, IMessageBus bus)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        }

        public async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var batch = await _store.ClaimPendingBatchAsync(batchSize: 25, cancellationToken);
                if (batch.Count == 0)
                {
                    await Task.Delay(_pollInterval, cancellationToken);
                    continue;
                }

                foreach (var message in batch)
                {
                    try
                    {
                        await _bus.PublishAsync(message.Topic, message.Payload, cancellationToken);
                        await _store.MarkDispatchedAsync(message.Id, DateTimeOffset.UtcNow, cancellationToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        await _store.RecordFailureAsync(message.Id, ex.Message, cancellationToken);
                    }
                }
            }
        }
    }
}
\`\`\`

### نکات کلیدی در نظارت و پایش

- ثبت شاخص‌های دقیق در سطح درخواست و اندازه صف پیش از اعمال هر بهینه‌سازی.
- جداسازی مسیرهای خواندن پربازدید با استفاده از کش چندلایه و ابطال هدفمند.
- مطالعه مستندات رسمی [Microsoft Architecture Guides](https://learn.microsoft.com/en-us/dotnet/architecture/) برای بررسی الگوهای تکمیلی.

![نمای مفهومی جریان داده و معماری سیستم](${ASSETS.articleArch} "نمای معماری لایه‌ای و تفکیک مرزهای سیستم")
`;
  }

  return `
When designing maintainable systems around **${topicTitle}**, the boundary between code clarity and runtime resilience defines long-term velocity. Teams frequently adopt premature distributed complexity before measuring actual memory, lock contention, or I/O bottlenecks.

## Why Modular Boundaries Come First

Keeping domain modules well-isolated inside a cohesive deployment unit minimizes network serialization overhead while preserving strict ownership boundaries. You can always extract hot paths later once telemetry proves the need.

> Simplicity in architecture is not avoiding scale; it is refusing to pay for distributed failure modes until the workload genuinely demands them.

## Production Pattern Comparison

The table below contrasts common architectural styles across latency, operational overhead, and failure recovery:

| Architecture Pattern | Typical Latency (ms) | Ops Overhead | Best Suited For | Recovery Strategy |
| --- | --- | --- | --- | --- |
| Modular Monolith | 12 - 18 | Low | Teams of 2 - 12 engineers | Native ACID Transactions |
| Event-Driven Queue | 25 - 45 | Medium | Async background pipelines | Transactional Outbox |
| Distributed Microservices | 40 - 95 | High | Multi-team organizations | Saga & Circuit Breaker |

## Implementing a Non-Blocking Outbox Relay

Below is a clean production worker showing batched message claiming, idempotent dispatch, and safe failure recording without holding long database locks:

\`\`\`csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Architecture.Messaging
{
    public sealed class OutboxRelayWorker
    {
        private readonly IOutboxStore _store;
        private readonly IMessageBus _bus;
        private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(2);

        public OutboxRelayWorker(IOutboxStore store, IMessageBus bus)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        }

        public async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var batch = await _store.ClaimPendingBatchAsync(batchSize: 25, cancellationToken);
                if (batch.Count == 0)
                {
                    await Task.Delay(_pollInterval, cancellationToken);
                    continue;
                }

                foreach (var message in batch)
                {
                    try
                    {
                        await _bus.PublishAsync(message.Topic, message.Payload, cancellationToken);
                        await _store.MarkDispatchedAsync(message.Id, DateTimeOffset.UtcNow, cancellationToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        await _store.RecordFailureAsync(message.Id, ex.Message, cancellationToken);
                    }
                }
            }
        }
    }
}
\`\`\`

### Observability & Caching Checklist

- Measure p95 latency and allocation budgets before introducing extra caching layers.
- Keep read-heavy endpoints decoupled using explicit cache invalidation keys.
- Review the official [Microsoft .NET Architecture Guides](https://learn.microsoft.com/en-us/dotnet/architecture/) for reference implementations.

![Architectural concrete structure representing modular separation](${ASSETS.articleArch} "Conceptual structural alignment across service boundaries")
`;
}

export const SITE_CONTENT = {
  fa: {
    lang: 'fa',
    dir: 'rtl',
    htmlTitle: 'پورتفولیو و وبلاگ فنی | مهندس نرم‌افزار و معمار سیستم',
    metaDescription:
      'وب‌سایت شخصی و وبلاگ فنی دوزبانه؛ معرفی پروژه‌ها، تخصص‌ها، مقالات مهندسی نرم‌افزار، رزومه آنلاین و فرم تماس.',
    ui: {
      brandLabel: 'صفحه اصلی',
      skipToContent: 'پرش به محتوای اصلی',
      nav: {
        home: 'خانه',
        blog: 'بلاگ',
        projects: 'پروژه‌ها',
        resume: 'رزومه',
        about: 'درباره من',
        contact: 'تماس',
      },
      langSwitch: {
        label: 'زبان',
        fa: 'فارسی',
        en: 'English',
      },
      theme: {
        label: 'تم',
        light: 'روشن',
        dark: 'تاریک',
        system: 'سیستم',
      },
      mobileMenuOpen: 'باز کردن منو',
      mobileMenuClose: 'بستن منو',
      backToTop: 'بازگشت به بالا',
      copyright: `© ${new Date().getFullYear()} — تمامی حقوق محفوظ است. متن‌های نمونه قابل ویرایش.`,
      readMore: 'مطالعه بیشتر',
      viewDetails: 'مشاهده جزئیات',
      viewAllProjects: 'مشاهده همه پروژه‌ها',
      viewAllArticles: 'مشاهده همه مقالات',
      viewResume: 'مشاهده رزومه کامل',
      viewsLabel: 'بازدید',
      readTimeUnit: 'دقیقه مطالعه',
      copyCode: 'کپی کد',
      copiedCode: 'کپی شد',
      expandCode: 'نمایش کل کد',
      collapseCode: 'جمع‌کردن کد',
      tocTitle: 'فهرست مطالب',
      suggestedArticles: 'مقالات پیشنهادی',
      categoriesTitle: 'دسته‌بندی‌ها',
      shareTitle: 'اشتراک‌گذاری مقاله',
      shareLinkedin: 'لینکدین',
      shareTelegram: 'تلگرام',
      copyUrl: 'کپی لینک',
      copiedUrl: 'لینک کپی شد',
      backToProjects: 'بازگشت به فهرست پروژه‌ها',
      liveDemo: 'دموی آنلاین',
      sourceCode: 'کد منبع در گیت‌هاب',
      roleLabel: 'نقش:',
      techLabel: 'فناوری‌ها:',
      prevPage: 'قبلی',
      nextPage: 'بعدی',
      searchPlaceholder: 'جست‌وجو در عنوان، خلاصه و متن مقاله...',
      allCategories: 'همه دسته‌بندی‌ها',
      allTags: 'همه برچسب‌ها',
      sortNewest: 'جدیدترین',
      sortOldest: 'قدیمی‌ترین',
      sortMostViewed: 'پربازدیدترین',
      clearFilters: 'پاک‌کردن فیلترها',
      noBlogResultsTitle: 'مقاله‌ای با این فیلترها پیدا نشد',
      noBlogResultsDesc: 'عبارت جست‌وجو یا دسته‌بندی انتخاب‌شده را تغییر دهید تا مقالات بیشتری نمایش داده شوند.',
      emptySectionTitle: 'محتوایی برای نمایش ثبت نشده است',
      emptySectionDesc: 'این بخش آماده دریافت محتوای جدید از فایل داده‌های نمونه است.',
      backHome: 'بازگشت به صفحه اصلی',
      contactForm: {
        fullName: 'نام و نام خانوادگی *',
        email: 'ایمیل *',
        phone: 'شماره تماس (اختیاری)',
        subject: 'موضوع پیام *',
        message: 'متن پیام *',
        captchaLabel: 'کد امنیتی ۶ کاراکتری *',
        captchaPlaceholder: 'کد تصویر را وارد کنید',
        captchaRefresh: 'کد جدید',
        submit: 'ارسال پیام',
        submitting: 'در حال ارسال...',
        successTitle: 'پیام شما با موفقیت ثبت شد',
        successBody:
          'ممنون از پیام شما. درخواست شما با موفقیت دریافت شد و در کوتاه‌ترین زمان بررسی خواهد شد.',
        sendAnother: 'ارسال پیام جدید',
        errors: {
          fullName: 'لطفاً نام و نام خانوادگی خود را وارد کنید.',
          email: 'لطفاً یک نشانی ایمیل معتبر وارد کنید.',
          subject: 'موضوع پیام نمی‌تواند خالی باشد.',
          message: 'متن پیام باید حداقل ۱۰ کاراکتر باشد.',
          captcha: 'کد امنیتی واردشده مطابقت ندارد.',
        },
      },
      errors: {
        404: {
          code: '404 — NOT FOUND',
          title: 'صفحه مورد نظر پیدا نشد',
          desc: 'مسیر درخواستی وجود ندارد یا ممکن است به نشانی دیگری منتقل شده باشد.',
        },
        410: {
          code: '410 — GONE',
          title: 'این صفحه برای همیشه حذف شده است',
          desc: 'محتوای این نشانی به‌صورت دائمی از آرشیو خارج شده است.',
        },
        500: {
          code: '500 — APPLICATION ERROR',
          title: 'خطای غیرمنتظره در نمایش صفحه',
          desc: 'هنگام بارگذاری بخش درخواستی مشکلی رخ داد. لطفاً دوباره تلاش کنید.',
        },
      },
    },
    home: {
      hero: {
        windowTitle: 'developer-shell — zsh',
        prompt: 'dev@portfolio:~$',
        commands: [
          'whoami --role',
          'stack --primary ".NET / C# / Distributed Systems"',
        ],
        badge: 'پروفایل نمونه قابل ویرایش',
        headline: 'طراحی سیستم‌های بک‌اند مقیاس‌پذیر و معماری نرم‌افزار',
        subtitle:
          'توسعه‌دهنده ارشد نرم‌افزار با تمرکز بر معماری تمیز، سیستم‌های توزیع‌شده، بهینه‌سازی کارایی و ساخت سرویس‌های قابل اتکا برای کسب‌وکارهای در حال رشد.',
        highlights: ['معماری تمیز', 'سیستم‌های توزیع‌شده', 'بهینه‌سازی پایگاه داده'],
        primaryCta: { label: 'مشاهده رزومه', route: '/fa/resume/' },
        secondaryCta: { label: 'درباره من', route: '/fa/about/' },
        portraitCaption: 'مهندس نرم‌افزار و معمار بک‌اند',
        portraitAlt: 'تصویر پرتره توسعه‌دهنده',
      },
      sections: {
        expertise: {
          kicker: 'حوزه‌های تمرکز',
          title: 'تخصص‌های فنی',
          subtitle: 'مهارت‌های اصلی در طراحی معماری، پیاده‌سازی سرویس‌ها و تضمین کیفیت.',
        },
        caseStudies: {
          kicker: 'نمونه کارهای برگزیده',
          title: 'مطالعات موردی و پروژه‌ها',
          subtitle: 'مروری بر معماری، چالش‌های فنی و راه‌حل‌های پیاده‌سازی‌شده در پروژه‌های شاخص.',
        },
        articles: {
          kicker: 'یادداشت‌های مهندسی',
          title: 'تازه‌ترین مقالات فنی',
          subtitle: 'تجربه‌های عملی در زمینه معماری نرم‌افزار، کارایی سیستم‌ها و الگوهای طراحی.',
        },
        career: {
          kicker: 'تجربه حرفه‌ای',
          title: 'مسیر شغلی',
          subtitle: 'خلاصه‌ای از آخرین نقش‌های مهندسی و مسئولیت‌های کلیدی.',
        },
        services: {
          kicker: 'همکاری و مشاوره',
          title: 'خدمات تخصصی',
          subtitle: 'زمینه‌های قابل ارائه برای تیم‌های فنی و سازمان‌ها.',
        },
        about: {
          kicker: 'معرفی کوتاه',
          title: 'درباره من',
          bio: 'بیش از چند سال است که در طراحی و توسعه سامانه‌های سازمانی، APIهای پرترافیک و معماری‌های رویدادمحور فعالیت می‌کنم. اولویت من نوشتن کدهایی است که علاوه‌بر سرعت اجرا، برای تیم‌های فنی قابل نگهداری، شفاف و قابل تست باشند.',
          stats: [
            { value: '۹+', label: 'سال تجربه مهندسی نرم‌افزار' },
            { value: '.NET', label: 'تخصص اصلی اکوسیستم' },
            { value: '۳', label: 'حوزه صنعتی و سازمانی' },
          ],
          ctaLabel: 'مطالعه کامل رزومه',
        },
        contactCta: {
          kicker: 'شروع همکاری',
          title: 'پروژه یا فرصتی برای همکاری دارید؟',
          subtitle:
            'برای مشاوره معماری، توسعه سیستم‌های بک‌اند یا فرصت‌های شغلی می‌توانید همین‌جا پیام بفرستید.',
          toggleBtnLabel: 'ارسال پیام سریع',
          closeBtnLabel: 'بستن فرم',
        },
      },
      expertiseItems: [
        {
          icon: 'code',
          title: 'توسعه بک‌اند و API',
          summary:
            'طراحی و پیاده‌سازی سرویس‌های REST و gRPC با استانداردهای امنیتی، تست‌پذیری بالا و مستندات شفاف.',
          techs: ['ASP.NET Core', 'C#', 'gRPC'],
          url: '/fa/projects/',
        },
        {
          icon: 'layers',
          title: 'معماری نرم‌افزار',
          summary:
            'پیاده‌سازی معماری تمیز، طراحی دامنه‌محور (DDD) و ماژولارکردن سیستم‌های پیچیده بدون پیچیدگی اضافه.',
          techs: ['Clean Architecture', 'DDD', 'CQRS'],
          url: '/fa/blog/',
        },
        {
          icon: 'cpu',
          title: 'سیستم‌های توزیع‌شده',
          summary:
            'پردازش ناهمگام، تضمین تحویل پیام با الگوی Outbox و هماهنگی سرویس‌ها در بارهای ترافیکی بالا.',
          techs: ['RabbitMQ', 'Redis', 'SignalR'],
          url: '',
        },
        {
          icon: 'database',
          title: 'مهندسی و کارایی داده',
          summary:
            'مدل‌سازی دقیق رابطه‌ای، بهینه‌سازی کوئری‌ها، طراحی ایندکس و استراتژی‌های کش چندلایه.',
          techs: ['SQL Server', 'PostgreSQL', 'EF Core'],
          url: '',
        },
      ],
      careerItems: [
        {
          anchor: 'exp-1',
          role: 'توسعه‌دهنده ارشد بک‌اند',
          company: 'شرکت فناوری نمونه اول',
          period: '۱۴۰۳ – اکنون',
          summary:
            'طراحی معماری ماژولار سرویس‌های پردازش بلادرنگ، پیاده‌سازی صف پیام و کاهش ۴۰٪ زمان پاسخ‌دهی APIها.',
          techs: ['.NET 8', 'RabbitMQ', 'Redis'],
        },
        {
          anchor: 'exp-2',
          role: 'توسعه‌دهنده میان‌رده بک‌اند',
          company: 'مجموعه مهندسی نمونه دوم',
          period: '۱۴۰۱ – ۱۴۰۳',
          summary:
            'توسعه ماژول‌های هسته سیستم‌های سازمانی، پیاده‌سازی تست‌های یکپارچه و بهینه‌سازی کوئری‌های پایگاه داده.',
          techs: ['ASP.NET Core', 'SQL Server', 'xUnit'],
        },
      ],
      servicesItems: [
        {
          icon: 'code',
          title: 'توسعه اختصاصی بک‌اند',
          summary: 'ساخت هسته سرویس‌ها و APIهای مقیاس‌پذیر با تمرکز بر امنیت و پایداری بلندمدت.',
        },
        {
          icon: 'layers',
          title: 'بازطراحی معماری سیستم',
          summary: 'ارزیابی کدبیس فعلی، شناسایی گلوگاه‌ها و ارائه نقشه راه تدریجی برای ماژولارسازی.',
        },
        {
          icon: 'database',
          title: 'بهینه‌سازی کارایی و دیتابیس',
          summary: 'پروفایلینگ مصرف حافظه، اصلاح ایندکس‌ها و بهبود سرعت کوئری‌های پرتکرار.',
        },
        {
          icon: 'briefcase',
          title: 'مشاوره فنی و منتورینگ',
          summary: 'همراهی با تیم‌های مهندسی برای استقرار استانداردهای کدنویسی، تست و CI/CD.',
        },
      ],
    },
    projects: [
      {
        slug: 'distributed-telemetry-pipeline',
        counterpartSlug: 'distributed-telemetry-pipeline',
        featured: true,
        category: 'سیستم‌های توزیع‌شده',
        title: 'پلتفرم پردازش رویداد و پایش بلادرنگ',
        summary:
          'طراحی زیرساخت دریافت و پردازش هزاران رویداد در ثانیه با معماری بدون قفل، صف پیام و داشبورد وضعیت زنده.',
        techs: ['.NET 8', 'RabbitMQ', 'Redis'],
        allTechs: ['.NET 8', 'FastEndpoints', 'RabbitMQ', 'Redis', 'SignalR', 'SQL Server'],
        role: 'معمار نرم‌افزار و توسعه‌دهنده اصلی بک‌اند',
        cover: ASSETS.caseDistributed,
        coverAlt: 'تصویر مفهومی گره‌های توزیع‌شده و جریان داده',
        demoUrl: '',
        githubUrl: 'https://github.com/username/telemetry-pipeline-sample',
        bodyMarkdown: `
## چالش پروژه

در سامانه‌هایی که جریان مداوم رویداد از سرویس‌های متعدد دریافت می‌کنند، ثبت مستقیم در پایگاه داده رابطه‌ای باعث ایجاد صف و افت سرعت می‌شود. هدف این پروژه نمونه‌سازی یک مسیر دریافت با تأخیر پایین و پردازش دسته‌ای پایدار بود.

## راهکار معماری

از الگوی **Channel-based Buffering** در کنار صف پیام استفاده شد تا دریافت درخواست‌ها از پردازش تحلیلی جدا بماند. همچنین برای جلوگیری از پردازش تکراری، کلیدهای یکتا در Redis نگهداری می‌شوند.

| معیار کلیدی | پیش از بهینه‌سازی | پس از پیاده‌سازی |
| --- | --- | --- |
| نرخ پردازش (رویداد/ثانیه) | ۱٬۲۰۰ | ۱۴٬۵۰۰ |
| میانگین تأخیر API | ۱۸۵ ms | ۲۲ ms |
| مصرف حافظه در بار بالا | ۲.۴ GB | ۶۸۰ MB |
`,
      },
      {
        slug: 'modular-commerce-core',
        counterpartSlug: 'modular-commerce-core',
        featured: true,
        category: 'معماری سازمانی',
        title: 'هسته ماژولار مدیریت سفارش و موجودی',
        summary:
          'بازطراحی ماژول ثبت سفارش با الگوی DDD و تراکنش‌های سازگار برای جلوگیری از مغایرت موجودی در ترافیک اوج.',
        techs: ['C#', 'DDD', 'PostgreSQL'],
        allTechs: ['C#', 'Clean Architecture', 'DDD', 'PostgreSQL', 'EF Core', 'xUnit'],
        role: 'توسعه‌دهنده ارشد بک‌اند',
        cover: ASSETS.caseCommerce,
        coverAlt: 'چیدمان ماژول‌های معماری نرم‌افزار',
        demoUrl: 'https://example-portfolio.dev/demo/commerce',
        githubUrl: '',
        bodyMarkdown: `
## مسئله و اهداف

در فروش‌های ویژه هم‌زمان، رقابت بر سر موجودی کالاها منجر به بروز خطاهای هم‌زمانی می‌شد. نیاز بود بدون قفل‌گذاری سنگین، صحت موجودی تضمین شود.

## ساختار طراحی

دامنه سفارش و انبار در دو ماژول کاملاً مستقل ولی داخل یک فرآیند مستقر شدند و ارتباط بین آن‌ها از طریق رویدادهای دامنه و **Outbox Pattern** مدیریت شد.
`,
      },
      {
        slug: 'realtime-analytics-workspace',
        counterpartSlug: 'realtime-analytics-workspace',
        featured: true,
        category: 'کارایی و بلادرنگ',
        title: 'موتور تحلیل و همگام‌سازی گزارش‌های زنده',
        summary:
          'ساخت لایه تجمیع‌کننده گزارش‌ها با کشینگ هوشمند و ارسال تغییرات لحظه‌ای به کلاینت‌ها بدون فشار به دیتابیس اصلی.',
        techs: ['SignalR', 'gRPC', 'SQL Server'],
        allTechs: ['SignalR', 'gRPC', 'SQL Server', 'Dapper', 'IMemoryCache'],
        role: 'مهندس بک‌اند و بهینه‌سازی داده',
        cover: ASSETS.caseRealtime,
        coverAlt: 'نمایشگرهای مهندسی با گراف شبکه داده',
        demoUrl: '',
        githubUrl: 'https://github.com/username/realtime-sync-sample',
        bodyMarkdown: `
## خلاصه فنی

با انتقال محاسبات تجمیعی به جدول‌های خلاصه‌سازی زمان‌بندی‌شده و انتشار به‌روزرسانی‌های تفاضلی از طریق SignalR، تعداد کوئری‌های سنگین گزارش‌گیری بیش از ۸۰ درصد کاهش یافت.
`,
      },
      {
        slug: 'identity-gateway-service',
        counterpartSlug: '',
        featured: false,
        category: 'امنیت و دسترسی',
        title: 'درگاه یکپارچه احراز هویت و کنترل دسترسی',
        summary: 'طراحی سرویس متمرکز مدیریت توکن‌ها، نقش‌ها و ممیزی رخدادهای امنیتی برای سرویس‌های داخلی.',
        techs: ['OAuth 2.0', 'JWT', 'RBAC'],
        allTechs: ['OAuth 2.0', 'OIDC', 'JWT', 'RBAC', '.NET 8'],
        role: 'توسعه‌دهنده بک‌اند',
        cover: '',
        svgLabel: 'AUTH // GATEWAY',
        coverAlt: 'نمودار درگاه احراز هویت',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## توضیح پروژه\nپیاده‌سازی چرخه چرخش توکن‌ها و محدودسازی نرخ درخواست در لبه سیستم.',
      },
      {
        slug: 'document-indexing-engine',
        counterpartSlug: '',
        featured: false,
        category: 'جست‌وجو و داده',
        title: 'موتور نمایه‌سازی و جست‌وجوی اسناد فنی',
        summary: 'توسعه پایپلاین پردازش متن فارسی و رتبه‌بندی نتایج جست‌وجو با پشتیبانی از هم‌ریشه‌یابی.',
        techs: ['Full-Text', 'SQL Server', 'C#'],
        allTechs: ['Full-Text Search', 'SQL Server', 'C#', 'Minimal API'],
        role: 'مهندس نرم‌افزار',
        cover: '',
        svgLabel: 'INDEX // SEARCH',
        coverAlt: 'موتور نمایه‌سازی متون',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## توضیح پروژه\nبهینه‌سازی توکن‌سازی متون فارسی و کاهش زمان جست‌وجو به زیر ۳۰ میلی‌ثانیه.',
      },
      {
        slug: 'multi-tenant-billing-api',
        counterpartSlug: '',
        featured: false,
        category: 'معماری سازمانی',
        title: 'سرویس صدور صورتحساب چندمستاجره',
        summary: 'طراحی مدل جداسازی داده‌های مالی مشتریان و تولید خودکار گزارش‌های دوره‌ای.',
        techs: ['Multi-Tenancy', 'EF Core', 'xUnit'],
        allTechs: ['Multi-Tenancy', 'EF Core', 'SQL Server', 'xUnit'],
        role: 'توسعه‌دهنده ارشد',
        cover: '',
        svgLabel: 'BILLING // TENANT',
        coverAlt: 'سرویس صورتحساب',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## توضیح پروژه\nایزوله‌سازی امن کوئری‌ها با Global Query Filters و تست‌های یکپارچه.',
      },
      {
        slug: 'webhook-delivery-dispatcher',
        counterpartSlug: '',
        featured: false,
        category: 'سیستم‌های توزیع‌شده',
        title: 'سرویس ارسال و بازتلاش هوشمند وب‌هوک‌ها',
        summary: 'مدیریت ارسال مطمئن رویدادها به سرویس‌های بیرونی با الگوریتم Exponential Backoff.',
        techs: ['Worker', 'HTTP/2', 'Polly'],
        allTechs: ['BackgroundService', 'HTTP/2', 'Polly', 'Redis'],
        role: 'مهندس بک‌اند',
        cover: '',
        svgLabel: 'WEBHOOK // RELAY',
        coverAlt: 'سرویس ارسال وب‌هوک',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## توضیح پروژه\nکنترل مدار باز (Circuit Breaker) برای دامنه‌های ناپایدار.',
      },
      {
        slug: 'automated-media-pipeline',
        counterpartSlug: '',
        featured: false,
        category: 'کارایی و رسانه',
        title: 'پایپلاین تبدیل و بهینه‌سازی تصاویر وب',
        summary: 'تبدیل خودکار تصاویر ورودی به فرمت WebP در ابعاد واکنش‌گرا با اعتبارسنجی بایتی فایل.',
        techs: ['ImageSharp', 'WebP', 'Security'],
        allTechs: ['ImageSharp', 'WebP', 'Magic Bytes Validation'],
        role: 'توسعه‌دهنده نرم‌افزار',
        cover: '',
        svgLabel: 'MEDIA // WEBP',
        coverAlt: 'پایپلاین بهینه‌سازی تصویر',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## توضیح پروژه\nجلوگیری از حملات فایل مخرب و تولید خودکار سایزهای ریسپانسیو.',
      },
      {
        slug: 'audit-trail-collector',
        counterpartSlug: '',
        featured: false,
        category: 'امنیت و دسترسی',
        title: 'سامانه ثبت و ممیزی تغییرات داده',
        summary: 'ردیابی خودکار تغییرات موجودیت‌های حساس در سطح دیتابیس بدون تغییر در منطق سرویس‌ها.',
        techs: ['Interceptors', 'JSON', 'SQL'],
        allTechs: ['EF Core Interceptors', 'System.Text.Json', 'SQL Server'],
        role: 'معمار سیستم',
        cover: '',
        svgLabel: 'AUDIT // LOGS',
        coverAlt: 'سامانه ممیزی تغییرات',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## توضیح پروژه\nثبت ساختاریافته تاریخچه تغییرات برای گزارش‌های انطباق سازمانی.',
      },
      {
        slug: 'rate-limiter-middleware',
        counterpartSlug: '',
        featured: false,
        category: 'کارایی و امنیت',
        title: 'میدل‌ویر محدودکننده نرخ درخواست توزیع‌شده',
        summary: 'پیاده‌سازی الگوریتم Sliding Window روی Redis برای محافظت از APIهای عمومی.',
        techs: ['Redis', 'Lua', 'ASP.NET'],
        allTechs: ['Redis', 'Lua Scripts', 'ASP.NET Core'],
        role: 'مهندس بک‌اند',
        cover: '',
        svgLabel: 'EDGE // LIMITER',
        coverAlt: 'محدودکننده نرخ درخواست',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## توضیح پروژه\nاجرای اتمیک شمارنده‌های پنجره لغزان بدون ایجاد Race Condition.',
      },
    ],
    articles: [
      {
        slug: 'clean-architecture-modular-boundaries',
        counterpartSlug: 'clean-architecture-modular-boundaries',
        category: 'معماری نرم‌افزار',
        categorySlug: 'architecture',
        title: 'طراحی مرزهای ماژولار در معماری تمیز بدون پیچیدگی اضافه',
        summary:
          'چگونه بدون ایجاد لایه‌های انتزاعی بی‌استفاده، دامنه‌های کسب‌وکار را طوری جدا کنیم که تغییر و تست‌پذیری ساده بماند.',
        dateIso: '2026-11-28',
        dateFormatted: '۷ آذر ۱۴۰۵',
        readTimeMinutes: '۶',
        views: 1420,
        tags: [
          { name: 'معماری تمیز', slug: 'clean-architecture' },
          { name: 'CQRS', slug: 'cqrs' },
          { name: '.NET', slug: 'dotnet' },
        ],
        cover: ASSETS.articleArch,
        coverAlt: 'ساختار بتنی با خطوط هندسی تمیز',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'مرزهای ماژولار در معماری تمیز'),
      },
      {
        slug: 'high-throughput-ef-core-optimization',
        counterpartSlug: 'high-throughput-ef-core-optimization',
        category: 'کارایی و پایگاه داده',
        categorySlug: 'performance',
        title: 'بهینه‌سازی کوئری‌ها و کاهش تخصیص حافظه در EF Core',
        summary:
          'تکنیک‌های عملی برای حذف مشکل N+1، استفاده درست از Projection، Compiled Queries و مدیریت ایندکس‌ها در SQL Server.',
        dateIso: '2026-11-15',
        dateFormatted: '۲۴ آبان ۱۴۰۵',
        readTimeMinutes: '۸',
        views: 2180,
        tags: [
          { name: 'EF Core', slug: 'ef-core' },
          { name: 'SQL Server', slug: 'sql-server' },
          { name: 'کارایی', slug: 'performance' },
        ],
        cover: ASSETS.articlePerf,
        coverAlt: 'قطعه فلزی مهندسی‌شده با نورپردازی دقیق',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'بهینه‌سازی کوئری در EF Core'),
      },
      {
        slug: 'resilient-outbox-pattern-guide',
        counterpartSlug: 'resilient-outbox-pattern-guide',
        category: 'سیستم‌های توزیع‌شده',
        categorySlug: 'distributed-systems',
        title: 'راهنمای عملی پیاده‌سازی الگوی Outbox در سیستم‌های رویدادمحور',
        summary:
          'بررسی چالش‌های دوگانگی نوشتن در دیتابیس و صف پیام، و روش‌های جلوگیری از ازدست‌رفتن یا ارسال تکراری رویدادها.',
        dateIso: '2026-11-02',
        dateFormatted: '۱۱ آبان ۱۴۰۵',
        readTimeMinutes: '۷',
        views: 1895,
        tags: [
          { name: 'RabbitMQ', slug: 'rabbitmq' },
          { name: 'الگوهای طراحی', slug: 'patterns' },
        ],
        cover: ASSETS.caseDistributed,
        coverAlt: 'نمودار گره‌های توزیع‌شده',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'الگوی Outbox در سیستم‌های رویدادمحور'),
      },
      {
        slug: 'caching-invalidation-strategies',
        counterpartSlug: '',
        category: 'کارایی و پایگاه داده',
        categorySlug: 'performance',
        title: 'استراتژی‌های ابطال کش در برنامه‌های وب پرترافیک',
        summary: 'مقایسه Cache-Aside، تگ‌گذاری کلیدها و جلوگیری از پدیده Cache Stampede.',
        dateIso: '2026-10-20',
        dateFormatted: '۲۸ مهر ۱۴۰۵',
        readTimeMinutes: '۵',
        views: 940,
        tags: [{ name: 'Redis', slug: 'redis' }, { name: 'کارایی', slug: 'performance' }],
        cover: '',
        svgLabel: 'CACHE // STRATEGY',
        coverAlt: 'نمودار کش چندلایه',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'استراتژی‌های ابطال کش'),
      },
      {
        slug: 'structured-logging-production',
        counterpartSlug: '',
        category: 'عملیات و استقرار',
        categorySlug: 'devops',
        title: 'ثبت لاگ ساختاریافته بدون افشای داده‌های حساس کاربران',
        summary: 'اصول Redaction خودکار فیلدهای محرمانه، چرخش فایل لاگ و ردیابی درخواست‌ها.',
        dateIso: '2026-10-08',
        dateFormatted: '۱۶ مهر ۱۴۰۵',
        readTimeMinutes: '۵',
        views: 760,
        tags: [{ name: 'امنیت', slug: 'security' }, { name: '.NET', slug: 'dotnet' }],
        cover: '',
        svgLabel: 'LOGS // PII-SAFE',
        coverAlt: 'لاگ ساختاریافته',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'ثبت لاگ ساختاریافته'),
      },
      {
        slug: 'zero-downtime-schema-migrations',
        counterpartSlug: '',
        category: 'کارایی و پایگاه داده',
        categorySlug: 'performance',
        title: 'مهاجرت امن پایگاه داده بدون توقف سرویس در محیط تولید',
        summary: 'الگوی Expand and Contract برای تغییر نام ستون‌ها و ایندکس‌گذاری غیرقفل‌کننده.',
        dateIso: '2026-09-25',
        dateFormatted: '۳ مهر ۱۴۰۵',
        readTimeMinutes: '۶',
        views: 1120,
        tags: [{ name: 'SQL Server', slug: 'sql-server' }],
        cover: '',
        svgLabel: 'DB // MIGRATIONS',
        coverAlt: 'مهاجرت پایگاه داده',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'مهاجرت امن پایگاه داده'),
      },
      {
        slug: 'grpc-vs-rest-internal-services',
        counterpartSlug: '',
        category: 'معماری نرم‌افزار',
        categorySlug: 'architecture',
        title: 'چه زمانی برای ارتباط بین سرویس‌ها gRPC را به REST ترجیح دهیم؟',
        summary: 'تحلیل عملکرد Protobuf، مدیریت قراردادها و محدودیت‌های مرورگر.',
        dateIso: '2026-09-10',
        dateFormatted: '۱۹ شهریور ۱۴۰۵',
        readTimeMinutes: '۶',
        views: 830,
        tags: [{ name: 'gRPC', slug: 'grpc' }, { name: 'معماری تمیز', slug: 'clean-architecture' }],
        cover: '',
        svgLabel: 'RPC // CONTRACTS',
        coverAlt: 'مقایسه gRPC و REST',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'مقایسه gRPC و REST'),
      },
      {
        slug: 'idempotent-http-apis-design',
        counterpartSlug: '',
        category: 'سیستم‌های توزیع‌شده',
        categorySlug: 'distributed-systems',
        title: 'طراحی APIهای Idempotent برای مدیریت امن بازتلاش‌های شبکه',
        summary: 'چگونه با شناسه یکتای درخواست و ایندکس‌های دیتابیس از ثبت تکراری جلوگیری کنیم.',
        dateIso: '2026-08-29',
        dateFormatted: '۷ شهریور ۱۴۰۵',
        readTimeMinutes: '۷',
        views: 1340,
        tags: [{ name: 'الگوهای طراحی', slug: 'patterns' }, { name: 'SQL Server', slug: 'sql-server' }],
        cover: '',
        svgLabel: 'HTTP // IDEMPOTENCY',
        coverAlt: 'طراحی APIهای پایدار',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'طراحی APIهای Idempotent'),
      },
      {
        slug: 'integration-testing-real-database',
        counterpartSlug: '',
        category: 'تست و کیفیت',
        categorySlug: 'testing',
        title: 'نوشتن تست‌های یکپارچه واقعی به جای Mock کردن بیش از حد دیتابیس',
        summary: 'چرا تست با دیتابیس واقعی باگ‌های تراکنش و ایندکس را بسیار دقیق‌تر کشف می‌کند.',
        dateIso: '2026-08-14',
        dateFormatted: '۲۳ مرداد ۱۴۰۵',
        readTimeMinutes: '۵',
        views: 690,
        tags: [{ name: 'تست', slug: 'testing' }, { name: 'EF Core', slug: 'ef-core' }],
        cover: '',
        svgLabel: 'TEST // INTEGRATION',
        coverAlt: 'تست یکپارچه',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'تست‌های یکپارچه واقعی'),
      },
      {
        slug: 'securing-file-uploads-pipeline',
        counterpartSlug: '',
        category: 'عملیات و استقرار',
        categorySlug: 'devops',
        title: 'چک‌لیست امنیتی پذیرش و پردازش تصاویر در بک‌اند',
        summary: 'فراتر از بررسی Content-Type: بررسی بایت‌های امضا، ابعاد تصویر و بازنویسی امن خروجی.',
        dateIso: '2026-08-01',
        dateFormatted: '۱۰ مرداد ۱۴۰۵',
        readTimeMinutes: '۶',
        views: 985,
        tags: [{ name: 'امنیت', slug: 'security' }],
        cover: '',
        svgLabel: 'UPLOAD // HARDENING',
        coverAlt: 'امنیت آپلود تصویر',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'امنیت پردازش تصویر'),
      },
      {
        slug: 'rate-limiting-patterns-dotnet',
        counterpartSlug: '',
        category: 'عملیات و استقرار',
        categorySlug: 'devops',
        title: 'محدودسازی نرخ درخواست برای محافظت از فرم‌ها و Endpointهای عمومی',
        summary: 'بررسی تفاوت Fixed Window، Sliding Window و Token Bucket در ترافیک واقعی.',
        dateIso: '2026-07-18',
        dateFormatted: '۲۷ تیر ۱۴۰۵',
        readTimeMinutes: '۵',
        views: 720,
        tags: [{ name: 'امنیت', slug: 'security' }, { name: 'Redis', slug: 'redis' }],
        cover: '',
        svgLabel: 'RATE // PROTECTION',
        coverAlt: 'محدودسازی نرخ درخواست',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'محدودسازی نرخ درخواست'),
      },
      {
        slug: 'clean-markdown-sanitization-web',
        counterpartSlug: '',
        category: 'معماری نرم‌افزار',
        categorySlug: 'architecture',
        title: 'تبدیل و پاک‌سازی امن Markdown در صفحات محتوامحور',
        summary: 'جلوگیری از حملات XSS در محتوای فنی همراه با پشتیبانی از جدول‌ها و بلوک کد.',
        dateIso: '2026-07-04',
        dateFormatted: '۱۳ تیر ۱۴۰۵',
        readTimeMinutes: '۴',
        views: 610,
        tags: [{ name: 'امنیت', slug: 'security' }, { name: 'معماری تمیز', slug: 'clean-architecture' }],
        cover: '',
        svgLabel: 'HTML // SANITIZE',
        coverAlt: 'پاک‌سازی محتوای متنی',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'پاک‌سازی امن Markdown'),
      },
      {
        slug: 'graceful-shutdown-background-workers',
        counterpartSlug: '',
        category: 'سیستم‌های توزیع‌شده',
        categorySlug: 'distributed-systems',
        title: 'توقف ایمن سرویس‌های پس‌زمینه هنگام به‌روزرسانی سرور',
        summary: 'مدیریت CancellationToken و تکمیل تراکنش‌های در حال اجرا پیش از بسته شدن فرآیند.',
        dateIso: '2026-06-21',
        dateFormatted: '۳۱ خرداد ۱۴۰۵',
        readTimeMinutes: '۵',
        views: 540,
        tags: [{ name: '.NET', slug: 'dotnet' }, { name: 'الگوهای طراحی', slug: 'patterns' }],
        cover: '',
        svgLabel: 'WORKER // SHUTDOWN',
        coverAlt: 'توقف ایمن سرویس',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'توقف ایمن سرویس‌های پس‌زمینه'),
      },
      {
        slug: 'seo-technical-foundations-bilingual',
        counterpartSlug: '',
        category: 'عملیات و استقرار',
        categorySlug: 'devops',
        title: 'اصول فنی سئو برای وب‌سایت‌های دوزبانه فارسی و انگلیسی',
        summary: 'نکات کلیدی درباره Canonical، ریدایرکت ۳۰۱ بدون زنجیره، کد ۴۱۰ و ساختار Hreflang.',
        dateIso: '2026-06-05',
        dateFormatted: '۱۵ خرداد ۱۴۰۵',
        readTimeMinutes: '۶',
        views: 890,
        tags: [{ name: 'معماری تمیز', slug: 'clean-architecture' }],
        cover: '',
        svgLabel: 'SEO // BILINGUAL',
        coverAlt: 'سئو دوزبانه',
        bodyMarkdown: buildRichArticleMarkdown('fa', 'اصول فنی سئو دوزبانه'),
      },
    ],
    blogPage: {
      title: 'وبلاگ و یادداشت‌های فنی',
      subtitle: 'مقالات تخصصی درباره معماری نرم‌افزار، بهینه‌سازی سیستم‌ها و تجربه‌های عملی توسعه.',
    },
    projectsPage: {
      title: 'پروژه‌ها و مطالعات موردی',
      subtitle: 'فهرست پروژه‌های نمونه با تمرکز بر معماری سیستم، چالش‌های فنی و دستاوردهای مهندسی.',
    },
    contactPage: {
      title: 'تماس و شروع همکاری',
      subtitle: 'برای مشاوره معماری، توسعه پروژه‌های نرم‌افزاری یا طرح پرسش فنی با من در ارتباط باشید.',
      introTitle: 'راه‌های ارتباط مستقیم',
      introText:
        'پاسخ پیام‌ها معمولاً ظرف ۲۴ تا ۴۸ ساعت کاری ارسال می‌شود. می‌توانید از طریق فرم مقابل یا لینک‌های مستقیم زیر اقدام کنید.',
    },
    aboutPage: {
      title: 'درباره من و فلسفه مهندسی',
      subtitle: 'نگاهی به مسیر حرفه‌ای، ارزش‌های طراحی نرم‌افزار و رویکرد من در ساخت سیستم‌های پایدار.',
      leadHeading: 'ساخت نرم‌افزار قابل اتکا، ساده و خوانا',
      paragraphs: [
        'در طول سال‌های فعالیت خود در مهندسی نرم‌افزار، بیشترین تمرکز من بر طراحی سیستم‌های بک‌اند مقیاس‌پذیر، یکپارچه‌سازی سرویس‌های سازمانی و بهبود کارایی پایگاه‌های داده بوده است.',
        'باور دارم بهترین معماری آن است که علاوه‌بر پاسخ‌گویی به نیازهای امروز کسب‌وکار، تغییر و توسعه آن در ماه‌های آینده برای اعضای تیم کم‌هزینه و شفاف باشد.',
      ],
      principlesTitle: 'اصول کاری من',
      principles: [
        {
          icon: 'layers',
          title: 'سادگی پیش از توزیع‌شدگی',
          desc: 'شروع با مرزهای ماژولار شفاف و پرهیز از پیچیدگی شبکه تا زمانی که داده‌های واقعی آن را توجیه کنند.',
        },
        {
          icon: 'cpu',
          title: 'کارایی قابل اندازه‌گیری',
          desc: 'تصمیم‌گیری بر پایه پروفایلینگ حافظه، زمان پاسخ و کوئری‌های واقعی به جای حدس و گمان.',
        },
        {
          icon: 'bookOpen',
          title: 'مستندسازی و انتقال دانش',
          desc: 'تولید کد خودتوصیف‌گر، قراردادهای روشن API و همراهی فعال با تیم مهندسی.',
        },
      ],
      moreAboutBtn: 'آشنایی بیشتر با من',
      contactBtn: 'شروع گفت‌وگو',
    },
    resume: {
      pageTitle: 'رزومه حرفه‌ای',
      pageLead: 'نمای تعاملی رزومه منطبق با نسخه چاپی؛ قابلیت انتخاب متن و چاپ مستقیم.',
      printBtn: 'چاپ رزومه',
      downloadBtn: 'دریافت فایل PDF',
      downloadNotice: 'نسخه چاپی از طریق پنجره چاپ مرورگر قابل ذخیره به‌عنوان PDF است.',
      fullName: 'علی مشهدی (نمونه قابل ویرایش)',
      roleTitle: 'مهندس ارشد نرم‌افزار و معمار سیستم‌های بک‌اند',
      summaryBadge: 'خلاصه حرفه‌ای',
      summaryText:
        'توسعه‌دهنده باتجربه در طراحی و پیاده‌سازی سامانه‌های سازمانی، APIهای پرترافیک و معماری‌های رویدادمحور بر پایه اکوسیستم .NET. متمرکز بر کد تمیز، بهینه‌سازی پایگاه داده و تحویل پایدار محصول.',
      experienceBadge: 'سوابق شغلی',
      educationBadge: 'تحصیلات',
      skillsBadge: 'مهارت‌های فنی',
      languagesBadge: 'زبان‌ها',
      contactBadge: 'اطلاعات تماس',
      experiences: [
        {
          anchor: 'exp-1',
          role: 'توسعه‌دهنده ارشد بک‌اند',
          company: 'شرکت فناوری نمونه اول',
          period: '۱۴۰۳ – اکنون',
          bullets: [
            'طراحی و پیاده‌سازی معماری ماژولار سرویس‌های هسته بر پایه .NET 8 و الگوهای CQRS.',
            'راه‌اندازی صف پیام و الگوی Outbox برای پردازش مطمئن رویدادهای بلادرنگ.',
            'بهینه‌سازی کوئری‌های پرتکرار و کاهش ۴۰ درصدی تأخیر در زمان اوج ترافیک.',
          ],
        },
        {
          anchor: 'exp-2',
          role: 'توسعه‌دهنده میان‌رده بک‌اند',
          company: 'مجموعه مهندسی نمونه دوم',
          period: '۱۴۰۱ – ۱۴۰۳',
          bullets: [
            'توسعه ماژول‌های فروش و مدیریت موجودی با رویکرد DDD و تست‌های یکپارچه خودکار.',
            'پیاده‌سازی کنترل دسترسی نقش‌محور و یکپارچه‌سازی درگاه‌های سرویس بیرونی.',
          ],
        },
        {
          anchor: 'exp-3',
          role: 'توسعه‌دهنده نرم‌افزار',
          company: 'واحد تحقیق و توسعه نمونه سوم',
          period: '۱۳۹۹ – ۱۴۰۱',
          bullets: [
            'توسعه سامانه‌های ارزیابی عملکرد و گزارش‌گیری سازمانی با SQL Server و ASP.NET Core.',
            'بازنویسی سرویس‌های قدیمی و افزایش پوشش تست‌های واحد در ماژول‌های مالی.',
          ],
        },
      ],
      education: [
        {
          degree: 'کارشناسی مهندسی کامپیوتر — نرم‌افزار',
          school: 'دانشگاه / موسسه آموزش عالی نمونه',
          period: '۱۳۹۵ – ۱۳۹۸',
        },
      ],
      skillGroups: [
        { label: 'زبان و فریم‌ورک', value: 'C# · .NET 8/10 · ASP.NET Core · Minimal APIs' },
        { label: 'معماری و الگوها', value: 'Clean Architecture · DDD · CQRS · Outbox' },
        { label: 'داده و کشینگ', value: 'SQL Server · PostgreSQL · EF Core · Redis' },
        { label: 'پیام‌رسانی و بلادرنگ', value: 'RabbitMQ · MassTransit · SignalR · gRPC' },
        { label: 'کیفیت و استقرار', value: 'xUnit · Docker · CI/CD · IIS / Linux' },
      ],
      languages: [
        { name: 'فارسی', level: 'زبان مادری' },
        { name: 'انگلیسی', level: 'تسلط فنی و مکالمه حرفه‌ای' },
      ],
    },
  },

  en: {
    lang: 'en',
    dir: 'ltr',
    htmlTitle: 'Personal Portfolio & Technical Blog | Software Architect',
    metaDescription:
      'Bilingual software engineer portfolio featuring backend architecture case studies, technical articles, interactive resume, and direct contact.',
    ui: {
      brandLabel: 'Home',
      skipToContent: 'Skip to main content',
      nav: {
        home: 'Home',
        blog: 'Blog',
        projects: 'Projects',
        resume: 'Resume',
        about: 'About Me',
        contact: 'Contact',
      },
      langSwitch: {
        label: 'Language',
        fa: 'فارسی',
        en: 'English',
      },
      theme: {
        label: 'Theme',
        light: 'Light',
        dark: 'Dark',
        system: 'System',
      },
      mobileMenuOpen: 'Open menu',
      mobileMenuClose: 'Close menu',
      backToTop: 'Back to top',
      copyright: `© ${new Date().getFullYear()} — All rights reserved. Editable sample portfolio.`,
      readMore: 'Read article',
      viewDetails: 'View case study',
      viewAllProjects: 'View all projects',
      viewAllArticles: 'View all articles',
      viewResume: 'View full resume',
      viewsLabel: 'views',
      readTimeUnit: 'min read',
      copyCode: 'Copy',
      copiedCode: 'Copied',
      expandCode: 'Expand code',
      collapseCode: 'Collapse code',
      tocTitle: 'Table of Contents',
      suggestedArticles: 'Suggested Articles',
      categoriesTitle: 'Categories',
      shareTitle: 'Share this article',
      shareLinkedin: 'LinkedIn',
      shareTelegram: 'Telegram',
      copyUrl: 'Copy link',
      copiedUrl: 'Link copied',
      backToProjects: 'Back to Projects',
      liveDemo: 'Live Demo',
      sourceCode: 'GitHub Repository',
      roleLabel: 'Role:',
      techLabel: 'Stack:',
      prevPage: 'Previous',
      nextPage: 'Next',
      searchPlaceholder: 'Search title, summary, or article body...',
      allCategories: 'All Categories',
      allTags: 'All Tags',
      sortNewest: 'Newest',
      sortOldest: 'Oldest',
      sortMostViewed: 'Most Viewed',
      clearFilters: 'Clear filters',
      noBlogResultsTitle: 'No matching articles found',
      noBlogResultsDesc: 'Try adjusting your search query, category, or tag filters.',
      emptySectionTitle: 'No items published yet',
      emptySectionDesc: 'This section is ready for content from the editable data configuration.',
      backHome: 'Back to Home',
      contactForm: {
        fullName: 'Full Name *',
        email: 'Email Address *',
        phone: 'Phone (Optional)',
        subject: 'Subject *',
        message: 'Message *',
        captchaLabel: '6-Character Security Code *',
        captchaPlaceholder: 'Enter the code shown',
        captchaRefresh: 'Refresh code',
        submit: 'Send Message',
        submitting: 'Sending...',
        successTitle: 'Message received successfully',
        successBody:
          'Thank you for reaching out. Your message has been recorded and will be reviewed shortly.',
        sendAnother: 'Send another message',
        errors: {
          fullName: 'Please enter your full name.',
          email: 'Please provide a valid email address.',
          subject: 'Please enter a subject.',
          message: 'Message must be at least 10 characters.',
          captcha: 'Security code does not match.',
        },
      },
      errors: {
        404: {
          code: '404 — NOT FOUND',
          title: 'Page could not be found',
          desc: 'The requested route does not exist or may have been moved.',
        },
        410: {
          code: '410 — GONE',
          title: 'This resource has been permanently removed',
          desc: 'The requested URL is no longer available in the archive.',
        },
        500: {
          code: '500 — APPLICATION ERROR',
          title: 'Unexpected rendering error',
          desc: 'Something went wrong while loading this view. Please try again.',
        },
      },
    },
    home: {
      hero: {
        windowTitle: 'developer-shell — zsh',
        prompt: 'dev@portfolio:~$',
        commands: [
          'whoami --role',
          'stack --primary ".NET / C# / Distributed Systems"',
        ],
        badge: 'Editable Sample Profile',
        headline: 'Architecting Resilient Backend Systems & High-Throughput APIs',
        subtitle:
          'Senior software engineer focused on clean modular architecture, distributed messaging, database performance, and dependable backend platforms for growing engineering teams.',
        highlights: ['Clean Architecture', 'Distributed Systems', 'Database Performance'],
        primaryCta: { label: 'Connect on LinkedIn', url: CONTACT_SETTINGS.linkedin },
        secondaryCta: { label: 'About Me', route: '/en/about/' },
        portraitCaption: 'Backend Architect & Engineer',
        portraitAlt: 'Developer studio portrait',
      },
      sections: {
        expertise: {
          kicker: 'Core Capabilities',
          title: 'Technical Expertise',
          subtitle: 'Focused engineering disciplines across system design, runtime performance, and reliability.',
        },
        caseStudies: {
          kicker: 'Selected Work',
          title: 'Case Studies',
          subtitle: 'Architectural breakdowns of production-grade backend systems and data pipelines.',
        },
        articles: {
          kicker: 'Engineering Notes',
          title: 'Featured Articles',
          subtitle: 'Deep dives on clean architecture, distributed patterns, and SQL performance.',
        },
        career: {
          kicker: 'Experience',
          title: 'Career Journey',
          subtitle: 'Recent engineering leadership and backend delivery roles.',
        },
        services: {
          kicker: 'Consulting & Delivery',
          title: 'Services',
          subtitle: 'Ways I help product teams ship resilient software.',
        },
        about: {
          kicker: 'Background',
          title: 'About Me',
          bio: 'Over the past decade I have built enterprise backends, high-throughput APIs, and event-driven services. My focus is shipping code that remains fast under load and genuinely pleasant for teams to maintain.',
          stats: [
            { value: '9+', label: 'Years Engineering Experience' },
            { value: '.NET', label: 'Primary Runtime Stack' },
            { value: '3', label: 'Industries Delivered' },
          ],
          ctaLabel: 'View Full Resume',
        },
        contactCta: {
          kicker: 'Get in Touch',
          title: 'Planning a backend system or technical consultation?',
          subtitle:
            'Open the inline form below to discuss architecture reviews, backend delivery, or remote collaboration.',
          toggleBtnLabel: 'Open Contact Form',
          closeBtnLabel: 'Close Form',
        },
      },
      expertiseItems: [
        {
          icon: 'code',
          title: 'Backend & API Engineering',
          summary:
            'Designing low-latency REST and gRPC services with strong contracts, input validation, and clear boundaries.',
          techs: ['ASP.NET Core', 'C#', 'gRPC'],
          url: '/en/projects/',
        },
        {
          icon: 'layers',
          title: 'Software Architecture',
          summary:
            'Applying Clean Architecture, DDD, and modular monolith boundaries without unnecessary ceremony.',
          techs: ['Clean Architecture', 'DDD', 'CQRS'],
          url: '/en/blog/',
        },
        {
          icon: 'cpu',
          title: 'Distributed Systems',
          summary:
            'Asynchronous pipelines, transactional outbox delivery, and real-time event broadcasting at scale.',
          techs: ['RabbitMQ', 'Redis', 'SignalR'],
          url: '',
        },
        {
          icon: 'database',
          title: 'Data & Query Performance',
          summary:
            'Relational schema design, index tuning, allocation profiling, and layered cache invalidation.',
          techs: ['SQL Server', 'PostgreSQL', 'EF Core'],
          url: '',
        },
      ],
      careerItems: [
        {
          anchor: 'exp-1',
          role: 'Senior Backend Developer',
          company: 'Sample Tech Systems',
          period: '2025 – Present',
          summary:
            'Led modular backend architecture for real-time telemetry pipelines, cutting p95 API latency by 40%.',
          techs: ['.NET 8', 'RabbitMQ', 'Redis'],
        },
        {
          anchor: 'exp-2',
          role: 'Mid-Level Backend Developer',
          company: 'Sample Commerce Solutions',
          period: '2023 – 2024',
          summary:
            'Built domain-driven order and inventory services with comprehensive integration test suites.',
          techs: ['ASP.NET Core', 'SQL Server', 'xUnit'],
        },
      ],
      servicesItems: [
        {
          icon: 'code',
          title: 'Backend System Development',
          summary: 'End-to-end implementation of scalable APIs and background processing pipelines.',
        },
        {
          icon: 'layers',
          title: 'Architecture & Code Audits',
          summary: 'Practical refactoring roadmaps to untangle coupling and improve maintainability.',
        },
        {
          icon: 'database',
          title: 'Database & Latency Tuning',
          summary: 'Profiling slow queries, memory hotspots, and caching behavior in production workloads.',
        },
        {
          icon: 'briefcase',
          title: 'Technical Advisory',
          summary: 'Hands-on guidance for engineering teams adopting Clean Architecture and automated testing.',
        },
      ],
    },
    projects: [
      {
        slug: 'distributed-telemetry-pipeline',
        counterpartSlug: 'distributed-telemetry-pipeline',
        featured: true,
        category: 'Distributed Systems',
        title: 'Real-Time Event Ingestion & Telemetry Pipeline',
        summary:
          'Lock-free ingestion pipeline processing thousands of events per second with message queuing and live status streaming.',
        techs: ['.NET 8', 'RabbitMQ', 'Redis'],
        allTechs: ['.NET 8', 'FastEndpoints', 'RabbitMQ', 'Redis', 'SignalR', 'SQL Server'],
        role: 'Lead Backend Architect',
        cover: ASSETS.caseDistributed,
        coverAlt: 'Isometric distributed server nodes visualization',
        demoUrl: '',
        githubUrl: 'https://github.com/username/telemetry-pipeline-sample',
        bodyMarkdown: `
## The Challenge

High-frequency telemetry streams quickly saturate relational connection pools when persisted row-by-row on the request path. The goal was sub-25ms ingestion acknowledgment with guaranteed downstream delivery.

## Architectural Approach

Using bounded **System.Threading.Channels** paired with RabbitMQ batch consumers decoupled HTTP ingestion from analytical storage, while Redis deduplication keys prevented double-counting on retries.

| Key Metric | Before Tuning | After Redesign |
| --- | --- | --- |
| Throughput (events/sec) | 1,200 | 14,500 |
| Mean API Latency | 185 ms | 22 ms |
| Peak Memory Footprint | 2.4 GB | 680 MB |
`,
      },
      {
        slug: 'modular-commerce-core',
        counterpartSlug: 'modular-commerce-core',
        featured: true,
        category: 'Enterprise Architecture',
        title: 'Modular Order & Inventory Engine',
        summary:
          'Domain-driven checkout and stock reservation core engineered to prevent overselling under flash-sale concurrency.',
        techs: ['C#', 'DDD', 'PostgreSQL'],
        allTechs: ['C#', 'Clean Architecture', 'DDD', 'PostgreSQL', 'EF Core', 'xUnit'],
        role: 'Senior Backend Engineer',
        cover: ASSETS.caseCommerce,
        coverAlt: 'Modular steel and ceramic grid architectural layout',
        demoUrl: 'https://example-portfolio.dev/demo/commerce',
        githubUrl: '',
        bodyMarkdown: `
## Problem & Design

Concurrent checkout bursts created race conditions around stock reservations. Separating Order and Inventory into isolated modules inside a modular monolith with **Transactional Outbox** events eliminated phantom stock locks.
`,
      },
      {
        slug: 'realtime-analytics-workspace',
        counterpartSlug: 'realtime-analytics-workspace',
        featured: true,
        category: 'Real-Time & Performance',
        title: 'Live Reporting & Differential Sync Engine',
        summary:
          'Pre-aggregated reporting layer with smart cache invalidation and differential SignalR updates for dashboard clients.',
        techs: ['SignalR', 'gRPC', 'SQL Server'],
        allTechs: ['SignalR', 'gRPC', 'SQL Server', 'Dapper', 'IMemoryCache'],
        role: 'Backend & Performance Engineer',
        cover: ASSETS.caseRealtime,
        coverAlt: 'Minimalist dual-monitor engineering desk displaying network graphs',
        demoUrl: '',
        githubUrl: 'https://github.com/username/realtime-sync-sample',
        bodyMarkdown: `
## Technical Summary

Offloading heavy aggregations to incremental rollups and pushing only changed slices over SignalR reduced primary database read load by over 80%.
`,
      },
      {
        slug: 'identity-gateway-service',
        counterpartSlug: '',
        featured: false,
        category: 'Security & Auth',
        title: 'Centralized Identity & RBAC Gateway',
        summary: 'Token rotation, role-based access policy engine, and structured security audit trail.',
        techs: ['OAuth 2.0', 'JWT', 'RBAC'],
        allTechs: ['OAuth 2.0', 'OIDC', 'JWT', 'RBAC', '.NET 8'],
        role: 'Backend Engineer',
        cover: '',
        svgLabel: 'AUTH // GATEWAY',
        coverAlt: 'Identity gateway architecture',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## Overview\nZero-trust internal service token exchange and edge rate protection.',
      },
      {
        slug: 'document-indexing-engine',
        counterpartSlug: '',
        featured: false,
        category: 'Search & Data',
        title: 'Technical Documentation Search Indexer',
        summary: 'Fast full-text indexing pipeline with ranked relevance scoring and sub-30ms query latency.',
        techs: ['Full-Text', 'SQL Server', 'C#'],
        allTechs: ['Full-Text Search', 'SQL Server', 'C#', 'Minimal API'],
        role: 'Software Engineer',
        cover: '',
        svgLabel: 'INDEX // SEARCH',
        coverAlt: 'Search indexing pipeline',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## Overview\nIncremental document tokenization and prefix search optimization.',
      },
      {
        slug: 'multi-tenant-billing-api',
        counterpartSlug: '',
        featured: false,
        category: 'Enterprise Architecture',
        title: 'Multi-Tenant Invoicing & Ledger API',
        summary: 'Tenant-isolated financial ledger with automated recurring statement generation.',
        techs: ['Multi-Tenancy', 'EF Core', 'xUnit'],
        allTechs: ['Multi-Tenancy', 'EF Core', 'SQL Server', 'xUnit'],
        role: 'Senior Developer',
        cover: '',
        svgLabel: 'BILLING // TENANT',
        coverAlt: 'Multi-tenant billing system',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## Overview\nStrict tenant isolation verified by automated integration tests.',
      },
      {
        slug: 'webhook-delivery-dispatcher',
        counterpartSlug: '',
        featured: false,
        category: 'Distributed Systems',
        title: 'Resilient Outbound Webhook Dispatcher',
        summary: 'Guaranteed outbound delivery engine with exponential backoff and circuit breaking.',
        techs: ['Worker', 'HTTP/2', 'Polly'],
        allTechs: ['BackgroundService', 'HTTP/2', 'Polly', 'Redis'],
        role: 'Backend Engineer',
        cover: '',
        svgLabel: 'WEBHOOK // RELAY',
        coverAlt: 'Webhook delivery worker',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## Overview\nPer-destination circuit breakers preventing noisy-neighbor queue stalls.',
      },
      {
        slug: 'automated-media-pipeline',
        counterpartSlug: '',
        featured: false,
        category: 'Performance & Media',
        title: 'Responsive WebP Image Processing Pipeline',
        summary: 'Byte-signature upload validation with automated multi-width WebP transcoding.',
        techs: ['ImageSharp', 'WebP', 'Security'],
        allTechs: ['ImageSharp', 'WebP', 'Magic Bytes Validation'],
        role: 'Software Engineer',
        cover: '',
        svgLabel: 'MEDIA // WEBP',
        coverAlt: 'Media processing pipeline',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## Overview\nSafe re-encoding pipeline stripping metadata and generating responsive variants.',
      },
      {
        slug: 'audit-trail-collector',
        counterpartSlug: '',
        featured: false,
        category: 'Security & Auth',
        title: 'Entity Change Audit Trail Interceptor',
        summary: 'Transparent database change capture for compliance reporting without polluting domain logic.',
        techs: ['Interceptors', 'JSON', 'SQL'],
        allTechs: ['EF Core Interceptors', 'System.Text.Json', 'SQL Server'],
        role: 'System Architect',
        cover: '',
        svgLabel: 'AUDIT // LOGS',
        coverAlt: 'Audit trail collector',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## Overview\nStructured diff generation stored atomically alongside domain writes.',
      },
      {
        slug: 'rate-limiter-middleware',
        counterpartSlug: '',
        featured: false,
        category: 'Performance & Security',
        title: 'Distributed Sliding-Window Rate Limiter',
        summary: 'Atomic Redis Lua sliding-window middleware protecting public endpoints from bursts.',
        techs: ['Redis', 'Lua', 'ASP.NET'],
        allTechs: ['Redis', 'Lua Scripts', 'ASP.NET Core'],
        role: 'Backend Engineer',
        cover: '',
        svgLabel: 'EDGE // LIMITER',
        coverAlt: 'Distributed rate limiter',
        demoUrl: '',
        githubUrl: '',
        bodyMarkdown: '## Overview\nRace-free sliding window counters with sub-millisecond Redis overhead.',
      },
    ],
    articles: [
      {
        slug: 'clean-architecture-modular-boundaries',
        counterpartSlug: 'clean-architecture-modular-boundaries',
        category: 'Software Architecture',
        categorySlug: 'architecture',
        title: 'Designing Clean Modular Boundaries Without Accidental Complexity',
        summary:
          'How to isolate business domains cleanly so code stays testable and easy to evolve without excessive abstraction layers.',
        dateIso: '2026-11-28',
        dateFormatted: 'Nov 28, 2026',
        readTimeMinutes: '6',
        views: 1420,
        tags: [
          { name: 'Clean Architecture', slug: 'clean-architecture' },
          { name: 'CQRS', slug: 'cqrs' },
          { name: '.NET', slug: 'dotnet' },
        ],
        cover: ASSETS.articleArch,
        coverAlt: 'Architectural concrete geometry with sharp shadows',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Clean Modular Boundaries'),
      },
      {
        slug: 'high-throughput-ef-core-optimization',
        counterpartSlug: 'high-throughput-ef-core-optimization',
        category: 'Database & Performance',
        categorySlug: 'performance',
        title: 'Practical EF Core Query Tuning & Allocation Reduction',
        summary:
          'Actionable techniques to eliminate N+1 queries, apply AsNoTracking projections, compiled queries, and SQL Server indexes.',
        dateIso: '2026-11-15',
        dateFormatted: 'Nov 15, 2026',
        readTimeMinutes: '8',
        views: 2180,
        tags: [
          { name: 'EF Core', slug: 'ef-core' },
          { name: 'SQL Server', slug: 'sql-server' },
          { name: 'Performance', slug: 'performance' },
        ],
        cover: ASSETS.articlePerf,
        coverAlt: 'Precision milled anodized aluminum heatsink fins',
        bodyMarkdown: buildRichArticleMarkdown('en', 'EF Core Query Optimization'),
      },
      {
        slug: 'resilient-outbox-pattern-guide',
        counterpartSlug: 'resilient-outbox-pattern-guide',
        category: 'Distributed Systems',
        categorySlug: 'distributed-systems',
        title: 'Production Guide to the Transactional Outbox Pattern',
        summary:
          'Solving the dual-write dilemma between relational databases and message brokers without losing events or duplicating side effects.',
        dateIso: '2026-11-02',
        dateFormatted: 'Nov 2, 2026',
        readTimeMinutes: '7',
        views: 1895,
        tags: [
          { name: 'RabbitMQ', slug: 'rabbitmq' },
          { name: 'Patterns', slug: 'patterns' },
        ],
        cover: ASSETS.caseDistributed,
        coverAlt: 'Distributed system nodes diagram',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Transactional Outbox Pattern'),
      },
      {
        slug: 'caching-invalidation-strategies',
        counterpartSlug: '',
        category: 'Database & Performance',
        categorySlug: 'performance',
        title: 'Cache Invalidation Strategies for High-Read Web Applications',
        summary: 'Comparing cache-aside keys, versioned prefixes, and stampede protection.',
        dateIso: '2026-10-20',
        dateFormatted: 'Oct 20, 2026',
        readTimeMinutes: '5',
        views: 940,
        tags: [{ name: 'Redis', slug: 'redis' }, { name: 'Performance', slug: 'performance' }],
        cover: '',
        svgLabel: 'CACHE // STRATEGY',
        coverAlt: 'Layered caching diagram',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Cache Invalidation Strategies'),
      },
      {
        slug: 'structured-logging-production',
        counterpartSlug: '',
        category: 'Operations & DevOps',
        categorySlug: 'devops',
        title: 'Structured Production Logging Without Leaking Sensitive PII',
        summary: 'Automatic field redaction, daily log retention policies, and correlation IDs.',
        dateIso: '2026-10-08',
        dateFormatted: 'Oct 8, 2026',
        readTimeMinutes: '5',
        views: 760,
        tags: [{ name: 'Security', slug: 'security' }, { name: '.NET', slug: 'dotnet' }],
        cover: '',
        svgLabel: 'LOGS // PII-SAFE',
        coverAlt: 'Structured logging concept',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Structured Production Logging'),
      },
      {
        slug: 'zero-downtime-schema-migrations',
        counterpartSlug: '',
        category: 'Database & Performance',
        categorySlug: 'performance',
        title: 'Zero-Downtime Database Migrations in Production',
        summary: 'Using expand-and-contract steps to rename columns safely during rolling deploys.',
        dateIso: '2026-09-25',
        dateFormatted: 'Sep 25, 2026',
        readTimeMinutes: '6',
        views: 1120,
        tags: [{ name: 'SQL Server', slug: 'sql-server' }],
        cover: '',
        svgLabel: 'DB // MIGRATIONS',
        coverAlt: 'Database migration steps',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Zero-Downtime Migrations'),
      },
      {
        slug: 'grpc-vs-rest-internal-services',
        counterpartSlug: '',
        category: 'Software Architecture',
        categorySlug: 'architecture',
        title: 'Choosing Between gRPC and REST for Internal Service Contracts',
        summary: 'Analyzing Protobuf payload efficiency, streaming support, and operational tooling.',
        dateIso: '2026-09-10',
        dateFormatted: 'Sep 10, 2026',
        readTimeMinutes: '6',
        views: 830,
        tags: [{ name: 'gRPC', slug: 'grpc' }, { name: 'Clean Architecture', slug: 'clean-architecture' }],
        cover: '',
        svgLabel: 'RPC // CONTRACTS',
        coverAlt: 'gRPC vs REST comparison',
        bodyMarkdown: buildRichArticleMarkdown('en', 'gRPC vs REST Contracts'),
      },
      {
        slug: 'idempotent-http-apis-design',
        counterpartSlug: '',
        category: 'Distributed Systems',
        categorySlug: 'distributed-systems',
        title: 'Designing Idempotent HTTP APIs for Safe Client Retries',
        summary: 'Combining idempotency keys with unique database constraints to prevent duplicate writes.',
        dateIso: '2026-08-29',
        dateFormatted: 'Aug 29, 2026',
        readTimeMinutes: '7',
        views: 1340,
        tags: [{ name: 'Patterns', slug: 'patterns' }, { name: 'SQL Server', slug: 'sql-server' }],
        cover: '',
        svgLabel: 'HTTP // IDEMPOTENCY',
        coverAlt: 'Idempotent API pattern',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Idempotent HTTP APIs'),
      },
      {
        slug: 'integration-testing-real-database',
        counterpartSlug: '',
        category: 'Testing & Quality',
        categorySlug: 'testing',
        title: 'Integration Testing Against a Real Database Instead of Over-Mocking',
        summary: 'Why testing against real SQL catches transaction locks and mapping bugs mocks hide.',
        dateIso: '2026-08-14',
        dateFormatted: 'Aug 14, 2026',
        readTimeMinutes: '5',
        views: 690,
        tags: [{ name: 'Testing', slug: 'testing' }, { name: 'EF Core', slug: 'ef-core' }],
        cover: '',
        svgLabel: 'TEST // INTEGRATION',
        coverAlt: 'Integration testing architecture',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Database Integration Testing'),
      },
      {
        slug: 'securing-file-uploads-pipeline',
        counterpartSlug: '',
        category: 'Operations & DevOps',
        categorySlug: 'devops',
        title: 'Hardening Image Upload Pipelines Against Malicious Payloads',
        summary: 'Going beyond MIME headers: magic byte checks, pixel caps, and safe WebP re-encoding.',
        dateIso: '2026-08-01',
        dateFormatted: 'Aug 1, 2026',
        readTimeMinutes: '6',
        views: 985,
        tags: [{ name: 'Security', slug: 'security' }],
        cover: '',
        svgLabel: 'UPLOAD // HARDENING',
        coverAlt: 'Secure media pipeline',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Secure Image Pipelines'),
      },
      {
        slug: 'rate-limiting-patterns-dotnet',
        counterpartSlug: '',
        category: 'Operations & DevOps',
        categorySlug: 'devops',
        title: 'Rate Limiting Patterns for Public Forms and APIs',
        summary: 'Comparing fixed windows, sliding windows, and token buckets under real traffic spikes.',
        dateIso: '2026-07-18',
        dateFormatted: 'Jul 18, 2026',
        readTimeMinutes: '5',
        views: 720,
        tags: [{ name: 'Security', slug: 'security' }, { name: 'Redis', slug: 'redis' }],
        cover: '',
        svgLabel: 'RATE // PROTECTION',
        coverAlt: 'Rate limiting strategy',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Rate Limiting Patterns'),
      },
      {
        slug: 'clean-markdown-sanitization-web',
        counterpartSlug: '',
        category: 'Software Architecture',
        categorySlug: 'architecture',
        title: 'Safe Markdown Rendering & HTML Sanitization in Content Platforms',
        summary: 'Preventing stored XSS while supporting rich code fences, tables, and figures.',
        dateIso: '2026-07-04',
        dateFormatted: 'Jul 4, 2026',
        readTimeMinutes: '4',
        views: 610,
        tags: [{ name: 'Security', slug: 'security' }, { name: 'Clean Architecture', slug: 'clean-architecture' }],
        cover: '',
        svgLabel: 'HTML // SANITIZE',
        coverAlt: 'Safe Markdown rendering',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Safe Markdown Sanitization'),
      },
      {
        slug: 'graceful-shutdown-background-workers',
        counterpartSlug: '',
        category: 'Distributed Systems',
        categorySlug: 'distributed-systems',
        title: 'Graceful Shutdown for Long-Running Background Workers',
        summary: 'Handling cancellation tokens cleanly so in-flight transactions finish before host exit.',
        dateIso: '2026-06-21',
        dateFormatted: 'Jun 21, 2026',
        readTimeMinutes: '5',
        views: 540,
        tags: [{ name: '.NET', slug: 'dotnet' }, { name: 'Patterns', slug: 'patterns' }],
        cover: '',
        svgLabel: 'WORKER // SHUTDOWN',
        coverAlt: 'Background worker lifecycle',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Graceful Worker Shutdown'),
      },
      {
        slug: 'seo-technical-foundations-bilingual',
        counterpartSlug: '',
        category: 'Operations & DevOps',
        categorySlug: 'devops',
        title: 'Technical SEO Foundations for Bilingual RTL & LTR Websites',
        summary: 'Practical rules for canonical URLs, 301 redirect hygiene, 410 tombstones, and hreflang.',
        dateIso: '2026-06-05',
        dateFormatted: 'Jun 5, 2026',
        readTimeMinutes: '6',
        views: 890,
        tags: [{ name: 'Clean Architecture', slug: 'clean-architecture' }],
        cover: '',
        svgLabel: 'SEO // BILINGUAL',
        coverAlt: 'Bilingual technical SEO',
        bodyMarkdown: buildRichArticleMarkdown('en', 'Bilingual Technical SEO'),
      },
    ],
    blogPage: {
      title: 'Technical Blog & Engineering Notes',
      subtitle: 'In-depth articles on backend architecture, database tuning, and production engineering.',
    },
    projectsPage: {
      title: 'Projects & Case Studies',
      subtitle: 'Curated engineering case studies detailing system constraints, trade-offs, and technical outcomes.',
    },
    contactPage: {
      title: 'Contact & Collaboration',
      subtitle: 'Reach out for backend consulting, architectural reviews, or engineering collaboration.',
      introTitle: 'Direct Channels',
      introText:
        'Messages are typically answered within 24–48 business hours. Use the form or any verified channel listed below.',
    },
    aboutPage: {
      title: 'About Me & Engineering Philosophy',
      subtitle: 'A closer look at my background, software design principles, and approach to dependable systems.',
      leadHeading: 'Building dependable, readable, and calm software systems',
      paragraphs: [
        'Across years of backend engineering, my primary focus has been designing scalable APIs, integrating enterprise services, and tuning relational database performance.',
        'I believe the best architecture solves today’s constraints cleanly while staying transparent and low-friction for the engineers who maintain it months later.',
      ],
      principlesTitle: 'Core Engineering Principles',
      principles: [
        {
          icon: 'layers',
          title: 'Modularity Before Distribution',
          desc: 'Start with clean in-process module boundaries and avoid network complexity until real load justifies it.',
        },
        {
          icon: 'cpu',
          title: 'Measured Performance',
          desc: 'Guide optimization through memory allocations, query plans, and p95 latency telemetry rather than guesswork.',
        },
        {
          icon: 'bookOpen',
          title: 'Clarity & Ownership',
          desc: 'Write self-documenting contracts, thorough integration tests, and clear architectural notes for the team.',
        },
      ],
      moreAboutBtn: 'More About Me',
      contactBtn: 'Start a Conversation',
    },
    resume: {
      pageTitle: 'Interactive Resume',
      pageLead: 'HTML reconstruction matching the print-ready resume layout with selectable text.',
      printBtn: 'Print Resume',
      downloadBtn: 'Download PDF',
      downloadNotice: 'Use your browser print dialog to save a clean vector PDF copy.',
      fullName: 'Ali Mashhadi (Editable Sample)',
      roleTitle: 'Senior Backend Software Engineer & Architect',
      summaryBadge: 'Professional Summary',
      summaryText:
        'Software engineer experienced in building enterprise platforms, high-throughput APIs, and event-driven systems on .NET. Focused on clean architecture, database performance, and long-term maintainability.',
      experienceBadge: 'Work Experience',
      educationBadge: 'Education',
      skillsBadge: 'Technical Skills',
      languagesBadge: 'Languages',
      contactBadge: 'Contact Details',
      experiences: [
        {
          anchor: 'exp-1',
          role: 'Senior Backend Developer',
          company: 'Sample Tech Systems',
          period: '2025 – Present',
          bullets: [
            'Designed modular backend services on .NET 8 using CQRS and Clean Architecture.',
            'Implemented transactional outbox messaging with RabbitMQ and Redis caching.',
            'Reduced peak-hour API p95 latency by 40% through SQL indexing and query profiling.',
          ],
        },
        {
          anchor: 'exp-2',
          role: 'Mid-Level Backend Developer',
          company: 'Sample Commerce Solutions',
          period: '2023 – 2024',
          bullets: [
            'Engineered domain-driven order and inventory modules backed by automated integration tests.',
            'Built role-based authorization policies and external payment gateway integrations.',
          ],
        },
        {
          anchor: 'exp-3',
          role: 'Software Developer',
          company: 'Sample R&D Group',
          period: '2021 – 2023',
          bullets: [
            'Delivered enterprise performance analytics modules using ASP.NET Core and SQL Server.',
            'Refactored legacy services and expanded automated unit test coverage.',
          ],
        },
      ],
      education: [
        {
          degree: 'B.Sc. in Computer Software Engineering',
          school: 'Sample University of Technology',
          period: '2016 – 2019',
        },
      ],
      skillGroups: [
        { label: 'Core Stack', value: 'C# · .NET 8/10 · ASP.NET Core · Minimal APIs' },
        { label: 'Architecture', value: 'Clean Architecture · DDD · CQRS · Outbox' },
        { label: 'Data & Caching', value: 'SQL Server · PostgreSQL · EF Core · Redis' },
        { label: 'Messaging', value: 'RabbitMQ · MassTransit · SignalR · gRPC' },
        { label: 'Tooling & Ops', value: 'xUnit · Docker · CI/CD · IIS / Linux' },
      ],
      languages: [
        { name: 'Persian', level: 'Native' },
        { name: 'English', level: 'Professional Working Proficiency' },
      ],
    },
  },
};
