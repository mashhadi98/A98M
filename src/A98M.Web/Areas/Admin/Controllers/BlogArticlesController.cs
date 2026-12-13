using System.Globalization;
using A98M.Application.Blog;
using A98M.Domain.Blog;
using A98M.Web.Areas.Admin.Models;
using A98M.Web.Blog;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Route("Admin/Blog/Articles")]
public sealed class BlogArticlesController(IBlogAdministration blog, BlogBodyRenderer renderer, TimeProvider clock)
    : BlogAdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? culture, string? q, string? status, int page = 1,
        CancellationToken ct = default) => View(await blog.ListArticlesAsync(culture, q, status, page, ct));

    [HttpGet("Create")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var form = new BlogArticleForm();
        await PopulateAsync(form, ct);
        return View("Edit", form);
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var article = await blog.FindArticleAsync(id, ct);
        if (article is null)
            return NotFound();

        var form = new BlogArticleForm
        {
            Id = id, Title = article.Title, Slug = article.Slug, Culture = article.Culture, Summary = article.Summary,
            Markdown = article.Markdown, CategoryId = article.CategoryId, Tags = article.Tags.Select(x => x.TagId).ToArray(),
            CoverId = article.CoverId, AlternateId = article.AlternateId, Version = Convert.ToBase64String(article.Version),
            PublishTime = article.PublishAtUtc is { } time ? BlogDates.EditTime(time) : null,
            OriginalPublication = article.PublishAtUtc, PublicationDateLocked = article.PublicationDateLocked(clock.GetUtcNow()),
            Status = article.Status
        };
        form.LoadSeo(article.Seo, article.NoIndex);
        if (article.CanonicalArticleId is { } canonical && await blog.FindArticleAsync(canonical, ct) is { } target)
            form.CanonicalUrl = BlogRoutes.Page(target.Culture, BlogKind.Article, target.Slug);
        await PopulateAsync(form, ct);
        return View(form);
    }

    [HttpPost("Save")]
    public async Task<IActionResult> Save(BlogArticleForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var change = await blog.SaveArticleAsync(new ArticleInput(form.Id, form.Culture, form.Title, form.Slug,
                    form.Summary, form.Markdown, form.CategoryId, form.Tags, form.CoverId, form.AlternateId,
                    form.CanonicalUrl, form.ToSeo(), form.NoIndex,
                    ParsePublicationTime(form.PublishTime), form.EditToken,
                    ParseVersion(form.Version), form.ToImageText()), ct);
                Saved(change);
                return RedirectToAction(nameof(Edit), new { id = change.Id });
            }
            catch (BlogValidationException exception)
            {
                Error(exception);
            }
        }

        if (form.Id is { } id && await blog.FindArticleAsync(id, ct) is { } article)
        {
            form.OriginalPublication = article.PublishAtUtc;
            form.PublicationDateLocked = article.PublicationDateLocked(clock.GetUtcNow());
            form.Status = article.Status;
        }
        await PopulateAsync(form, ct);
        return View("Edit", form);
    }

    [HttpPost("{id:guid}/{operation:regex(^(publish|unpublish|delete)$)}")]
    public async Task<IActionResult> Change(Guid id, string operation, string? version, CancellationToken ct)
    {
        try
        {
            var change = await blog.ChangeArticleAsync(id, ParseVersion(version) ?? [], operation, ct);
            Saved(change);
        }
        catch (BlogValidationException exception)
        {
            TempData["BlogError"] = exception.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Preview")]
    public async Task<IActionResult> Preview([FromForm] BlogArticleForm form, CancellationToken ct)
    {
        if (form.Markdown?.Length > 200_000)
            return BadRequest();
        var images = await blog.ListImagesAsync(form.Id, form.EditToken, ct);
        var descriptions = form.ToImageText();
        var entries = images.ToDictionary(x => x.Id, x => descriptions.TryGetValue(x.Id, out var text)
            ? x with { Alt = text.Alt ?? "", Caption = text.Caption } : x);
        return Content(renderer.Render(form.Markdown ?? "", entries, admin: true).Html, "text/html; charset=utf-8");
    }

    private async Task PopulateAsync(BlogArticleForm form, CancellationToken ct)
    {
        form.Categories = await blog.ListTermsAsync(BlogKind.Category, ct);
        form.TagChoices = await blog.ListTermsAsync(BlogKind.Tag, ct);
        form.Alternates = (await blog.ArticleChoicesAsync(ct)).Where(x => x.Id != form.Id).ToArray();
        await LoadImagesAsync(blog, form, form.Id, ct);
    }

    private static DateTimeOffset? ParsePublicationTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (!DateTime.TryParseExact(value, ["yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new BlogValidationException("PublishTime", "Enter a valid local publication date and time.");
        return BlogDates.FromTehran(time);
    }
}
