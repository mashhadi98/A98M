using A98M.Application.Portfolio;
using A98M.Application.Technical;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Route("Admin/Projects/Media")]
public sealed class ProjectMediaController(IProjectMedia media, IFileStore files) : BlogAdminController
{
    [HttpPost("Upload")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid editToken, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Choose an image to upload." });

        try
        {
            await using var stream = file.OpenReadStream();
            var image = await media.UploadAsync(editToken, stream, ct);
            return Json(new { image.Id, Url = PortfolioRoutes.Image(image.Id, admin: true) });
        }
        catch (Exception exception) when (exception is InvalidDataException or ProjectValidationException)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpGet("{id:guid}")]
    [HttpGet("{id:guid}/{width:int}.webp")]
    public async Task<IActionResult> Image(Guid id, int? width, CancellationToken ct)
    {
        var key = await media.ResolveAsync(id, width, true, ct);
        if (key is null)
            return NotFound();
        try
        {
            return File(files.OpenRead(key), "image/webp");
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
    }
}
