namespace Placar;

sealed record SelectionViewModel(string Person, string Character, bool UseFavorite)
{
    public const string Empty = "Selecione";
    public string[] People { get; private set; }
    public string[] Characters { get; private set; }
    public string SelectedPerson { get; private set; }
    public string SelectedCharacter { get; private set; }

    public static void Update(SelectionViewModel[] active, List<Profile> profiles)
    {
        Filter(active, profiles.Select(p => Profile.Key(p.Name)), item => item.Person, Player.DefaultName, (item, options, value) =>
        {
            item.People = options;
            item.SelectedPerson = value;
        });
        var reserved = active.Where(item => !item.UseFavorite).Select(item => item.Character).ToHashSet();
        string Favorite(SelectionViewModel item) => profiles.FirstOrDefault(profile => Profile.Key(profile.Name) == item.SelectedPerson)?.Favorite;
        var favorites = active.Select(Favorite).ToArray();
        string RequestedCharacter(SelectionViewModel item)
        {
            if (!item.UseFavorite)
                return item.Character;
            var favorite = Favorite(item);
            return !reserved.Contains(favorite) && favorites.Count(value => value == favorite) == 1 ? favorite : null;
        }

        Filter(active, Profile.Characters, RequestedCharacter, _ => Empty, (item, options, value) =>
        {
            item.Characters = options;
            item.SelectedCharacter = value;
        });
    }

    static void Filter(SelectionViewModel[] active, IEnumerable<string> choices, Func<SelectionViewModel, string> requested, Func<int, string> placeholder, Action<SelectionViewModel, string[], string> apply)
    {
        var taken = new HashSet<string>();
        var selected = active.Select(requested).Select(value => !string.IsNullOrEmpty(value) && value != Empty && taken.Add(value) ? value : Empty).ToArray();
        for (int i = 0; i < active.Length; i++)
        {
            var empty = placeholder(i);
            var options = choices.Where(value => value == selected[i] || !taken.Contains(value)).Prepend(empty).ToArray();
            apply(active[i], options, selected[i] == Empty ? empty : selected[i]);
        }
    }

    public static Player[] SuggestPlayers(Player[] players, List<Profile> profiles)
    {
        return players.Select(Suggest).ToArray();

        Player Suggest(Player player)
        {
            var character = Profile.CharacterName(player.Character);
            if (character == null || !string.IsNullOrWhiteSpace(player.Alias))
                return player;
            if (players.Count(other => Profile.CharacterName(other.Character) == character) != 1)
                return player;

            var matches = profiles.Where(profile => Profile.CharacterName(profile.Favorite) == character).ToArray();
            if (matches.Length != 1 || players.Any(other => Profile.Key(other.Alias ?? "") == Profile.Key(matches[0].Name)))
                return player;
            return player with { Alias = matches[0].Name };
        }
    }
}
