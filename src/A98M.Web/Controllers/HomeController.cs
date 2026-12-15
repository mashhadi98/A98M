using A98M.Web.Contact;
using A98M.Web.Portfolio;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Controllers;

public sealed class HomeController(HomepageModels models, ContactForms forms) : Controller
{
    [AcceptVerbs("GET", "HEAD", Route = "/{culture:siteCulture}/about")]
    public async Task<IActionResult> About([FromRoute] string culture, CancellationToken ct) =>
        View(await models.ReadAsync(culture, ct));

    [HttpGet]
    public async Task<IActionResult> Index([FromRoute] string culture, CancellationToken ct)
    {
        var homepage = await models.ReadAsync(culture, ct);
        var form = TempData.Remove(ContactController.ReceiptKey(culture, onHome: true))
            ? forms.Success(HttpContext, culture, onHome: true, homepage.ContactCta)
            : forms.Create(HttpContext, culture, onHome: true);
        return View(await models.BuildAsync(homepage, form, ct));
    }
}
