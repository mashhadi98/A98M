namespace A98M.Web.Portfolio;

using System.Globalization;
using A98M.Application.Portfolio;

public sealed record HomepageViewModel(HomepageResult Home, IReadOnlyDictionary<Guid, long> ArticleViews)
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
    string? Link = null, string? LinkLabel = null);

public sealed record HomepageEmptyState(string Message, string? Link = null, string? LinkLabel = null);
