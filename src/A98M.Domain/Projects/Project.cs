namespace A98M.Domain.Projects;

public sealed class Project
{
    public Guid Id { get; set; }
    public required string Language { get; init; }
    public required string Title { get; set; }
    public required string Slug { get; set; }
    public required string Summary { get; set; }
    public string? CategoryLabel { get; set; }
    public required string MarkdownBody { get; set; }
    public required string Role { get; set; }
    public string? DemoUrl { get; set; }
    public string? GithubUrl { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public byte[] Version { get; private set; } = [];
    public ProjectCover? Cover { get; set; }
    public List<ProjectTechnology> Technologies { get; } = [];
}

public sealed class Technology
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
}

public sealed class ProjectTechnology
{
    public Guid ProjectId { get; init; }
    public Guid TechnologyId { get; init; }
    public Technology Technology { get; set; } = null!;
    public int Position { get; set; }
}

public sealed class FeaturedProject
{
    public Guid ProjectId { get; init; }
    public required string Language { get; init; }
    public int Position { get; set; }
}

// The project owns its cover. The cover ID changes on replacement so old URLs cannot serve the new file.
public sealed class ProjectCover
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; init; }
    public required string Alt { get; set; }
    public List<ProjectCoverVariant> Variants { get; } = [];
}

public sealed class ProjectCoverVariant
{
    public int Width { get; init; }
    public int Height { get; init; }
    public required string FileKey { get; init; }
}

// Current and old paths share a key with tombstones, reserving each slug in its language.
public sealed class ProjectUrl
{
    public required string Language { get; init; }
    public required string Slug { get; init; }
    public Guid? ProjectId { get; set; }
    public bool IsCurrent { get; set; }
    public DateTimeOffset? DeletedAtUtc { get; set; }
}
