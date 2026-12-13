using System.ComponentModel.DataAnnotations;
using A98M.Application.Blog;
using A98M.Domain.Blog;

namespace A98M.Web.Areas.Admin.Models;

public class BlogSeoForm
{
    [Required] public string Culture { get; set; } = "fa";
    public Guid EditToken { get; set; } = Guid.NewGuid();
    public string? Version { get; set; }
    [StringLength(220)] public string? SeoTitle { get; set; }
    [StringLength(500)] public string? SeoDescription { get; set; }
    [StringLength(220)] public string? SocialTitle { get; set; }
    [StringLength(500)] public string? SocialDescription { get; set; }
    public Guid? SocialImageId { get; set; }
    public bool NoIndex { get; set; }
    public Dictionary<Guid, BlogImageTextForm> Images { get; set; } = [];
    public IReadOnlyList<BlogImage> AvailableImages { get; set; } = [];
    public virtual string AdminImagePath(Guid imageId) => BlogRoutes.Image(imageId, admin: true);

    public BlogSeo ToSeo() => new(SeoTitle, SeoDescription, SocialTitle, SocialDescription, SocialImageId);

    public Dictionary<Guid, ImageText> ToImageText() =>
        Images.ToDictionary(x => x.Key, x => new ImageText(x.Value.Alt, x.Value.Caption));

    public void LoadSeo(BlogSeo seo, bool noIndex)
    {
        SeoTitle = seo.Title;
        SeoDescription = seo.Description;
        SocialTitle = seo.SocialTitle;
        SocialDescription = seo.SocialDescription;
        SocialImageId = seo.SocialImageId;
        NoIndex = noIndex;
    }
}

public sealed class BlogImageTextForm
{
    [StringLength(250)] public string? Alt { get; set; }
    [StringLength(500)] public string? Caption { get; set; }
}

public sealed class BlogArticleForm : BlogSeoForm
{
    public Guid? Id { get; set; }
    [Required, StringLength(220)] public string Title { get; set; } = "";
    [StringLength(160)] public string? Slug { get; set; }
    [Required, StringLength(500)] public string Summary { get; set; } = "";
    [Required, StringLength(200_000)] public string Markdown { get; set; } = "";
    public Guid CategoryId { get; set; }
    public Guid[] Tags { get; set; } = [];
    public Guid? CoverId { get; set; }
    public Guid? AlternateId { get; set; }
    [StringLength(2048)] public string? CanonicalUrl { get; set; }
    public string? PublishTime { get; set; }
    public DateTimeOffset? OriginalPublication { get; set; }
    public bool PublicationDateLocked { get; set; }
    public PublicationStatus Status { get; set; }
    public IReadOnlyList<BlogTerm> Categories { get; set; } = [];
    public IReadOnlyList<BlogTerm> TagChoices { get; set; } = [];
    public IReadOnlyList<BlogChoice> Alternates { get; set; } = [];
}

public sealed class BlogTermForm : BlogSeoForm
{
    public Guid? Id { get; set; }
    public BlogKind Kind { get; set; }
    [Required, StringLength(160)] public string Name { get; set; } = "";
    [StringLength(160)] public string? Slug { get; set; }
    public Guid? AlternateId { get; set; }
    public IReadOnlyList<BlogTerm> Alternates { get; set; } = [];
}
