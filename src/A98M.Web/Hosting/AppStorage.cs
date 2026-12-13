namespace A98M.Web.Hosting;

internal sealed record AppStorage(string Root)
{
    public string Files => Path.Combine(Root, "files");
    public string Keys => Path.Combine(Root, "keys");
    public string Logs => Path.Combine(Root, "logs");

    public static AppStorage Create(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configured = configuration["Storage:RootPath"];
        if (environment.IsProduction() &&
            (string.IsNullOrWhiteSpace(configured) || !Path.IsPathFullyQualified(configured)))
            throw new InvalidOperationException("Production requires an absolute Storage:RootPath.");

        var root = Path.GetFullPath(string.IsNullOrWhiteSpace(configured) ? ".local" : configured,
            environment.ContentRootPath);
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        if (Contains(webRoot, root) || (environment.IsProduction() && Contains(environment.ContentRootPath, root)))
            throw new InvalidOperationException("Storage must be outside the public directory and, in Production, the publish directory.");

        var storage = new AppStorage(root);
        Directory.CreateDirectory(storage.Files);
        Directory.CreateDirectory(storage.Keys);
        Directory.CreateDirectory(storage.Logs);
        return storage;
    }

    private static bool Contains(string parent, string path)
    {
        var relative = Path.GetRelativePath(parent, path);
        return !Path.IsPathRooted(relative) && relative != ".." &&
               !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }
}

