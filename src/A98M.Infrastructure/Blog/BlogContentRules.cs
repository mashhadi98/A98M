using A98M.Application.Blog;
using A98M.Domain.Blog;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace A98M.Infrastructure.Blog;

internal static class BlogContentRules
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().DisableHtml().UsePipeTables().Build();

    public static string Slug(string? supplied, string title, BlogKind kind)
    {
        var input = string.IsNullOrWhiteSpace(supplied) ? title : supplied;
        var slug = BlogRoutes.NormalizeSlug(input);
        if (slug.Length is 0 or > 160 || (kind == BlogKind.Article && slug is "tag" or "category"))
            throw new BlogValidationException("Slug", "Enter a valid, non-reserved slug up to 160 characters.");
        return slug;
    }

    public static void ValidateCulture(string culture)
    {
        if (!BlogRoutes.IsCulture(culture))
            throw new BlogValidationException("Culture", "Choose Persian or English.");
    }

    public static string Required(string? value, string field, int max)
    {
        var text = Optional(value, field, max);
        return text ?? throw new BlogValidationException(field, "This field is required.");
    }

    public static string? Optional(string? value, string field, int max)
    {
        var text = value?.Trim();
        if (text?.Length > max)
            throw new BlogValidationException(field, $"Use at most {max} characters.");
        return string.IsNullOrEmpty(text) ? null : text;
    }

    public static BlogSeo CleanSeo(BlogSeo seo) => new(Optional(seo.Title, "SeoTitle", 220),
        Optional(seo.Description, "SeoDescription", 500), Optional(seo.SocialTitle, "SocialTitle", 220),
        Optional(seo.SocialDescription, "SocialDescription", 500), seo.SocialImageId);

    public static (string Markdown, IReadOnlySet<Guid> Images) ReadMarkdown(string? body)
    {
        var markdown = Required(body, "Markdown", 200_000);
        var document = Markdown.Parse(markdown, Pipeline);
        var images = new HashSet<Guid>();
        var replacements = new List<(int Start, int Length, string Value)>();
        foreach (var image in document.Descendants<LinkInline>().Where(link => link.IsImage))
        {
            if (!TryImageId(image.Url, out var id))
                throw new BlogValidationException("Markdown", "Upload images to the blog server before inserting them.");
            images.Add(id);
            if (string.Equals(image.Url, BlogRoutes.Image(id), StringComparison.Ordinal))
                continue;
            if (image.UrlSpan.Start < 0 || image.UrlSpan.End < image.UrlSpan.Start ||
                image.UrlSpan.End >= markdown.Length)
                throw new BlogValidationException("Markdown", "Insert the image as a Markdown image with a URL.");

            replacements.Add((image.UrlSpan.Start, image.UrlSpan.Length, BlogRoutes.Image(id)));
        }

        // Reference definitions may share spans. Apply each replacement once, from right to left.
        foreach (var entry in replacements.Distinct().OrderByDescending(entry => entry.Start))
            markdown = markdown.Remove(entry.Start, entry.Length).Insert(entry.Start, entry.Value);
        return (markdown, images);
    }

    public static bool TryImageId(string? url, out Guid id)
    {
        id = default;
        if (url is null)
            return false;
        foreach (var prefix in new[] { "/media/blog/", "/Admin/Blog/Media/" })
        {
            if (url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return Guid.TryParseExact(url[prefix.Length..], "D", out id);
        }
        return false;
    }

}
