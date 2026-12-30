namespace Placar;

public record Player(string Character, string Alias, int First, int Second, int Third)
{
    public string Name => string.IsNullOrWhiteSpace(Alias) ? Character : Profile.Key(Alias);
}
