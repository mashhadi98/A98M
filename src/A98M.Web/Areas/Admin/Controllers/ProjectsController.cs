using A98M.Application.Blog;
using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Web.Areas.Admin.Models;
using A98M.Web.Blog;
using A98M.Web.Portfolio;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Route("Admin/Projects")]
public sealed class ProjectsController(IProjectAdministration projects, IProjectMedia media, BlogBodyRenderer renderer)
    : BlogAdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? culture, string? q, int page = 1, CancellationToken ct = default) =>
        View(await projects.ListAsync(culture, q, page, ct));

    [HttpGet("Create")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var form = new ProjectForm();
        await PopulateAsync(form, ct);
        return View("Edit", form);
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var project = await projects.FindAsync(id, ct);
        if (project is null)
            return NotFound();

        var form = new ProjectForm
        {
            Id = id, Culture = project.Culture, Title = project.Title, Slug = project.Slug, Summary = project.Summary,
            CategoryLabel = project.CategoryLabel, Role = project.Role, Markdown = project.Markdown,
            DemoUrl = project.DemoUrl, GithubUrl = project.GithubUrl, CoverId = project.CoverId,
            AlternateId = project.AlternateId, Version = Convert.ToBase64String(project.Version),
            Technologies = string.Join(Environment.NewLine, project.Technologies.OrderBy(x => x.Position)
                .Select(x => x.Technology.Name))
        };
        form.LoadProjectSeo(project.Seo);
        await PopulateAsync(form, ct);
        return View(form);
    }

    [HttpPost("Save")]
    public async Task<IActionResult> Save(ProjectForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var technologies = (form.Technologies ?? "").Split(['\r', '\n'],
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var outcome = await projects.SaveAsync(new ProjectInput(form.Id, form.Culture, form.Title, form.Slug,
                    form.Summary, form.CategoryLabel, form.Role, form.Markdown, form.DemoUrl, form.GithubUrl,
                    technologies, form.CoverId, form.AlternateId, form.ToProjectSeo(), form.EditToken,
                    ParseVersion(form.Version), form.ImageText()), ct);
                Report(outcome);
                return RedirectToAction(nameof(Edit), new { id = outcome.Id });
            }
            catch (ProjectValidationException exception)
            {
                ModelState.AddModelError(exception.Field, exception.Message);
            }
        }
        await PopulateAsync(form, ct);
        return View("Edit", form);
    }

    [HttpPost("Delete/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, string? version, CancellationToken ct)
    {
        try
        {
            Report(await projects.DeleteAsync(id, ParseVersion(version) ?? [], ct));
        }
        catch (ProjectValidationException exception)
        {
            TempData["BlogError"] = exception.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Preview")]
    public IActionResult Preview(string? markdown)
    {
        if (markdown?.Length > 200_000)
            return BadRequest();
        return Content(renderer.Render(markdown ?? "", new Dictionary<Guid, BlogImage>()).Html, "text/html; charset=utf-8");
    }

    [HttpGet("Order/{culture:siteCulture}")]
    public async Task<IActionResult> Order([FromRoute] string culture, CancellationToken ct) =>
        View(await projects.OrderAsync(culture, ct));

    [HttpPost("Order/{culture:siteCulture}/{kind:regex(^(list|featured)$)}")]
    public async Task<IActionResult> SaveOrder([FromRoute] string culture, [FromRoute] string kind, Guid[] ids,
        string? version, CancellationToken ct)
    {
        try
        {
            if (!ModelState.IsValid || string.IsNullOrEmpty(version))
                throw new ProjectValidationException("", "Reload before saving the order.");
            Report(await projects.SaveOrderAsync(culture, ids, version, kind == "featured", ct));
        }
        catch (ProjectValidationException exception)
        {
            TempData["BlogError"] = exception.Message;
        }
        return RedirectToAction(nameof(Order), new { culture });
    }

    [HttpGet("Seo/{culture:siteCulture}")]
    public async Task<IActionResult> Seo([FromRoute] string culture, CancellationToken ct)
    {
        var listing = await projects.FindListingAsync(culture, ct);
        var form = new ProjectSeoForm { Culture = culture };
        if (listing is not null)
        {
            form.LoadProjectSeo(listing.Seo);
            form.Version = Convert.ToBase64String(listing.Version);
        }
        await PopulateImagesAsync(form, listing?.Id, ct);
        return View(form);
    }

    [HttpPost("Seo/{culture:siteCulture}")]
    public async Task<IActionResult> SaveSeo([FromRoute] string culture, ProjectSeoForm form, CancellationToken ct)
    {
        form.Culture = culture;
        if (ModelState.IsValid)
        {
            try
            {
                Report(await projects.SaveListingAsync(new ListingInput(culture, form.ToProjectSeo(),
                    form.EditToken, ParseVersion(form.Version), form.ImageText()), ct));
                return RedirectToAction(nameof(Seo), new { culture });
            }
            catch (ProjectValidationException exception)
            {
                ModelState.AddModelError(exception.Field, exception.Message);
            }
        }

        await PopulateImagesAsync(form, (await projects.FindListingAsync(culture, ct))?.Id, ct);
        return View("Seo", form);
    }

    private async Task PopulateAsync(ProjectForm form, CancellationToken ct)
    {
        form.Alternates = (await projects.ChoicesAsync(ct)).Where(x => x.Id != form.Id).ToArray();
        form.Suggestions = await projects.TechnologyNamesAsync(ct);
        await PopulateImagesAsync(form, form.Id, ct);
    }

    private async Task PopulateImagesAsync(ProjectSeoForm form, Guid? id, CancellationToken ct)
    {
        if (form.EditToken == Guid.Empty)
            form.EditToken = Guid.NewGuid();
        var images = await media.ListAsync(id, form.EditToken, ct);
        form.AvailableImages = images.Select(ProjectViewModels.ToSharedImage).ToArray();
        foreach (var image in images)
            form.Images.TryAdd(image.Id, new BlogImageTextForm { Alt = image.Alt, Caption = image.Caption });
    }

    private void Report(ProjectChange change) => Saved(new BlogChange(change.Id, change.CacheRefreshFailed));

}
