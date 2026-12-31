namespace FLexMK;

public record Score(Player Player, int Fourth)
{
    public string DisplayName { get; init; } = Player.Name;
    public Placement[] Placements { get; } = [new(Player.First, 9), new(Player.Second, 6), new(Player.Third, 3), new(Fourth, 1)];
    public int Points => Placements.Sum(place => place.Points);
}
