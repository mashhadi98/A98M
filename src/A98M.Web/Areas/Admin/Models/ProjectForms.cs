using System.ComponentModel.DataAnnotations;
using A98M.Application.Portfolio;
using A98M.Domain.Blog;
using A98M.Domain.Portfolio;

namespace A98M.Web.Areas.Admin.Models;

public class ProjectSeoForm : BlogSeoForm
{
    public override string AdminImagePath(Guid imageId) => PortfolioRoutes.Image(imageId, admin: true);

    public ProjectSeo ToProjectSeo() => new(SeoTitle, SeoDescription, SocialTitle, SocialDescription, SocialImageId, NoIndex);
    public Dictionary<Guid, ProjectImageText> ImageText() =>
        Images.ToDictionary(x => x.Key, x => new ProjectImageText(x.Value.Alt, x.Value.Caption));

    public void LoadProjectSeo(ProjectSeo seo) => LoadSeo(
        new BlogSeo(seo.Title, seo.Description, seo.SocialTitle, seo.SocialDescription, seo.SocialImageId), seo.NoIndex);
}

public sealed class ProjectForm : ProjectSeoForm
{
    public Guid? Id { get; set; }
    [Required, StringLength(220)] public string Title { get; set; } = "";
    [StringLength(160)] public string? Slug { get; set; }
    [Required, StringLength(500)] public string Summary { get; set; } = "";
    [StringLength(160)] public string? CategoryLabel { get; set; }
    [Required, StringLength(160)] public string Role { get; set; } = "";
    [Required, StringLength(200_000)] public string Markdown { get; set; } = "";
    [StringLength(2048)] public string? DemoUrl { get; set; }
    [StringLength(2048)] public string? GithubUrl { get; set; }
    public string? Technologies { get; set; }
    public Guid? CoverId { get; set; }
    public Guid? AlternateId { get; set; }
    public IReadOnlyList<ProjectChoice> Alternates { get; set; } = [];
    public IReadOnlyList<string> Suggestions { get; set; } = [];
}
