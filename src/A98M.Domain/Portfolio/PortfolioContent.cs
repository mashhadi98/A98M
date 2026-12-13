namespace A98M.Domain.Portfolio;

public sealed record ProjectSeo(string? Title = null, string? Description = null, string? SocialTitle = null,
    string? SocialDescription = null, Guid? SocialImageId = null, bool NoIndex = false);

public sealed class Project
{
    public Guid Id { get; set; }
    public string Culture { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string? CategoryLabel { get; set; }
    public string Role { get; set; } = "";
    public string Markdown { get; set; } = "";
    public string? DemoUrl { get; set; }
    public string? GithubUrl { get; set; }
    public Guid CoverId { get; set; }
    public Guid? AlternateId { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
    public ProjectSeo Seo { get; set; } = new();
    public byte[] Version { get; set; } = [];
    public List<ProjectTechnology> Technologies { get; set; } = [];
}

public sealed class Technology
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
}

public sealed class ProjectTechnology
{
    public Guid ProjectId { get; set; }
    public Guid TechnologyId { get; set; }
    public Technology Technology { get; set; } = null!;
    public int Position { get; set; }
}

public sealed class FeaturedProject
{
    public string Culture { get; set; } = "";
    public int Position { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
}

public sealed class ProjectListing
{
    public Guid Id { get; set; }
    public string Culture { get; set; } = "";
    public ProjectSeo Seo { get; set; } = new();
    public byte[] Version { get; set; } = [];
}

public sealed class ProjectUrl
{
    public string Culture { get; set; } = "";
    public string Slug { get; set; } = "";
    public Guid? ProjectId { get; set; }
    public bool Current { get; set; }
}

public sealed class ProjectMedia
{
    public Guid Id { get; set; }
    public Guid EditToken { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? ListingId { get; set; }
    public string? HomepageCulture { get; set; }
    public Guid? HomepageContentId { get; set; }
    public string Alt { get; set; } = "";
    public string? Caption { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? RetiredUtc { get; set; }
    public List<ProjectMediaVariant> Variants { get; set; } = [];
}

public sealed class ProjectMediaVariant
{
    public int Width { get; set; }
    public int Height { get; set; }
    public string FileKey { get; set; } = "";
}
