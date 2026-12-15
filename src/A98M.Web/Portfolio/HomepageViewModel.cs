namespace A98M.Web.Portfolio;

using System.Globalization;
using A98M.Application.Portfolio;
using A98M.Web.Contact;

public sealed record HomepageViewModel(HomepageResult Home, IReadOnlyDictionary<Guid, long> ArticleViews, ContactForm Contact)
{
    public bool Persian => Home.Culture == "fa";
    public string Local(string fa, string en) => Persian ? fa : en;

    public string Count(long count)
    {
        var value = count.ToString("N0", CultureInfo.InvariantCulture);
        return Persian
            ? string.Concat(value.Select(c => c switch
            {
                >= '0' and <= '9' => (char)('۰' + c - '0'),
                ',' => '٬',
                _ => c
            }))
            : value;
    }

}

public sealed record HomepageHeading(string Id, string Title, string? Description,
    string? Link = null, string? LinkLabel = null, string? Kicker = null);

public sealed record HomepageEmptyState(string Message, string? Link = null, string? LinkLabel = null,
    string Icon = "bookOpen", string? Description = null);
