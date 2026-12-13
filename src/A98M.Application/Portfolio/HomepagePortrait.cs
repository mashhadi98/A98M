namespace A98M.Application.Portfolio;

public static class HomepagePortraitRoutes
{
    public static string Image(string culture, Guid id, int width) => $"/media/homepage/{culture}/{id:D}/{width}.webp";
}

public sealed record HomepagePortraitEdit(byte[]? Version, ProjectImage? Portrait);
public sealed record HomepagePortraitInput(Guid EditToken, Guid? PortraitId, string? Alt, string? Caption, byte[]? Version);

public sealed class HomepagePortraitConflictException()
    : Exception("The Hero changed in another session. Reload the page before saving.");

public interface IHomepagePortraits
{
    Task<HomepagePortraitEdit> EditAsync(string culture, CancellationToken ct);
    Task<ProjectImage> UploadAsync(string culture, Guid editToken, Stream content, CancellationToken ct);
    Task<ProjectImage?> PreviewAsync(string culture, Guid id, Guid editToken, CancellationToken ct);
    Task<bool> SaveAsync(string culture, HomepagePortraitInput input, CancellationToken ct);
    Task<string?> ResolveAsync(string culture, Guid id, int width, Guid? previewToken, CancellationToken ct);
}
