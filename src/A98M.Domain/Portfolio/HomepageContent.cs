using System.Text.Json;

namespace A98M.Domain.Portfolio;

public enum HomepageSectionKey
{
    Hero, Expertise, CaseStudies, FeaturedArticles, CareerJourney, Services, AboutMe, ContactCta
}

public record HomepageCopy(string? Title = null, string? Description = null)
{
    internal virtual void Validate()
    {
        HomepageValue.Text(Title, 220, nameof(Title));
        HomepageValue.Text(Description, 2000, nameof(Description));
    }
}

public sealed record HomepageLink(string Label, string? Url = null)
{
    internal void Validate()
    {
        HomepageValue.Text(Label, 120, nameof(Label), required: true);
        HomepageValue.Url(Url, nameof(Url));
    }
}

public sealed record HomepageHero(string? Title = null, string? Description = null,
    string? Prompt = null, IReadOnlyList<string>? Lines = null, IReadOnlyList<string>? Tags = null,
    HomepageLink? PrimaryCta = null, HomepageLink? SecondaryCta = null, Guid? PortraitId = null)
    : HomepageCopy(Title, Description)
{
    internal override void Validate()
    {
        base.Validate();
        HomepageValue.Text(Prompt, 160, nameof(Prompt));
        foreach (var line in Lines ?? [])
            HomepageValue.Text(line, 500, nameof(Lines), required: true);
        HomepageValue.Tags(Tags ?? []);
        PrimaryCta?.Validate();
        SecondaryCta?.Validate();
        if (PortraitId == Guid.Empty)
            throw new ArgumentException("Select a valid portrait.", nameof(PortraitId));
    }
}

public sealed record HomepageAbout(string? Title = null, string? Description = null, HomepageLink? ResumeCta = null)
    : HomepageCopy(Title, Description)
{
    internal override void Validate()
    {
        base.Validate();
        ResumeCta?.Validate();
    }
}

public sealed record HomepageContact(string? Title = null, string? Description = null,
    string? ButtonLabel = null, string? SuccessMessage = null) : HomepageCopy(Title, Description)
{
    internal override void Validate()
    {
        base.Validate();
        HomepageValue.Text(ButtonLabel, 120, nameof(ButtonLabel));
        HomepageValue.Text(SuccessMessage, 500, nameof(SuccessMessage));
    }
}

public sealed class HomepageContent
{
    private HomepageContent() { }

    public HomepageContent(string culture, HomepageSectionKey sectionKey, HomepageCopy fields, DateTimeOffset now)
    {
        HomepageValue.Culture(culture);
        Id = Guid.NewGuid();
        Culture = culture;
        SectionKey = sectionKey;
        Update(fields, now);
    }

    public Guid Id { get; private set; }
    public string Culture { get; private set; } = null!;
    public HomepageSectionKey SectionKey { get; private set; }
    public string? FieldsJson { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public byte[] Version { get; private set; } = [];

    public void Update(HomepageCopy fields, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(fields);
        var type = SectionKey switch
        {
            HomepageSectionKey.Hero => typeof(HomepageHero),
            HomepageSectionKey.AboutMe => typeof(HomepageAbout),
            HomepageSectionKey.ContactCta => typeof(HomepageContact),
            HomepageSectionKey.Expertise or HomepageSectionKey.CaseStudies or HomepageSectionKey.FeaturedArticles
                or HomepageSectionKey.CareerJourney or HomepageSectionKey.Services => typeof(HomepageCopy),
            _ => throw new ArgumentOutOfRangeException(nameof(SectionKey))
        };
        if (fields.GetType() != type)
            throw new ArgumentException($"Unexpected content for {SectionKey}.", nameof(fields));

        fields.Validate();
        FieldsJson = JsonSerializer.Serialize(fields, type);
        UpdatedAtUtc = now.ToUniversalTime();
    }

    public T? ReadFields<T>() where T : HomepageCopy =>
        FieldsJson is null ? null : JsonSerializer.Deserialize<T>(FieldsJson);
}

public sealed class HomepageExpertiseCard
{
    private HomepageExpertiseCard() { }

