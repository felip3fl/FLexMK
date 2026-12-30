namespace Placar;

static class SelfTest
{
    public static async Task Run()
    {
        var webp = Convert.FromBase64String("UklGRhwAAABXRUJQVlA4TA8AAAAvA8AAAAcQ9Y/+ByKi/wEA");
        var png = await PhotoDecoder.Decode(webp);
        using (var image = new MemoryStream(png).AsRandomAccessStream())
        {
            var decoded = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(image);
            if (!png.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71 }) || decoded.PixelWidth != 4 || decoded.PixelHeight != 4)
                throw new Exception("Conversão de WebP para PNG divergente.");
        }

        foreach (var character in Profile.Characters)
        {
            var file = Path.Combine(AppContext.BaseDirectory, "Personagens", character + ".png");
            using var stream = File.OpenRead(file).AsRandomAccessStream();
            var decoder = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
            if (decoder.PixelHeight == 0 || decoder.PixelWidth == 0)
                throw new Exception("Imagem inválida para " + character);
        }

        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            var store = new Store(path);
            store.Init();
            store.Init();
            var history = store.History();
            if (history.Count != 17 || history.Sum(m => m.Players.Length) != 63)
                throw new Exception("Importação divergente: " + history.Sum(m => m.Players.Length));
            void Reject(Action action)
            {
                try
                {
                    action();
                }
                catch (InvalidDataException)
                {
                    return;
                }

                throw new Exception("Validação de cadastro ausente");
            }

            var imported = history.SelectMany(m => m.Players).Select(p => Profile.Key(p.Alias)).Distinct().Count();
            if (store.Profiles().Count != imported)
                throw new Exception("Cadastro histórico divergente");
            store.SaveProfile("Teste", "Mario");
            Reject(() => store.SaveProfile(" TESTE ", ""));
            Reject(() => store.SaveProfile(" ", ""));
            store.SaveProfile("Teste", "Yoshi", true);
            store.Init();
            if (store.Profiles().Single(p => p.Name == "Teste").Favorite != "Yoshi")
                throw new Exception("Preferência perdida");
            var four = Ranking.Calculate(history.Single(m => m.Title.EndsWith("26 04 04")).Players);
            var breakdown = new Score(new Player("Mario", "Teste", 3, 2, 1), 1);
            if (!breakdown.Placements.Select(place => place.Points).SequenceEqual([27, 12, 3, 1]) || breakdown.Points != 43)
                throw new Exception("Pontuação por posição divergente do total do cartão.");
            if (four[0].Fourth != 1 || four[0].Points != 115 || four.Sum(s => s.Fourth) != 20)
                throw new Exception("Quarto lugar incorreto");
            foreach (var file in Directory.GetFiles("Material", "*.heic").Concat(Directory.GetFiles(".", "sample.*")))
            {
                var original = await File.ReadAllBytesAsync(file);
                var id = store.Add(original, file);
                if (!original.SequenceEqual(store.Photo(id)))
                    throw new Exception("Foto alterada");
                var players = await PhotoReader.Read(await PhotoDecoder.Decode(original));
                var ranking = Ranking.Calculate(players);
                if (!ranking.Select(s => s.Player.Name).SequenceEqual(["Yoshi", "Toad", "Wario"]) || !ranking.Select(s => s.Points).SequenceEqual([42, 36, 30]))
                    throw new Exception("Leitura divergente " + file);
                players[0] = players[0] with
                {
                    Alias = "Teste"
                };
                Reject(() => store.Save(id, players));
                players[1] = players[1] with
                {
                    Alias = "Teste"
                };
                players[2] = players[2] with
                {
                    Alias = store.Profiles()[0].Name
                };
                Reject(() => store.Save(id, players));
                players[1] = players[1] with
                {
                    Alias = store.Profiles()[1].Name
                };
                if (players[0].Name != "TESTE")
                    throw new Exception("Nome do jogador fora de maiúsculas.");
                var duplicate = players.ToArray();
                duplicate[0] = duplicate[0] with
                {
                    Character = "DK"
                };
                duplicate[1] = duplicate[1] with
                {
                    Character = "Donkey Kong"
                };
                Reject(() => store.Save(id, duplicate));
                store.Save(id, players);
                if (!store.History().First().Players.SequenceEqual(players))
                    throw new Exception("Erro ao salvar");
            }

            var model = new DashboardViewModel(store);
            await model.Initialize();
            if (model.History.Count != store.History().Count || model.Current.Id != model.History.First().Id)
                throw new Exception("Histórico inicial divergente.");
            Reject(() => new PlayerInput("Mario", "Teste", [double.NaN, 0, 0]).ToPlayer(2));
            if (new PlayerInput("DK", "Teste", [1, 2, double.NaN]).ToPlayer(2) != new Player("Donkey Kong", "Teste", 1, 2, 0))
                throw new Exception("Edição de dois jogadores divergente.");
            await new Dashboard(model).CheckSelections();
            File.WriteAllText("test.log", "OK");
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }
}

