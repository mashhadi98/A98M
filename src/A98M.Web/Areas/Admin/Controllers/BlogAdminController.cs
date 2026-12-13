using A98M.Application.Blog;
using A98M.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Area("Admin")]
public abstract class BlogAdminController : Controller
{
    protected async Task LoadImagesAsync(IBlogAdministration blog, BlogSeoForm form, Guid? id, CancellationToken ct)
    {
        if (form.EditToken == Guid.Empty)
            form.EditToken = Guid.NewGuid();
        form.AvailableImages = await blog.ListImagesAsync(id, form.EditToken, ct);
        foreach (var image in form.AvailableImages)
            form.Images.TryAdd(image.Id, new BlogImageTextForm { Alt = image.Alt, Caption = image.Caption });
    }

    protected void Error(BlogValidationException exception) => ModelState.AddModelError(exception.Field, exception.Message);

    protected void Saved(BlogChange change) => TempData["BlogMessage"] = change.CacheRefreshFailed
        ? "Saved to SQL Server. Some public cache entries will be rebuilt on demand."
        : "Saved.";

    protected static byte[]? ParseVersion(string? version)
    {
        if (string.IsNullOrEmpty(version))
            return null;
        try
        {
            var bytes = Convert.FromBase64String(version);
            return bytes.Length == 8 ? bytes : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
