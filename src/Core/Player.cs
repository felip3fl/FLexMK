namespace Placar;

public record Player(string Character, string Alias, int First, int Second, int Third)
{
    public static string DefaultName(int index) => $"Jogador {index + 1}";
    public string DisplayName(int index) => string.IsNullOrWhiteSpace(Alias) ? DefaultName(index) : Name;
    public string Name => string.IsNullOrWhiteSpace(Alias) ? Character : Profile.Key(Alias);
}
