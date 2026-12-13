using System.Globalization;

namespace A98M.Web.Blog;

public static class BlogDates
{
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");

    public static DateTime TehranTime(DateTimeOffset utc) => TimeZoneInfo.ConvertTime(utc, Tehran).DateTime;

    public static string EditTime(DateTimeOffset utc) =>
        TehranTime(utc).ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);

    public static string TehranLabel(DateTimeOffset utc) =>
        TehranTime(utc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static DateTimeOffset FromTehran(DateTime local)
    {
        var time = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        return new DateTimeOffset(time, Tehran.GetUtcOffset(time)).ToUniversalTime();
    }

    public static string Date(DateTimeOffset utc, string culture)
    {
        var format = CultureInfo.GetCultureInfo("en-US");
        if (culture == "fa")
        {
            format = (CultureInfo)CultureInfo.GetCultureInfo("fa-IR").Clone();
            format.DateTimeFormat.Calendar = new PersianCalendar();
        }
        var date = TehranTime(utc).ToString("d MMMM yyyy", format);
        return culture == "fa"
            ? string.Concat(date.Select(character => character is >= '0' and <= '9' ? (char)('۰' + character - '0') : character))
            : date;
    }

    public static string Iso(DateTimeOffset utc) => utc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
}