    public HomepageExpertiseCard(string culture, int sortOrder, string title, string summary, string icon,
        IReadOnlyList<string> tags, string? linkUrl = null)
    {
        HomepageValue.Card(culture, sortOrder, title, summary, icon);
        HomepageValue.Tags(tags);
        HomepageValue.Url(linkUrl, nameof(linkUrl));
        Id = Guid.NewGuid();
        Culture = culture;
        SortOrder = sortOrder;
        Title = title;
        Summary = summary;
        Icon = icon;
        TagsJson = JsonSerializer.Serialize(tags);
        LinkUrl = linkUrl;
    }

    public Guid Id { get; private set; }
    public string Culture { get; private set; } = null!;
    public int SortOrder { get; private set; }
    public string Title { get; private set; } = null!;
    public string Summary { get; private set; } = null!;
    public string Icon { get; private set; } = null!;
    public string TagsJson { get; private set; } = null!;
    public string? LinkUrl { get; private set; }

    public IReadOnlyList<string> ReadTags() => JsonSerializer.Deserialize<string[]>(TagsJson) ?? [];
}

public sealed class HomepageServiceCard
{
    private HomepageServiceCard() { }

    public HomepageServiceCard(string culture, int sortOrder, string title, string summary, string icon)
    {
        HomepageValue.Card(culture, sortOrder, title, summary, icon);
        Id = Guid.NewGuid();
        Culture = culture;
        SortOrder = sortOrder;
        Title = title;
        Summary = summary;
        Icon = icon;
    }

    public Guid Id { get; private set; }
    public string Culture { get; private set; } = null!;
    public int SortOrder { get; private set; }
    public string Title { get; private set; } = null!;
    public string Summary { get; private set; } = null!;
    public string Icon { get; private set; } = null!;
}

public sealed class HomepageStat
{
    private HomepageStat() { }

    public HomepageStat(string culture, int sortOrder, string label, string value)
    {
        HomepageValue.Culture(culture);
        ArgumentOutOfRangeException.ThrowIfLessThan(sortOrder, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sortOrder, 3);
        HomepageValue.Text(label, 120, nameof(label), required: true);
        HomepageValue.Text(value, 80, nameof(value), required: true);
        Id = Guid.NewGuid();
        Culture = culture;
        SortOrder = sortOrder;
        Label = label;
        Value = value;
    }

    public Guid Id { get; private set; }
    public string Culture { get; private set; } = null!;
    public int SortOrder { get; private set; }
    public string Label { get; private set; } = null!;
    public string Value { get; private set; } = null!;
}

internal static class HomepageValue
{
    public static void Culture(string culture)
    {
        if (culture is not ("fa" or "en"))
            throw new ArgumentException("Choose a supported homepage language.", nameof(culture));
    }

    public static void Card(string culture, int sortOrder, string title, string summary, string icon)
    {
        Culture(culture);
        ArgumentOutOfRangeException.ThrowIfLessThan(sortOrder, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sortOrder, 4);
        Text(title, 220, nameof(title), required: true);
        Text(summary, 500, nameof(summary), required: true);
        Text(icon, 80, nameof(icon), required: true);
    }

    public static void Text(string? value, int maximum, string name, bool required = false)
    {
        if (value?.Length > maximum || (required && string.IsNullOrWhiteSpace(value)))
            throw new ArgumentException($"Enter valid text of up to {maximum} characters.", name);
    }

    public static void Tags(IReadOnlyList<string> tags)
    {
        foreach (var tag in tags)
            Text(tag, 100, nameof(tags), required: true);
    }

    public static void Url(string? value, string name)
    {
        if (value is null)
            return;

        if (value.Length <= 2048 && value.IsWellFormedUrl())
            return;

        throw new ArgumentException("Enter a site-relative path or an HTTP(S) URL.", name);
    }

    private static bool IsWellFormedUrl(this string value)
    {
        if (value.StartsWith('/'))
            return !value.StartsWith("//", StringComparison.Ordinal) && !value.Contains('\\') &&
                Uri.IsWellFormedUriString(value, UriKind.Relative);

        return Uri.TryCreate(value, UriKind.Absolute, out var url) && url.IsWellFormedOriginalString() &&
            url.Scheme is "http" or "https" && url.Host.Length > 0 && url.UserInfo.Length == 0;
    }
}
