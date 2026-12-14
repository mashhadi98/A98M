namespace A98M.Web.Portfolio;

public sealed class ResumeOptions
{
    public ResumeProfile Persian { get; init; } = new();
    public ResumeProfile English { get; init; } = new();
}

public sealed class ResumeProfile
{
    public string? Name { get; init; }
    public string? Role { get; init; }
    public string? PortraitPath { get; init; }
    public string? PrintPath { get; init; }
    public string? DownloadPath { get; init; }
    public string[] Summary { get; init; } = [];
    public ResumeEducation[] Education { get; init; } = [];
    public ResumeSkillGroup[] Skills { get; init; } = [];
    public ResumeSkillGroup[] Languages { get; init; } = [];
    public ResumeProject[] Projects { get; init; } = [];
}

public sealed class ResumeEducation
{
    public string Qualification { get; init; } = "";
    public string Institution { get; init; } = "";
    public string? Period { get; init; }
    public string? Detail { get; init; }
}

public sealed class ResumeSkillGroup
{
    public string Heading { get; init; } = "";
    public string[] Items { get; init; } = [];
}

public sealed class ResumeProject
{
    public string Name { get; init; } = "";
    public string? Period { get; init; }
}
