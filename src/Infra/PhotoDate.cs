using System.Globalization;
using System.Text.RegularExpressions;
using RegexMatch = System.Text.RegularExpressions.Match;
using Windows.Storage;

namespace FLexMK;

public static class PhotoDate
{
    static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
    const string Separator = @"[ ._-]+(?:de[ ._-]+)?";
    const string Month = @"(?:\d{1,2}|\p{L}{3,9})";
    const string Year = @"(?:19|20)\d{2}";
    const string Day = @"\d{1,2}";
    const string YearFirst = $@"{Year}{Separator}{Month}{Separator}{Day}";
    const string DayFirst = $@"{Day}{Separator}{Month}{Separator}(?:{Year}|\d{{2}})";
    const string Calendar = $@"{YearFirst}|{DayFirst}|\d{{8}}";
    const string CompactTime = @"\d{4}(?:\d{2}(?:\d{3})?)?";
    const string SeparatedTime = @"\d{1,2}[:h._-]\d{2}(?:[:m._-]\d{2})?";
    const string Clock = $@"[ T._-]+(?:(?:às|at) +)?(?<time>{SeparatedTime}|{CompactTime})(?: ?(?<period>am|pm))?";
    const string Timestamp = $@"(?<!\d)(?<day>{Calendar})(?:{Clock}|(?<=\d{{8}})(?<time>{CompactTime}))?(?!\d)";
    static readonly Regex Dates = new(Timestamp, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly string[] Formats = ["yyyyMMdd", "ddMMyyyy", "MMddyyyy", "yyyy M d", "d M yyyy", "M d yyyy", "d M yy",
        "d MMMM yyyy", "d MMM yyyy", "yyyy MMMM d", "yyyy MMM d"];

    public static async Task<MatchDate> Read(StorageFile file)
    {
        if (FromName(file.Name) is { } date)
            return date;

        var taken = await CaptureTime(file);
        var timestamp = taken ?? (await file.GetBasicPropertiesAsync()).DateModified.LocalDateTime;
        return new(DateOnly.FromDateTime(timestamp), TimeOnly.FromDateTime(timestamp));
    }

    static async Task<DateTime?> CaptureTime(StorageFile file)
    {
        try
        {
            var properties = await file.Properties.GetImagePropertiesAsync();
            return properties.DateTaken.Year > 1601 ? properties.DateTaken.LocalDateTime : null;
        }
        catch (Exception error) when (error is IOException or System.Runtime.InteropServices.COMException or ArgumentException)
        {
            return null;
        }
    }

    public static MatchDate FromName(string name)
    {
        foreach (RegexMatch candidate in Dates.Matches(Path.GetFileNameWithoutExtension(name)))
        {
            var day = Regex.Replace(candidate.Groups["day"].Value, Separator, " ", RegexOptions.IgnoreCase);
            if (DateOnly.TryParseExact(day, Formats, Portuguese, DateTimeStyles.None, out var date) && date.Year is >= 1900 and <= 2099)
                return new(date, ReadTime(candidate));
        }

        return null;
    }

    static TimeOnly? ReadTime(RegexMatch candidate)
    {
        var digits = Regex.Replace(candidate.Groups["time"].Value, @"\D", "");
        var period = candidate.Groups["period"].Value;
        if (digits.Length == 9)
            digits = digits[..6];
        if (digits.Length is 3 or 5)
            digits = "0" + digits;
        var format = period.Length == 0 ? "HH" : "hh";
        format += digits.Length > 4 ? "mmss" : "mm";
        if (period.Length > 0)
            format += "tt";
        return TimeOnly.TryParseExact(digits + period, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;
    }
}
