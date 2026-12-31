using System.ComponentModel;

namespace FLexMK;

sealed class DashboardViewModel(IStore store) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;
    public List<Profile> Profiles { get; private set; } = [];
    public List<Match> History { get; private set; } = [];
    readonly Dictionary<long, string[]> pendingCharacters = [];

    public HistoryItemViewModel HistoryItem(Match match) =>
        new(match, Profiles, pendingCharacters.GetValueOrDefault(match.Id, []));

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

    async Task Refresh(long id)
    {
        History = await Task.Run(store.History);
        await Select(History.FirstOrDefault(match => match.Id == id) ?? History.First());
    }

    public async Task Import(byte[] data, string name, MatchDate date) => await Refresh(await Task.Run(() => store.Add(data, name, date)));
    public async Task Select(Match match)
    {
        Current = match;
        Photo = null;
        Players = match.Players;
        Notify(nameof(Current));
        Report(HistoryItemViewModel.DisplayDate(match));
        if (!match.HasPhoto)
            return;
        Report("Abrindo imagem local…");
        Photo = await Task.Run(() => PhotoDecoder.Decode(store.Photo(match.Id)));
        if (PhotoReady != null)
            await PhotoReady(Photo);
        await PrepareEditor();
    }

    public event Func<byte[], Task> PhotoReady;
    public event Action EditorReady;
    async Task PrepareEditor()
    {
        bool valid = Players != null;
        if (!valid)
        {
            Report("Lendo as colocações…");
            try
            {
                var detected = await Task.Run(() => PhotoReader.Read(Photo));
                Players = SelectionViewModel.SuggestPlayers(detected, Profiles);
                Ranking.Calculate(Players);
                valid = true;
                Notify(nameof(Players));
            }
            catch
            {
                Players ??= [];
            }
        }

        Report(valid ? "Confira os jogadores, personagens e colocações antes de salvar." : "Leitura incompleta. Tire outra foto de frente, com o placar inteiro, ou preencha os campos abaixo.");
        EditorReady?.Invoke();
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
        await Refresh(id);
        Report("Placar salvo neste computador.");
    }
}
