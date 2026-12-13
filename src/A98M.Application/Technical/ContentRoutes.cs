using System.Text;
using System.Text.RegularExpressions;

namespace A98M.Application.Technical;

public static partial class ContentRoutes
{
    public static bool IsCulture(string culture) => culture is "fa" or "en";
    public static string OtherCulture(string culture) => culture == "fa" ? "en" : "fa";

    public static string NormalizeSlug(string input)
    {
        var normalized = input.Normalize(NormalizationForm.FormKC).ToLowerInvariant().Replace('ي', 'ی').Replace('ك', 'ک');
        return SlugSeparator().Replace(normalized, "-").Trim('-');
    }

    [GeneratedRegex(@"[^\p{L}\p{M}\p{Nd}]+", RegexOptions.CultureInvariant)]
    private static partial Regex SlugSeparator();
}
