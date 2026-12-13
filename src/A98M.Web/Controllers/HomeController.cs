using A98M.Application.Caching;
using A98M.Application.Portfolio;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Controllers;

public sealed class HomeController(IContentCache cache) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromRoute] string culture, CancellationToken ct)
    {
        var homepage = await cache.GetOrCreateAsync<HomepageQuery, HomepageResult>(new(culture), ct);
        return View(homepage);
    }
}
