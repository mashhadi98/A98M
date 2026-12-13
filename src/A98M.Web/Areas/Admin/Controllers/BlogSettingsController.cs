using A98M.Application.Blog;
using A98M.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Route("Admin/Blog/Settings")]
public sealed class BlogSettingsController(IBlogAdministration blog) : BlogAdminController
{
    [HttpGet("{culture:siteCulture}")]
    public async Task<IActionResult> Edit(string culture, CancellationToken ct)
    {
        var landing = await blog.FindLandingAsync(culture, ct);
        var form = new BlogSeoForm { Culture = culture };
        if (landing is not null)
        {
            form.LoadSeo(landing.Seo, landing.NoIndex);
            form.Version = Convert.ToBase64String(landing.Version);
        }
        await LoadImagesAsync(blog, form, landing?.Id, ct);
        return View(form);
    }

    [HttpPost("{culture:siteCulture}")]
    public async Task<IActionResult> Save([FromRoute] string culture, BlogSeoForm form, CancellationToken ct)
    {
        form.Culture = culture;
        if (ModelState.IsValid)
        {
            try
            {
                var change = await blog.SaveLandingAsync(new LandingInput(culture, form.ToSeo(), form.NoIndex,
                    form.EditToken, ParseVersion(form.Version), form.ToImageText()), ct);
                Saved(change);
                return RedirectToAction(nameof(Edit), new { culture });
            }
            catch (BlogValidationException exception)
            {
                Error(exception);
            }
        }
        var landing = await blog.FindLandingAsync(culture, ct);
        await LoadImagesAsync(blog, form, landing?.Id, ct);
        return View("Edit", form);
    }
}
