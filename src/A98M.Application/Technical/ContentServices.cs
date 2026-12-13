namespace A98M.Application.Technical;

public interface IFileStore
{
    Task<string> SaveAsync(Stream content, CancellationToken cancellationToken = default);
    Stream OpenRead(string key);
    void Delete(string key);
}

public interface IMarkdownRenderer
{
    string Render(string markdown);
}

public interface IImageProcessor
{
    Task<IReadOnlyList<WebpVariant>> CreateWebpVariantsAsync(Stream content,
        CancellationToken cancellationToken = default);
}

public sealed record WebpVariant(int Width, int Height, byte[] Content);

