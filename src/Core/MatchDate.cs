using System.Globalization;

namespace FLexMK;

public record MatchDate(DateOnly Day, TimeOnly? Time = null)
{
    public override string ToString()
    {
        var day = Day.ToString("dd/MM/yy", CultureInfo.InvariantCulture);
        return Time is { } time ? day + " " + time.ToString("HH:mm", CultureInfo.InvariantCulture) : day;
    }
}
