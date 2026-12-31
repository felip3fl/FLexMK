namespace FLexMK;

public record Match(long Id, string Title, Player[] Players, bool HasPhoto)
{
    public Player[] DetectedPlayers { get; init; }
    public override string ToString() => Title + (Players == null ? "  ·  Pendente" : "");
}
