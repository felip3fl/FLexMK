using System.Globalization;

namespace FLexMK;

sealed record HistoryCharacter(string Name, int Place = 0, bool Favorite = false)
{
    public string Medal => Place == 0 ? "" : ResultViewModel.Medals[Place - 1];
}

sealed class HistoryItemViewModel
{
    static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
    static readonly string[] DateFormats = ["d/M/yy", "d/M/yyyy", "d/M/yy H:mm", "d/M/yyyy H:mm"];

    public static string DisplayDate(Match match)
    {
        var value = match.HasPhoto ? match.Title.Split(" · ", 2)[0] : match.Title.Replace("Excel · ", "");
        var timestamp = match.HasPhoto ? value : value.Replace(' ', '/');
        if (!DateTime.TryParseExact(timestamp, DateFormats, Portuguese, DateTimeStyles.None, out var date))
            return value;
        return date.ToString(timestamp.Contains(':') ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy", Portuguese);
    }

    public string Date { get; }
    public bool Processed { get; }
    public string Status => Processed ? "Processado" : "Pendente";
    public HistoryCharacter[] Characters { get; }

    public HistoryItemViewModel(Match match, IEnumerable<Profile> profiles, string[] preview)
    {
        Date = DisplayDate(match);
        Processed = match.Players != null;
        if (!Processed)
        {
            preview ??= (match.DetectedPlayers ?? []).Select(player => Profile.CharacterName(player.Character)).OfType<string>().ToArray();
            Characters = preview.Select(name => new HistoryCharacter(name)).ToArray();
            return;
        }

        var result = new ResultViewModel(match.Players, profiles);
        Characters = result.Scores.Select(score =>
        {
            var (name, favorite, _) = result.PortraitFor(score);
            int place = Array.FindIndex(result.Scores, other => other.Points == score.Points) + 1;
            return new HistoryCharacter(name, place, favorite);
        }).ToArray();
    }
}
