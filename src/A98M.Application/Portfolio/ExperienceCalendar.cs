using System.Globalization;
using A98M.Application.Technical;

namespace A98M.Application.Portfolio;

public static class ExperienceCalendar
{
    private static readonly CultureInfo PersianFormat = CreatePersianFormat();

    public static bool TryMonth(string culture, string? yearText, int? month, out DateOnly date)
    {
        date = default;
        if (!ContentRoutes.IsCulture(culture) || string.IsNullOrWhiteSpace(yearText) || month is not (>= 1 and <= 12))
            return false;

        var normalized = string.Concat(yearText.Trim().Select(character => character switch
        {
            >= '۰' and <= '۹' => (char)('0' + character - '۰'),
            >= '٠' and <= '٩' => (char)('0' + character - '٠'),
            _ => character
        }));
        if (!int.TryParse(normalized, NumberStyles.None, CultureInfo.InvariantCulture, out var year))
            return false;

        try
        {
            date = culture == "fa"
                ? DateOnly.FromDateTime(new PersianCalendar().ToDateTime(year, month.Value, 1, 0, 0, 0, 0))
                : new DateOnly(year, month.Value, 1);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    public static bool IsMonth(string culture, DateOnly value)
    {
        if (!ContentRoutes.IsCulture(culture))
            return false;
        return culture == "fa"
            ? value >= DateOnly.FromDateTime(new PersianCalendar().MinSupportedDateTime) &&
              new PersianCalendar().GetDayOfMonth(value.ToDateTime(TimeOnly.MinValue)) == 1
            : value.Day == 1;
    }

    public static (int Year, int Month) Parts(string culture, DateOnly date)
    {
        if (culture != "fa")
            return (date.Year, date.Month);

        var persian = new PersianCalendar();
        var value = date.ToDateTime(TimeOnly.MinValue);
        return (persian.GetYear(value), persian.GetMonth(value));
    }

    public static IReadOnlyList<string> MonthNames(string culture) =>
        (culture == "fa" ? PersianFormat : CultureInfo.GetCultureInfo("en-US")).DateTimeFormat.MonthNames.Take(12).ToArray();

    public static string Range(string culture, DateOnly start, DateOnly? end)
    {
        var current = culture == "fa" ? "اکنون" : "Present";
        return $"{Label(culture, start)} – {(end is { } month ? Label(culture, month) : current)}";
    }

    private static string Label(string culture, DateOnly value)
    {
        var text = value.ToString("MMMM yyyy", culture == "fa" ? PersianFormat : CultureInfo.GetCultureInfo("en-US"));
        return culture == "fa" ? string.Concat(text.Select(character => character is >= '0' and <= '9'
            ? (char)('۰' + character - '0') : character)) : text;
    }

    private static CultureInfo CreatePersianFormat()
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("fa-IR").Clone();
        culture.DateTimeFormat.Calendar = new PersianCalendar();
        return CultureInfo.ReadOnly(culture);
    }
}
