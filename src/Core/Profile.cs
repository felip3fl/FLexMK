namespace Placar;

public record Profile(string Name, string Favorite)
{
    public static readonly string[] Characters = ["Mario", "Luigi", "Peach", "Toad", "Yoshi", "Donkey Kong", "Wario", "Bowser"];
    public static string Key(string name) => name.Trim().Normalize().ToUpperInvariant();
    public static string CharacterName(string value)
    {
        var name = value?.Trim();
        if (string.Equals(name, "DK", StringComparison.OrdinalIgnoreCase))
            return "Donkey Kong";
        return Characters.FirstOrDefault(c => c.Equals(name, StringComparison.OrdinalIgnoreCase));
    }
}
