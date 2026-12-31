using System.ComponentModel;

namespace FLexMK;

sealed class DashboardViewModel(IStore store, Func<byte[], Task<Player[]>> readPhoto = null) : INotifyPropertyChanged
{
    readonly Func<byte[], Task<Player[]>> recognize = readPhoto ?? PhotoReader.Read;
    public event PropertyChangedEventHandler PropertyChanged;
    public List<Profile> Profiles { get; private set; } = [];
    public List<Match> History { get; private set; } = [];
    readonly Dictionary<long, string[]> pendingCharacters = [];

    public HistoryItemViewModel HistoryItem(Match match) =>
        new(match, Profiles, pendingCharacters.GetValueOrDefault(match.Id));

    public void PreviewCharacters(IEnumerable<string> characters)
    {
        if (Current is not { Players: null })
            return;
        pendingCharacters[Current.Id] = characters.Select(Profile.CharacterName).OfType<string>().ToArray();
        Notify(nameof(History));
    }
    public Match Current { get; private set; }
    public byte[] Photo { get; private set; }
    public Player[] Players { get; private set; }
    public bool Busy { get; private set; }
    public string Status { get; private set; } = "";

    void Notify(string property) => PropertyChanged?.Invoke(this, new(property));
    void Report(string message)
    {
        Status = message;
        Notify(nameof(Status));
    }

    public async Task Run(Func<Task> action)
    {
        if (Busy)
            return;
        Busy = true;
        Notify(nameof(Busy));
        try
        {
            await action();
        }
        catch (Exception error)
        {
            Report("Não foi possível concluir. " + error.Message);
        }
        finally
        {
            Busy = false;
            Notify(nameof(Busy));
        }
    }

    public async Task Initialize()
    {
        await Task.Run(store.Init);
        Profiles = await Task.Run(store.Profiles);
        await Refresh(0);
    }

    async Task Refresh(long id, byte[] preview = null)
    {
        History = await Task.Run(store.History);
        var match = History.FirstOrDefault(match => match.Id == id);
        await Select(match ?? History.First(), match == null ? null : preview);
    }

    public async Task Import(byte[] data, string name, MatchDate date)
    {
        Report("Lendo as colocações…");
        var preview = await Task.Run(() => PhotoDecoder.Decode(data));
        var detected = await ReadPlacements(preview);
        var id = await Task.Run(() => store.Add(data, name, date, detected, preview));
        await Refresh(id, preview);
    }

    async Task<Player[]> ReadPlacements(byte[] preview)
    {
        try
        {
            return await Task.Run(() => recognize(preview));
        }
        catch
        {
            return [];
        }
    }

    public Task Select(Match match) => Select(match, null);

    async Task Select(Match match, byte[] preview)
    {
        Current = match;
        Photo = null;
        Players = match.Players;
        Notify(nameof(Current));
        Report(HistoryItemViewModel.DisplayDate(match));
        if (!match.HasPhoto)
            return;
        PrepareEditor(match);
        Photo = preview ?? await Task.Run(() => store.LoadPreview(match.Id));
        if (PhotoReady != null)
            await PhotoReady(Photo);
    }

    public event Func<byte[], Task> PhotoReady;
    public event Action EditorReady;
    void PrepareEditor(Match match)
    {
        bool valid = Players != null || RestoreReading(match.DetectedPlayers);
        Report(valid ? "Confira os jogadores, personagens e colocações antes de salvar." : "Placar incompleto. Preencha os campos abaixo ou abra outra foto.");
        EditorReady?.Invoke();
    }

    bool RestoreReading(Player[] detected)
    {
        Players = SelectionViewModel.SuggestPlayers(detected ?? [], Profiles);
        if (Players.Length == 0)
            return false;
        try
        {
            Ranking.Calculate(Players);
        }
        catch (InvalidDataException)
        {
            return false;
        }
        Notify(nameof(Players));
        return true;
    }

    public Task SaveProfile(string name, string favorite, bool edit) => Task.Run(() => store.SaveProfile(name, favorite, edit));
    public async Task ReloadProfiles()
    {
        Profiles = await Task.Run(store.Profiles);
        Notify(nameof(Profiles));
        Report("Cadastro salvo. O jogador está disponível na lista do placar.");
    }

    public async Task Save(IEnumerable<PlayerInput> inputs, int count)
    {
        var players = inputs.Take(count).Select(input => input.ToPlayer(count)).ToArray();
        Ranking.Calculate(players);
        var id = Current.Id;
        await Task.Run(() => store.Save(id, players));
        pendingCharacters.Remove(id);
        await Refresh(id, Photo);
        Report("Placar salvo neste computador.");
    }
}
