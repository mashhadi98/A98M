using A98M.Application.Portfolio;

namespace A98M.Web.Portfolio;

public sealed record ResumeExperience(ExperienceItem Item, string? DetailsHtml);
public sealed record ResumeViewModel(string Culture, ResumeProfile Profile, IReadOnlyList<ResumeExperience> Experience);
