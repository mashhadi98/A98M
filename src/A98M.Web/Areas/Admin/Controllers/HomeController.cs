using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Area("Admin")]
public sealed class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}

