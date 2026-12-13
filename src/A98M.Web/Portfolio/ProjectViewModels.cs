using A98M.Application.Blog;
using A98M.Application.Portfolio;
using A98M.Web.Blog;

namespace A98M.Web.Portfolio;

public sealed record ProjectArchiveModel(string Culture, int Number, ProjectPage Page);
public sealed record ProjectDetailModel(string Culture, ProjectDetail Project, BlogBody Body);
public sealed record ProjectImageModel(ProjectImage Image, bool Eager = false);

internal static class ProjectViewModels
{
    internal static BlogImage ToSharedImage(ProjectImage image) => new(image.Id, image.Alt, image.Caption,
        image.Sizes.Select(x => new BlogImageSize(x.Width, x.Height)).ToArray());
}
