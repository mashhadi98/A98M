using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Controllers;

public sealed class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}

