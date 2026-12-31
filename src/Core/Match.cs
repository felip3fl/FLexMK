namespace FLexMK;

public record Match(long Id, string Title, Player[] Players, bool HasPhoto)
{
    public override string ToString() => Title + (Players == null ? "  ·  Pendente" : "");
}
