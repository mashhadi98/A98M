using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Web.Portfolio;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Controllers;

public sealed class HomeController(IContentCache cache) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromRoute] string culture, CancellationToken ct)
    {
        var journey = await cache.GetOrCreateAsync<CareerJourneyQuery, ExperienceResult>(new(culture), ct);
        return View(new CareerJourneyModel(culture, journey));
    }
}
