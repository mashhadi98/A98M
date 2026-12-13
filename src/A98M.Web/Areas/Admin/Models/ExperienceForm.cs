using System.ComponentModel.DataAnnotations;

namespace A98M.Web.Areas.Admin.Models;

public sealed class ExperienceForm
{
    public Guid? Id { get; set; }
    public string? Version { get; set; }
    public string? AnchorKey { get; set; }
    [Required] public string Culture { get; set; } = "fa";
    [Required, StringLength(160)] public string Company { get; set; } = "";
    [Required, StringLength(160)] public string Title { get; set; } = "";
    public string? StartYear { get; set; }
    public int? StartMonth { get; set; }
    public string? EndYear { get; set; }
    public int? EndMonth { get; set; }
    [Required, StringLength(500)] public string Summary { get; set; } = "";
    [StringLength(200_000)] public string? MarkdownDetails { get; set; }
    public string? Technologies { get; set; }
    public IReadOnlyList<string> Suggestions { get; set; } = [];
}
