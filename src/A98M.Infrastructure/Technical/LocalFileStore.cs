using A98M.Application.Technical;

namespace A98M.Infrastructure.Technical;

internal sealed class LocalFileStore(string root) : IFileStore
{
    public async Task<string> SaveAsync(Stream content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(root);
        var key = Guid.NewGuid().ToString("N");
        var destination = PathFor(key);
        var temporary = destination + ".tmp";
        var ownsTemporary = false;
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                             FileShare.None, 81920, FileOptions.Asynchronous))
            {
                ownsTemporary = true;
                await content.CopyToAsync(output, cancellationToken);
                await output.FlushAsync(cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination);
            return key;
        }
        finally
        {
            if (ownsTemporary)
                File.Delete(temporary);
        }
    }

    public Stream OpenRead(string key) =>
        new FileStream(PathFor(key), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    public void Delete(string key) => File.Delete(PathFor(key));

    private string PathFor(string key)
    {
        if (!Guid.TryParseExact(key, "N", out var id))
            throw new ArgumentException("Invalid file key.", nameof(key));

        return Path.Combine(root, id.ToString("N"));
    }
}

