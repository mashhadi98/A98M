using A98M.Application.Portfolio;
using A98M.Application.Technical;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Controllers;

public sealed class HomepageMediaController(IHomepagePortraits portraits, IFileStore files) : Controller
{
    [AcceptVerbs("GET", "HEAD", Route = "/media/homepage/{culture:siteCulture}/{id:guid}/{width:int}.webp")]
    public async Task<IActionResult> Image([FromRoute] string culture, Guid id, int width, CancellationToken ct)
    {
        var key = await portraits.ResolveAsync(culture, id, width, previewToken: null, ct);
        if (key is null)
            return NotFound();

        try
        {
            var file = files.OpenRead(key);
            Response.Headers.CacheControl = "public, no-cache";
            return File(file, "image/webp");
        }
        catch (IOException exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return NotFound();
        }
    }
}