sealed partial class Dashboard
{
    async Task CheckHistory()
    {
        await model.Run(model.Initialize);
        if (!ReferenceEquals(history.SelectedItem, model.Current) || result.Children.Count < 3 || model.Busy)
            throw new Exception("Falha ao exibir a partida inicial. " + model.Status);

        if (model.Current.HasPhoto)
        {
            if (photo.Source == null || fields.Count != 4 || count.SelectedIndex != 1)
                throw new Exception("Editor de foto incompleto. " + model.Status);

            var original = model.Current.Players;
            await model.Run(Save);
            if (!model.Current.Players.SequenceEqual(original) || status.Text != "Placar salvo neste computador.")
                throw new Exception("O editor alterou o placar salvo. " + model.Status);
        }

        var imported = model.History.Last(match => !match.HasPhoto);
        history.SelectedItem = imported;
        if (model.Current != imported || photo.Source != null || fields.Count != 0 || status.Text != imported.Title)
            throw new Exception("A troca de partida não atualizou o painel.");
    }

    internal async Task CheckSelections()
    {
        try
        {
            await CheckHistory();
            profiles.Clear();
            profiles.AddRange([new("João", "Mario"), new("Ana", "Mario"), new("Felipe", "Toad")]);
            AddColumn(new("Toad", "", 2, 1, 0), true);
            AddColumn(new("Mario", "", 1, 2, 0), true);
            AddColumn(new("Yoshi", "Felipe", 0, 0, 0));
            if (SelectedProfile(fields[0])?.Name != "Felipe" || SelectedProfile(fields[1]) != null || (string)fields[1].Character.SelectedItem != "Mario")
                throw new Exception("A foto deve sugerir somente o jogador com preferência exclusiva.");
            if ((string)fields[2].Character.SelectedItem != "Yoshi")
                throw new Exception("Preferência substituiu o personagem salvo.");
            fields.Clear();
            for (int i = 0; i < 4; i++)
                AddColumn(new("", "", 2, 1, 0));
            ArrangeInputs();
            var first = fields[0];
            var second = fields[1];
            first.Person.SelectedItem = "JOÃO";
            if (SelectedProfile(first)?.Name != "João" || second.Person.Items.Contains("JOÃO"))
                throw new Exception("Jogador selecionado ainda disponível em outra coluna.");
            second.Person.SelectedItem = "ANA";
            if (first.Character.SelectedIndex != 0 || second.Character.SelectedIndex != 0 || !second.Character.Items.Contains("Mario"))
                throw new Exception("Preferência repetida entre jogadores.");
            first.Person.SelectedIndex = 0;
            if (!second.Person.Items.Contains("JOÃO") || (string)second.Character.SelectedItem != "Mario")
                throw new Exception("Opções não liberadas após desmarcar o jogador.");
            fields[2].Character.SelectedItem = "Peach";
            count.SelectedIndex = 0;
            if (!first.Character.Items.Contains("Peach"))
                throw new Exception("Coluna oculta bloqueou personagem.");
            first.Character.SelectedItem = "Peach";
            count.SelectedIndex = 2;
            if (fields[2].Character.SelectedIndex != 0 || (string)first.Character.SelectedItem != "Peach")
                throw new Exception("Personagem duplicado ao reativar coluna.");
        }
        finally
        {
            Close();
        }
    }
}
