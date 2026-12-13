using System.Globalization;
using A98M.Application.Blog;
using A98M.Application.Portfolio;
using A98M.Web.Areas.Admin.Models;
using A98M.Web.Blog;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Route("Admin/Experiences")]
public sealed class ExperiencesController(IExperienceAdministration experiences, BlogBodyRenderer renderer)
    : BlogAdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? culture, string? q, int page = 1, CancellationToken ct = default) =>
        View(await experiences.ListAsync(culture, q, page, ct));

    [HttpGet("Create")]
    public async Task<IActionResult> Create(string? culture, CancellationToken ct)
    {
        var form = new ExperienceForm { Culture = culture == "en" ? "en" : "fa" };
        await PopulateAsync(form, ct);
        return View("Edit", form);
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var entry = await experiences.FindAsync(id, ct);
        if (entry is null)
            return NotFound();

        var start = ExperienceCalendar.Parts(entry.Culture, entry.StartMonth);
        var form = new ExperienceForm
        {
            Id = entry.Id, Version = Convert.ToBase64String(entry.Version), AnchorKey = entry.AnchorKey,
            Culture = entry.Culture, Company = entry.Company, Title = entry.Title, Summary = entry.Summary,
            StartYear = start.Year.ToString(CultureInfo.InvariantCulture), StartMonth = start.Month,
            MarkdownDetails = entry.MarkdownDetails, Technologies = string.Join(Environment.NewLine,
                entry.Technologies.OrderBy(link => link.Position).Select(link => link.Technology.Name))
        };
        if (entry.EndMonth is { } end)
        {
            var date = ExperienceCalendar.Parts(entry.Culture, end);
            form.EndYear = date.Year.ToString(CultureInfo.InvariantCulture);
            form.EndMonth = date.Month;
        }

        await PopulateAsync(form, ct);
        return View(form);
    }

    [HttpPost("Save")]
    public async Task<IActionResult> Save(ExperienceForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                if (!ExperienceCalendar.TryMonth(form.Culture, form.StartYear, form.StartMonth, out var start))
                    throw new ExperienceValidationException("StartYear", "Enter a valid start month and year.");

                DateOnly? end = null;
                if (!string.IsNullOrWhiteSpace(form.EndYear) || form.EndMonth is not null)
                {
                    if (!ExperienceCalendar.TryMonth(form.Culture, form.EndYear, form.EndMonth, out var date))
                        throw new ExperienceValidationException("EndYear", "Enter both a valid end month and year, or leave both blank.");
                    end = date;
                }

                var names = (form.Technologies ?? "").Split(['\r', '\n'],
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var result = await experiences.SaveAsync(new ExperienceInput(form.Id, form.Culture, form.Company, form.Title,
                    start, end, form.Summary, form.MarkdownDetails, names, ParseVersion(form.Version)), ct);
                Report(result);
                return RedirectToAction(nameof(Edit), new { id = result.Id });
            }
            catch (ExperienceValidationException exception)
            {
                ModelState.AddModelError(exception.Field, exception.Message);
            }
        }

        if (form.Id is { } id && await experiences.FindAsync(id, ct) is { } current)
            form.AnchorKey = current.AnchorKey;
        await PopulateAsync(form, ct);
        return View("Edit", form);
    }

    [HttpPost("Delete/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, string? version, CancellationToken ct)
    {
        try
        {
            Report(await experiences.DeleteAsync(id, ParseVersion(version) ?? [], ct));
        }
        catch (ExperienceValidationException exception)
        {
            TempData["BlogError"] = exception.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Preview")]
    public IActionResult Preview(string? markdownDetails)
    {
        if (markdownDetails?.Length > 200_000)
            return BadRequest();
        return Content(renderer.Render(markdownDetails ?? "", new Dictionary<Guid, BlogImage>()).Html,
            "text/html; charset=utf-8");
    }

    private async Task PopulateAsync(ExperienceForm form, CancellationToken ct) =>
        form.Suggestions = await experiences.TechnologyNamesAsync(ct);

    private void Report(ExperienceChange change) => Saved(new BlogChange(change.Id, change.CacheRefreshFailed));
}
