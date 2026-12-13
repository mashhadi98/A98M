using A98M.Application.Portfolio;

namespace A98M.Web.Portfolio;

public sealed record CareerJourneyModel(string Culture, ExperienceResult Experience);
public sealed record ResumeExperience(ExperienceItem Item, string? DetailsHtml);
public sealed record ResumeViewModel(string Culture, IReadOnlyList<ResumeExperience> Experience);
