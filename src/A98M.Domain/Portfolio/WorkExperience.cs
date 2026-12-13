namespace A98M.Domain.Portfolio;

public sealed class WorkExperience
{
    public Guid Id { get; set; }
    public string Culture { get; set; } = "";
    public string Company { get; set; } = "";
    public string Title { get; set; } = "";
    public DateOnly StartMonth { get; set; }
    public DateOnly? EndMonth { get; set; }
    public string Summary { get; set; } = "";
    public string? MarkdownDetails { get; set; }
    public int SortOrder { get; set; }
    public string AnchorKey { get; set; } = "";
    public byte[] Version { get; set; } = [];
    public List<ExperienceTechnology> Technologies { get; set; } = [];
}

public sealed class ExperienceTechnology
{
    public Guid ExperienceId { get; set; }
    public Guid TechnologyId { get; set; }
    public Technology Technology { get; set; } = null!;
    public int Position { get; set; }
}
