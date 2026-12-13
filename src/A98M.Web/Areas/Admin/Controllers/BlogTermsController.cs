using A98M.Application.Blog;
using A98M.Domain.Blog;
using A98M.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Route("Admin/Blog/Terms/{kind}")]
public sealed class BlogTermsController(IBlogAdministration blog) : BlogAdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromRoute] BlogKind kind, string? culture, string? q, int page = 1,
        CancellationToken ct = default)
    {
        if (!IsTerm(kind))
            return NotFound();
        ViewData["Kind"] = kind;
        ViewData["Culture"] = culture;
        ViewData["Search"] = q;
        var terms = (await blog.ListTermsAsync(kind, ct)).Where(term =>
            (culture is not ("fa" or "en") || term.Culture == culture) &&
            (string.IsNullOrWhiteSpace(q) || term.Name.Contains(q, StringComparison.OrdinalIgnoreCase))).ToArray();
        page = Math.Clamp(page, 1, Math.Max(1, (terms.Length + 19) / 20));
        ViewData["Page"] = page;
        ViewData["Total"] = terms.Length;
        return View(terms.Skip((page - 1) * 20).Take(20).ToArray());
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create(BlogKind kind, CancellationToken ct)
    {
        if (!IsTerm(kind))
            return NotFound();
        var form = new BlogTermForm { Kind = kind };
        await PopulateAsync(form, ct);
        return View("Edit", form);
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(BlogKind kind, Guid id, CancellationToken ct)
    {
        if (!IsTerm(kind))
            return NotFound();
        var term = (await blog.ListTermsAsync(kind, ct)).SingleOrDefault(x => x.Id == id);
        if (term is null)
            return NotFound();
        var form = new BlogTermForm
        {
            Id = id, Kind = kind, Name = term.Name, Culture = term.Culture, Slug = term.Slug,
            AlternateId = term.AlternateId, Version = Convert.ToBase64String(term.Version)
        };
        form.LoadSeo(term.Seo, term.NoIndex);
        await PopulateAsync(form, ct);
        return View(form);
    }

    [HttpPost("Save")]
    public async Task<IActionResult> Save([FromRoute] BlogKind kind, BlogTermForm form, CancellationToken ct)
    {
        if (!IsTerm(kind))
            return NotFound();
        form.Kind = kind;
        if (ModelState.IsValid)
        {
            try
            {
                var change = await blog.SaveTermAsync(new TermInput(form.Id, kind, form.Culture, form.Name, form.Slug,
                    form.AlternateId, form.ToSeo(), form.NoIndex, form.EditToken, ParseVersion(form.Version),
                    form.ToImageText()), ct);
                Saved(change);
                return RedirectToAction(nameof(Edit), new { id = change.Id, kind });
            }
            catch (BlogValidationException exception)
            {
                Error(exception);
            }
        }
        await PopulateAsync(form, ct);
        return View("Edit", form);
    }

    [HttpPost("Delete/{id:guid}")]
    public async Task<IActionResult> Delete(BlogKind kind, Guid id, string? version, CancellationToken ct)
    {
        if (!IsTerm(kind))
            return NotFound();
        try
        {
            Saved(await blog.DeleteTermAsync(id, kind, ParseVersion(version) ?? [], ct));
        }
        catch (BlogValidationException exception)
        {
            TempData["BlogError"] = exception.Message;
        }
        return RedirectToAction(nameof(Index), new { kind });
    }

    private async Task PopulateAsync(BlogTermForm form, CancellationToken ct)
    {
        form.Alternates = (await blog.ListTermsAsync(form.Kind, ct)).Where(x => x.Id != form.Id).ToArray();
        await LoadImagesAsync(blog, form, form.Id, ct);
    }

    private static bool IsTerm(BlogKind kind) => kind is BlogKind.Category or BlogKind.Tag;
}
