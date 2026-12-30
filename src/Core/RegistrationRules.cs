namespace Placar;

public static class RegistrationRules
{
    public static void ValidatePlayers(Player[] players, IEnumerable<Profile> profiles)
    {
        var names = profiles.Select(p => p.Name).ToHashSet();
        if (players.Any(p => !names.Contains(p.Alias)))
            throw new InvalidDataException("Selecione um jogador cadastrado em cada coluna.");
        if (players.Select(p => Profile.Key(p.Alias)).Distinct().Count() != players.Length)
            throw new InvalidDataException("Selecione jogadores diferentes em cada coluna.");
        var characters = players.Select(p => Profile.CharacterName(p.Character)).Where(c => c != null).ToArray();
        if (characters.Distinct().Count() != characters.Length)
            throw new InvalidDataException("Selecione personagens diferentes em cada coluna.");
    }

    public static string ValidateProfile(string name, string favorite)
    {
        name = name.Trim();
        if (name.Length == 0)
            throw new InvalidDataException("Informe o nome do jogador.");
        if (favorite != "" && !Profile.Characters.Contains(favorite))
            throw new InvalidDataException("Personagem inválido.");
        return name;
    }
}
