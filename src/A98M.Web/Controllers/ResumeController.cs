using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Infrastructure.Blog;
using A98M.Web.Blog;
using A98M.Web.Portfolio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace A98M.Web.Controllers;

public sealed class ResumeController(IContentCache cache, BlogBodyRenderer renderer, IOptions<BlogOptions> site,
    IOptions<ResumeOptions> resumes) : Controller
{
    [AcceptVerbs("GET", "HEAD", Route = "/{culture:siteCulture}/resume")]
    public async Task<IActionResult> Index([FromRoute] string culture, CancellationToken ct)
    {
        var data = await cache.GetOrCreateAsync<ResumeExperiencesQuery, ExperienceResult>(new(culture), ct);
        var profile = culture == "fa" ? resumes.Value.Persian : resumes.Value.English;
        var title = culture == "fa" ? "رزومه" : "Resume";
        var description = culture == "fa" ? "سوابق شغلی" : "Work experience";
        var path = ExperienceRoutes.Resume(culture);
        ViewData["BlogHead"] = new BlogHead(new BlogSeoOutput(title, description, path, null, true, title, description, null),
            culture, site.Value.Origin, TranslationPath: ExperienceRoutes.Resume(ContentRoutes.OtherCulture(culture)));
        var images = new Dictionary<Guid, BlogImage>();
        var entries = data.Items.Select(item => new ResumeExperience(item,
            item.MarkdownDetails is { } markdown ? renderer.Render(markdown, images, headingPrefix: item.AnchorKey).Html : null))
            .ToArray();
        return View(new ResumeViewModel(culture, profile, entries));
    }
}
