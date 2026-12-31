namespace FLexMK;

public static class Ranking
{
    public static Score[] Calculate(Player[] players)
    {
        int races = players.Sum(p => p.First);
        if (players.Length is < 2 or > 4 || races <= 0 || players.Sum(p => p.Second) != races || players.Sum(p => p.Third) != (players.Length == 2 ? 0 : races))
            throw new InvalidDataException("Confira os totais de cada colocação.");
        return players.Select((p, index) =>
        {
            int last = races - p.First - p.Second - p.Third;
            if (last < 0 || (players.Length < 4 && last != 0) || Math.Min(p.First, Math.Min(p.Second, p.Third)) < 0)
                throw new InvalidDataException("Confira as colocações de " + p.DisplayName(index));
            return new Score(p, last) { DisplayName = p.DisplayName(index) };
        }).OrderByDescending(s => s.Points).ToArray();
    }
}
