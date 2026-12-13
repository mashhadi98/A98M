using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Domain.Portfolio;
using A98M.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace A98M.Infrastructure.Portfolio;

internal sealed class HomepageSeeder(PortfolioContext db, IHostEnvironment environment, TimeProvider clock,
    IContentCache cache) : IModuleSeeder
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if (!environment.IsDevelopment())
            return;

        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
            throw new InvalidOperationException("Apply the Portfolio migrations before seeding the homepage.");

        var changed = new List<ContentCacheGroup>();
        await using (var transaction = await db.AcquireWriteAsync(ct))
        {
            var now = clock.GetUtcNow();
            foreach (var culture in new[] { "fa", "en" })
            {
                var existing = await db.HomepageContents.Where(x => x.Culture == culture)
                    .Select(x => x.SectionKey).ToListAsync(ct);
                var missing = Sections(culture == "fa").Where(section => !existing.Contains(section.Key)).ToArray();
                if (missing.Length == 0)
                    continue;

                db.HomepageContents.AddRange(missing.Select(section => new HomepageContent(culture, section.Key, section.Value, now)));
                await SeedCardsAsync(culture, existing, ct);
                changed.Add(HomepageQuery.ContentGroup(culture));
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        if (changed.Count > 0)
            await cache.RefreshAfterCommitAsync(changed);
    }

    private async Task SeedCardsAsync(string culture, List<HomepageSectionKey> existing, CancellationToken ct)
    {
        var persian = culture == "fa";
        if (!existing.Contains(HomepageSectionKey.Expertise) && !await db.HomepageExpertiseCards.AnyAsync(x => x.Culture == culture, ct))
        {
            db.HomepageExpertiseCards.AddRange(
                new(culture, 1, persian ? "توسعهٔ بک‌اند" : "Backend Development",
                    persian ? "طراحی و توسعهٔ API و سرویس‌های وب." : "Design and build APIs and web services.", "code", [".NET", "SQL Server"]),
                new(culture, 2, persian ? "معماری نرم‌افزار" : "Software Architecture",
                    persian ? "تعریف مرزها و مسئولیت‌های ماژول‌ها." : "Define module boundaries and responsibilities.", "diagram-project", ["Modular Architecture"]),
                new(culture, 3, persian ? "سیستم‌های توزیع‌شده" : "Distributed Systems",
                    persian ? "پیام‌رسانی میان سرویس‌ها و پردازش پس‌زمینه." : "Service messaging and background processing.", "network-wired", ["Messaging"]),
                new(culture, 4, persian ? "راهکارهای سازمانی" : "Enterprise Solutions",
                    persian ? "ساخت نرم‌افزار برای فرایندهای سازمانی." : "Build software for business workflows.", "building", ["ASP.NET Core"]));
        }

        if (!existing.Contains(HomepageSectionKey.Services) && !await db.HomepageServiceCards.AnyAsync(x => x.Culture == culture, ct))
        {
            db.HomepageServiceCards.AddRange(
                new(culture, 1, persian ? "توسعهٔ بک‌اند" : "Backend Development",
                    persian ? "پیاده‌سازی سرویس‌ها و APIها." : "Implement services and APIs.", "server"),
                new(culture, 2, persian ? "معماری نرم‌افزار" : "Software Architecture",
                    persian ? "بازبینی معماری و طراحی ماژول‌ها." : "Review architecture and design modules.", "diagram-project"),
                new(culture, 3, persian ? "یکپارچه‌سازی سیستم‌ها" : "System Integration",
                    persian ? "اتصال ابزارها و سرویس‌ها." : "Connect tools and services.", "plug"),
                new(culture, 4, persian ? "مشاورهٔ فنی" : "Technical Consulting",
                    persian ? "بررسی نیازها و تصمیم‌های فنی." : "Review requirements and technical decisions.", "comments"));
        }

        if (!existing.Contains(HomepageSectionKey.AboutMe) && !await db.HomepageStats.AnyAsync(x => x.Culture == culture, ct))
        {
            db.HomepageStats.AddRange(
                new(culture, 1, persian ? "سال تجربه" : "Years of experience", persian ? "۹+" : "9+"),
                new(culture, 2, persian ? "فناوری اصلی" : "Main stack", ".NET"),
                new(culture, 3, persian ? "صنعت" : "Industries", persian ? "۳" : "3"));
        }
    }

    private static Dictionary<HomepageSectionKey, HomepageCopy> Sections(bool persian) => new()
    {
        [HomepageSectionKey.Hero] = persian
            ? new HomepageHero("توسعهٔ بک‌اند", "نمونهٔ محتوای معرفی", ">", ["سرویس‌های وب و معماری نرم‌افزار"], [".NET"],
                new("مشاهدهٔ رزومه", "/fa/resume"))
            : new HomepageHero("Backend development", "Sample introduction", ">", ["Web services and software architecture"], [".NET"],
                new("LinkedIn")),
        [HomepageSectionKey.Expertise] = new(persian ? "تخصص‌ها" : "Expertise"),
        [HomepageSectionKey.CaseStudies] = new(persian ? "پروژه‌های منتخب" : "Case Studies"),
        [HomepageSectionKey.FeaturedArticles] = new(persian ? "مقاله‌های اخیر" : "Featured Articles"),
        [HomepageSectionKey.CareerJourney] = new(persian ? "مسیر شغلی" : "Career Journey"),
        [HomepageSectionKey.Services] = new(persian ? "خدمات" : "Services"),
        [HomepageSectionKey.AboutMe] = persian
            ? new HomepageAbout("دربارهٔ من", "نمونهٔ متن معرفی کوتاه", new("مشاهدهٔ رزومه", "/fa/resume"))
            : new HomepageAbout("About Me", "Sample short biography", new("View résumé", "/en/resume")),
        [HomepageSectionKey.ContactCta] = persian
            ? new HomepageContact("تماس", "برای گفت‌وگو دربارهٔ همکاری پیام بفرستید.", "ارسال پیام", "از پیام شما متشکرم.")
            : new HomepageContact("Get in touch", "Send a message to discuss working together.", "Send a message", "Thank you for your message.")
    };
}
