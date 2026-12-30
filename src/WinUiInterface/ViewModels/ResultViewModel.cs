namespace Placar;

sealed class ResultViewModel
{
    public Score[] Scores { get; }
    public string Title { get; }
    public string Summary { get; }

    public static readonly string[] Medals = ["🥇", "🥈", "🥉", "🔴"];
    readonly IEnumerable<Profile> profiles;
    public ResultViewModel(Player[] players, IEnumerable<Profile> profiles)
    {
        this.profiles = profiles;
        Scores = Ranking.Calculate(players);
        var winners = Scores.Where(IsWinner).Select(score => score.DisplayName).ToArray();
        Title = (winners.Length > 1 ? "Empate  ·  " : "Vitória  ·  ") + string.Join(" e ", winners) + "   /   " + Scores[0].Points + " pts";
        var weights = Scores[0].Placements.Select((place, index) => $"{Medals[index]} × {place.Weight}");
        Summary = $"{players.Sum(player => player.First)} corridas     •     " + string.Join("      ", weights);
    }

    public bool IsWinner(Score score) => score.Points == Scores[0].Points;

    public (string Name, bool Favorite, string ImageName) PortraitFor(Score score)
    {
        var (name, favorite) = ResolveCharacter(score.Player);
        var suffix = IsWinner(score) ? "-feliz" : "-triste";
        return (name, favorite, name == null ? null : name + suffix);
    }

    (string Name, bool Favorite) ResolveCharacter(Player player)
    {
        var name = Profile.CharacterName(player.Character);
        if (name != null || string.IsNullOrWhiteSpace(player.Alias))
            return (name, false);
        var profile = profiles.FirstOrDefault(candidate => Profile.Key(candidate.Name) == Profile.Key(player.Alias));
        var favorite = Profile.CharacterName(profile?.Favorite);
        return (favorite, favorite != null);
    }
}
