using System.Text;
using A98M.Application.Blog;
using A98M.Application.Technical;
using A98M.Infrastructure.Blog;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.Options;

namespace A98M.Web.Blog;

public sealed record BlogHeading(string Id, string Title, int Level);
public sealed record BlogBody(string Html, IReadOnlyList<BlogHeading> Headings, int ReadingMinutes);

public sealed class BlogBodyRenderer(IMarkdownRenderer markdown, IOptions<BlogOptions> options)
{
    public BlogBody Render(string content, IReadOnlyDictionary<Guid, BlogImage> assets, bool admin = false,
        string? headingPrefix = null)
    {
        var parser = new HtmlParser();
        var document = parser.ParseDocument(markdown.Render(content));
        var container = document.Body!;
        var headings = new List<BlogHeading>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var original in container.QuerySelectorAll("h1,h2,h3,h4,h5,h6").ToArray())
        {
            var level = original.LocalName[1] - '0';
            var heading = original;
            if (level == 1)
            {
                level = 2;
                heading = document.CreateElement("h2");
                heading.InnerHtml = original.InnerHtml;
                original.Replace(heading);
            }

            var text = heading.TextContent.Trim();
            var normalized = text.Normalize(NormalizationForm.FormKC).ToLowerInvariant();
            var fragment = new StringBuilder(headingPrefix is null ? "section-" : headingPrefix + "-section-");
            foreach (var rune in normalized.EnumerateRunes())
            {
                if (Rune.IsLetterOrDigit(rune))
                    fragment.Append(rune.ToString());
                else if (fragment[^1] != '-')
                    fragment.Append('-');
            }
            var basis = fragment.ToString().TrimEnd('-');
            var id = basis;
            for (var suffix = 2; !ids.Add(id); suffix++)
                id = basis + "-" + suffix;
            heading.Id = id;
            headings.Add(new BlogHeading(id, text, level));
        }

        foreach (var image in container.QuerySelectorAll("img").ToArray())
        {
            var src = image.GetAttribute("src");
            var last = src?.Split('/').LastOrDefault();
            if (src is null || !(src.StartsWith("/media/blog/", StringComparison.OrdinalIgnoreCase) ||
                src.StartsWith("/Admin/Blog/Media/", StringComparison.OrdinalIgnoreCase)) ||
                !Guid.TryParseExact(last, "D", out var id) || !assets.TryGetValue(id, out var asset))
            {
                image.Remove();
                continue;
            }

            var size = asset.Sizes.LastOrDefault();
            if (size is null)
            {
                image.Remove();
                continue;
            }

            image.SetAttribute("src", BlogRoutes.Image(id, size.Width, admin));
            image.SetAttribute("srcset", ImageSrcSet(asset, admin));
            image.SetAttribute("sizes", "(max-width: 760px) 100vw, 760px");
            image.SetAttribute("width", size.Width.ToString());
            image.SetAttribute("height", size.Height.ToString());
            image.SetAttribute("alt", asset.Alt);
            image.SetAttribute("loading", "lazy");
            image.SetAttribute("decoding", "async");
            image.RemoveAttribute("title");

            if (image.Closest("a") is { } imageLink)
                imageLink.Replace(imageLink.ChildNodes.ToArray());

            if (asset.Caption is { Length: > 0 } caption && image.ParentElement is { LocalName: "p" } paragraph &&
                paragraph.Children.Length == 1 && string.IsNullOrWhiteSpace(paragraph.TextContent))
            {
                var figure = document.CreateElement("figure");
                var label = document.CreateElement("figcaption");
                label.TextContent = caption;
                paragraph.Replace(figure);
                figure.Append(image, label);
            }
        }

        var origin = new Uri(options.Value.Origin);
        foreach (var link in container.QuerySelectorAll("a[href]"))
        {
            var href = link.GetAttribute("href");
            if (Uri.TryCreate(origin, href, out var target) && target.Scheme is "http" or "https" &&
                !string.Equals(target.Host, origin.Host, StringComparison.OrdinalIgnoreCase))
            {
                link.SetAttribute("target", "_blank");
                link.SetAttribute("rel", "noopener noreferrer");
                link.ClassList.Add("external-link");
            }
        }

        foreach (var table in container.QuerySelectorAll("table").ToArray())
        {
            var wrapper = document.CreateElement("div");
            wrapper.ClassName = "table-scroll";
            wrapper.SetAttribute("tabindex", "0");
            table.Replace(wrapper);
            wrapper.Append(table);
        }

        var words = container.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        return new BlogBody(container.InnerHtml, headings.ToArray(), Math.Max(1, (words + 199) / 200));
    }

    public static string ImageSrcSet(BlogImage image, bool admin = false) => string.Join(", ",
        image.Sizes.Select(item => $"{BlogRoutes.Image(image.Id, item.Width, admin)} {item.Width}w"));
}
