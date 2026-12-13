using A98M.Application.Portfolio;
using A98M.Application.Technical;
using A98M.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Route("Admin/Homepage/{culture:siteCulture}/Portrait")]
public sealed class HomepagePortraitController(IHomepagePortraits portraits, IFileStore files) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] string culture, CancellationToken ct)
    {
        var edit = await portraits.EditAsync(culture, ct);
        return View(new HomepagePortraitForm
        {
            Culture = culture,
            EditToken = Guid.NewGuid(),
            Version = edit.Version is null ? null : Convert.ToBase64String(edit.Version),
            PortraitId = edit.Portrait?.Id,
            Alt = edit.Portrait?.Alt,
            Caption = edit.Portrait?.Caption,
            Preview = edit.Portrait
        });
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromRoute] string culture, HomepagePortraitForm model, CancellationToken ct)
    {
        model.Culture = culture;
        var version = ReadVersion(model.Version);
        if (model.Version is not null && version is null)
            ModelState.AddModelError("", "The edit has an invalid version. Reload the page before saving.");

        if (ModelState.IsValid)
        {
            try
            {
                var refreshFailed = await portraits.SaveAsync(culture,
                    new(model.EditToken, model.PortraitId, model.Alt, model.Caption, version), ct);
                TempData["BlogMessage"] = refreshFailed ? "Saved. The homepage cache will rebuild on the next visit." : "Saved.";
                return RedirectToAction(nameof(Edit), new { culture });
            }
            catch (ProjectValidationException exception)
            {
                ModelState.AddModelError(exception.Field, exception.Message);
            }
            catch (HomepagePortraitConflictException exception)
            {
                ModelState.AddModelError("", exception.Message);
                Response.StatusCode = StatusCodes.Status409Conflict;
            }
        }

        if (model.PortraitId is { } id)
            model.Preview = await portraits.PreviewAsync(culture, id, model.EditToken, ct);
        return View(nameof(Edit), model);
    }

    [HttpPost("Upload")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Upload([FromRoute] string culture, Guid editToken, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Choose an image to upload." });

        try
        {
            await using var stream = file.OpenReadStream();
            var image = await portraits.UploadAsync(culture, editToken, stream, ct);
            var width = image.Sizes[^1].Width;
            return Json(new { image.Id, Url = Url.Action(nameof(Preview), new { culture, id = image.Id, width, editToken }) });
        }
        catch (Exception exception) when (exception is InvalidDataException or ProjectValidationException)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpGet("Preview/{id:guid}/{width:int}.webp")]
    public async Task<IActionResult> Preview([FromRoute] string culture, Guid id, int width, Guid editToken, CancellationToken ct)
    {
        var key = await portraits.ResolveAsync(culture, id, width, editToken, ct);
        if (key is null)
            return NotFound();

        try
        {
            return File(files.OpenRead(key), "image/webp");
        }
        catch (IOException exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return NotFound();
        }
    }

    private static byte[]? ReadVersion(string? value)
    {
        Span<byte> bytes = stackalloc byte[8];
        return value is not null && Convert.TryFromBase64String(value, bytes, out var length) && length == bytes.Length
            ? bytes.ToArray()
            : null;
    }
}
