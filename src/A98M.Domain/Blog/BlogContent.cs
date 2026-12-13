namespace A98M.Domain.Blog;

public enum BlogKind { Article, Category, Tag, Landing }
public enum PublicationStatus { Draft, Published, Unpublished }

public sealed record BlogSeo(string? Title = null, string? Description = null, string? SocialTitle = null,
    string? SocialDescription = null, Guid? SocialImageId = null);

public sealed class BlogArticle
{
    public Guid Id { get; set; }
    public string Culture { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Markdown { get; set; } = "";
    public Guid CategoryId { get; set; }
    public BlogCategory Category { get; set; } = null!;
    public List<BlogArticleTag> Tags { get; set; } = [];
    public Guid? CoverId { get; set; }
    public Guid? AlternateId { get; set; }
    public Guid? CanonicalArticleId { get; set; }
    public BlogSeo Seo { get; set; } = new();
    public bool NoIndex { get; set; }
    public PublicationStatus Status { get; set; }
    public DateTimeOffset? PublishAtUtc { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset ModifiedUtc { get; set; }
    public BlogArticleViews Metrics { get; set; } = null!;
    public byte[] Version { get; set; } = [];

    public bool IsPublic(DateTimeOffset now) =>
        Status == PublicationStatus.Published && PublishAtUtc <= now;

    public bool PublicationDateLocked(DateTimeOffset now) =>
        Status == PublicationStatus.Unpublished || IsPublic(now);
}

public sealed class BlogArticleViews
{
    public Guid ArticleId { get; set; }
    public long Count { get; set; }
}

public abstract class BlogTerm
{
    public Guid Id { get; set; }
    public string Culture { get; set; } = "";
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public Guid? AlternateId { get; set; }
    public BlogSeo Seo { get; set; } = new();
    public bool NoIndex { get; set; }
    public byte[] Version { get; set; } = [];
}

public sealed class BlogCategory : BlogTerm;
public sealed class BlogTag : BlogTerm;

public sealed class BlogArticleTag
{
    public Guid ArticleId { get; set; }
    public Guid TagId { get; set; }
    public BlogTag Tag { get; set; } = null!;
}

public sealed class BlogLanding
{
    public Guid Id { get; set; }
    public string Culture { get; set; } = "";
    public BlogSeo Seo { get; set; } = new();
    public bool NoIndex { get; set; }
    public byte[] Version { get; set; } = [];
}

public sealed class BlogUrl
{
    public string Culture { get; set; } = "";
    public BlogKind Kind { get; set; }
    public string Slug { get; set; } = "";
    public Guid? TargetId { get; set; }
    public bool Current { get; set; }
}

public sealed class BlogMedia
{
    public Guid Id { get; set; }
    public Guid EditToken { get; set; }
    public Guid? OwnerId { get; set; }
    public BlogKind? OwnerKind { get; set; }
    public string Alt { get; set; } = "";
    public string? Caption { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? RetiredUtc { get; set; }
    public List<BlogMediaVariant> Variants { get; set; } = [];
}

public sealed class BlogMediaVariant
{
    public int Width { get; set; }
    public int Height { get; set; }
    public string FileKey { get; set; } = "";
}
