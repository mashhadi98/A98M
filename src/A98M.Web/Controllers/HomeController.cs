using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Web.Portfolio;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Controllers;

public sealed class HomeController(IContentCache cache, IBlogPublicData blog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromRoute] string culture, CancellationToken ct)
    {
        var homepage = await cache.GetOrCreateAsync<HomepageQuery, HomepageResult>(new(culture), ct);
        var articleIds = homepage.FeaturedArticles.Items.Select(article => article.Id).ToArray();
        return View(new HomepageViewModel(homepage, await blog.ReadViewsAsync(articleIds, ct)));
    }
}
