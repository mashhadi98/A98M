using A98M.Application.Blog;

namespace A98M.Web.Blog;

public sealed record BlogArchiveModel(BlogQuery Query, BlogPage Page, IReadOnlyDictionary<Guid, long> Views);
public sealed record BlogDetailModel(string Culture, BlogArticlePage Article, BlogBody Body, long Views,
    IReadOnlyList<BlogTagLink> Categories);
public sealed record BlogHead(BlogSeoOutput Seo, string Culture, string Origin, string? StructuredData = null,
    string? Published = null, string? Modified = null, Func<Guid, int?, string>? ImagePath = null,
    string? TranslationPath = null)
{
    public string Absolute(string path) => Origin.TrimEnd('/') + path;
}
