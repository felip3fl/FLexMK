namespace FLexMK;

static class SelfTest
{
    static async Task CheckPhotoDates(byte[] png)
    {
        (string Name, string Expected)[] cases =
        [
            ("IMG_20261225_181408.heic", "25/12/26 18:14"),
            ("20240229080530.jpg", "29/02/24 08:05"),
            ("WhatsApp Image 2025-03-07 at 6.14.08 PM.jpeg", "07/03/25 18:14"),
            ("placar_7-3-2025_9h05.png", "07/03/25 09:05"),
            ("IMG-20240302-WA0001.jpg", "02/03/24"),
            ("partida 3 de março de 2024.webp", "03/03/24"),
            ("25012024.jpg", "25/01/24"),
            ("PXL_20240307_134526123.jpg", "07/03/24 13:45"),
            ("Screenshot_2024-12-31-23-59-01.png", "31/12/24 23:59"),
            ("12-31-2024.jpg", "31/12/24"),
            ("2024-05-02_25-70.jpg", "02/05/24"),
            ("04.05.26.png", "04/05/26"),
            ("2025-02-29.jpg", null),
            ("IMG_123456789.jpg", null),
            ("sem data.jpg", null)
        ];
        foreach (var (name, expected) in cases)
        {
            var actual = PhotoDate.FromName(name);
            if (actual?.ToString() != expected)
                throw new Exception($"Data incorreta em {name}. Resultado {actual}");
        }

        var folder = Directory.CreateTempSubdirectory();
        var copy = Path.Combine(folder.FullName, "placar.heic");
        var screenshot = Path.Combine(folder.FullName, "print.png");
        var dated = Path.Combine(folder.FullName, "2022-03-04.heic");
        try
        {
            File.Copy("Material/20261225_181408.heic", copy);
            File.SetLastWriteTime(copy, new DateTime(2020, 1, 2));
            var file = await Windows.Storage.StorageFile.GetFileFromPathAsync(copy);
            var date = await PhotoDate.Read(file);
            if (date.ToString() != "25/12/26 18:14")
                throw new Exception($"Data de captura HEIC divergente. Resultado {date}");

            File.Copy(copy, dated);
            var named = await Windows.Storage.StorageFile.GetFileFromPathAsync(dated);
            if (await PhotoDate.Read(named) != new MatchDate(new DateOnly(2022, 3, 4)))
                throw new Exception("A data no nome deve prevalecer sobre a captura.");

            await File.WriteAllBytesAsync(screenshot, png);
            File.SetLastWriteTime(screenshot, new DateTime(2021, 4, 3, 15, 20, 0));
            var print = await Windows.Storage.StorageFile.GetFileFromPathAsync(screenshot);
            if ((await PhotoDate.Read(print)).ToString() != "03/04/21 15:20")
                throw new Exception("Imagem sem data de captura deve usar a última modificação.");
        }
        finally
        {
            File.Delete(screenshot);
            File.Delete(dated);
            File.Delete(copy);
            folder.Delete();
        }
    }

    static async Task CheckStoredReadings(string path, byte[] webp, byte[] png)
    {
        int reads = 0;
        Player[] detected = [new("Mario", "", 2, 1, 0), new("Luigi", "", 1, 2, 0)];
        Task<Player[]> Read(byte[] image)
        {
            reads++;
            if (reads == 1)
                return Task.FromResult(detected);
            if (reads == 2)
                return Task.FromResult(detected[..1]);
            throw new InvalidDataException("Leitura indisponível.");
        }

        var store = new Store(path);
        var model = new DashboardViewModel(store, Read);
        var date = new MatchDate(new DateOnly(2026, 12, 25));
        await model.Initialize();
        await model.Import(webp, "teste.webp", date);
        var id = model.Current.Id;
        if (reads != 1 || model.Current.Players != null || !model.Photo.SequenceEqual(png))
            throw new Exception("A importação deve ler uma vez e guardar a prévia sem confirmar o placar.");

        var reopened = new DashboardViewModel(new Store(path), Read);
        await reopened.Initialize();
        await reopened.Select(reopened.History.Last());
        await reopened.Select(reopened.History.First());
        if (reads != 1 || reopened.Current.Id != id || !reopened.Players.SequenceEqual(detected) ||
            !reopened.Photo.SequenceEqual(png) || reopened.HistoryItem(reopened.Current).Processed)
            throw new Exception("Reabrir a partida pendente deve recuperar a leitura sem repetir o reconhecimento.");

        store.Save(id, [detected[1], detected[0]]);
        await reopened.Initialize();
        if (reads != 1 || !reopened.Players.SequenceEqual(detected.Reverse()))
            throw new Exception("O placar confirmado deve prevalecer sobre a leitura inicial.");

        await reopened.Import(png, "parcial.png", date);
        await reopened.Initialize();
        if (reads != 2 || !reopened.Players.SequenceEqual(detected[..1]))
            throw new Exception("Uma leitura parcial deve ser preservada sem nova tentativa.");
        await reopened.Import(png, "falha.png", date);
        await reopened.Initialize();
        if (reads != 3 || reopened.Players.Length != 0)
            throw new Exception("Uma falha de leitura deve permitir edição manual sem repetir o reconhecimento.");
        store.Add(png, "antiga.png", date);
        await reopened.Initialize();
        var pending = reopened.History.Single(match => match.Title.EndsWith("parcial.png"));
        if (reads != 3 || reopened.Players.Length != 0 || reopened.HistoryItem(pending).Characters.Single().Name != "Mario")
            throw new Exception("O histórico deve mostrar os personagens guardados sem ler fotos antigas.");
    }

    public static async Task Run()
    {

        if (App.DataDirectory() != Path.GetFullPath("Dados"))
            throw new Exception("A execução pelo projeto deve usar os cadastros da pasta Dados.");
        var webp = Convert.FromBase64String("UklGRhwAAABXRUJQVlA4TA8AAAAvA8AAAAcQ9Y/+ByKi/wEA");
        var png = await PhotoDecoder.Decode(webp);
        await CheckPhotoDates(png);
        using (var image = new MemoryStream(png).AsRandomAccessStream())
        {
            var decoded = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(image);
            if (!png.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71 }) || decoded.PixelWidth != 4 || decoded.PixelHeight != 4)
                throw new Exception("Conversão de WebP para PNG divergente.");
        }

        foreach (var character in Profile.Characters)
        foreach (var suffix in new[] { "", "-feliz", "-triste" })
        {
            var file = Path.Combine(AppContext.BaseDirectory, "Personagens", character + suffix + ".png");
            using var stream = File.OpenRead(file).AsRandomAccessStream();
            var decoder = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
            if (decoder.PixelHeight == 0 || decoder.PixelWidth == 0)
                throw new Exception("Imagem inválida para " + character + suffix);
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
                var source = await Windows.Storage.StorageFile.GetFileFromPathAsync(Path.GetFullPath(file));
                var id = store.Add(original, source.Name, await PhotoDate.Read(source));
                if (source.Name == "20261225_181408.heic" && store.History().First().Title != "25/12/26 18:14 · 20261225_181408.heic")
                    throw new Exception("Data da partida divergente no histórico.");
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
                store.Save(id, players);
                if (!store.History().First().Players.SequenceEqual(players))
                    throw new Exception("Falha ao salvar uma partida com cadastro parcial.");
                var unknown = players.ToArray();
                unknown[1] = unknown[1] with { Alias = "Sem cadastro de teste" };
                Reject(() => store.Save(id, unknown));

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
            var guests = new ResultViewModel([new("", "", 0, 1, 0), new("", "", 1, 0, 0)], []);
            if (!guests.Title.Contains("Jogador 2") || !guests.Scores.Select(s => s.DisplayName).SequenceEqual(["Jogador 2", "Jogador 1"]))
                throw new Exception("A numeração dos jogadores deve seguir as colunas originais.");
            var tie = new ResultViewModel([new("", "Ana", 1, 1, 0), new("", "", 1, 1, 0)], []);
            if (!tie.Title.Contains("ANA e Jogador 2"))
                throw new Exception("Empate sem o nome do jogador não cadastrado.");
            var podium = new ResultViewModel([new("", "Ana", 0, 1, 0), new("DK", "Bia", 1, 0, 0)], [new("Ana", "Luigi")]);
            if (podium.PortraitFor(podium.Scores[0]) != ("Donkey Kong", false, "Donkey Kong-feliz") ||
                podium.PortraitFor(podium.Scores[1]) != ("Luigi", true, "Luigi-triste"))
                throw new Exception("O placar deve mostrar o vencedor feliz e o personagem preferido do perdedor triste.");
            if (tie.Scores.Any(score => !tie.IsWinner(score) || tie.PortraitFor(score).ImageName != null))
                throw new Exception("Líderes empatados sem personagem devem manter o ícone padrão.");
            await new Dashboard(model).CheckSelections();
            var profileCount = store.Profiles().Count;
            store.Init();
            if (store.Profiles().Count != profileCount)
                throw new Exception("Os nomes padrão não devem virar cadastros.");
            await CheckStoredReadings(path, webp, png);
            File.WriteAllText("test.log", "OK");
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(path);
            File.Delete(path + ".photos");
        }
    }
}

sealed partial class Dashboard
{
    async Task CheckHistory()
    {
        if (new HistoryCharacter("Mario", 4).Medal != ResultViewModel.Medals[3])
            throw new Exception("O quarto lugar no histórico deve usar o mesmo símbolo do placar final.");
        var tied = new Match(0, "25/12/26 18:14 · foto.heic",
            [new("Mario", "", 1, 1, 0), new("Luigi", "", 1, 1, 0)], true);
        var item = model.HistoryItem(tied);
        if (item.Date != "25/12/2026 18:14" || item.Status != "Processado" ||
            !item.Characters.Select(c => c.Medal).SequenceEqual(["🥇", "🥇"]))
            throw new Exception("O histórico deve ocultar o arquivo e respeitar o empate pelo primeiro lugar.");
        await model.Run(model.Initialize);
        if (!ReferenceEquals(history.SelectedItem, model.Current) || result.Children.Count < 3 || model.Busy)
            throw new Exception("Falha ao exibir a partida inicial. " + model.Status);

        if (model.Current.HasPhoto)
        {
            if (photoFrame.Background is not Microsoft.UI.Xaml.Media.ImageBrush { ImageSource: not null, Stretch: Microsoft.UI.Xaml.Media.Stretch.UniformToFill } || photo.Stretch != Microsoft.UI.Xaml.Media.Stretch.Uniform)
                throw new Exception("A prévia deve mostrar a foto inteira sobre o fundo ampliado.");
            if (photo.Source == null || fields.Count != 3)
                throw new Exception("Editor de foto incompleto. " + model.Status);

            var original = model.Current.Players;
            await model.Run(Save);
            if (!model.Current.Players.SequenceEqual(original) || status.Text != "Placar salvo neste computador.")
                throw new Exception("O editor alterou o placar salvo. " + model.Status);

            foreach (var entry in fields.Take(3))
                entry.Person.SelectedIndex = 0;
            await model.Run(Save);
            if (model.Current.Players.Any(p => !string.IsNullOrEmpty(p.Alias)) || status.Text != "Placar salvo neste computador.")
                throw new Exception("Falha ao salvar sem selecionar jogadores. " + model.Status);
            var cards = result.Children.OfType<Microsoft.UI.Xaml.Controls.Grid>().Single();
            var labels = cards.Children.OfType<Microsoft.UI.Xaml.Controls.TextBlock>().Select(label => label.Text).ToArray();
            for (int i = 0; i < 3; i++)
                if ((string)fields[i].Person.SelectedItem != $"Jogador {i + 1}" || !labels.Contains($"Jogador {i + 1}"))
                    throw new Exception("Nome padrão incorreto ao reabrir a partida.");
        }

        var imported = model.History.Last(match => !match.HasPhoto);
        history.SelectedItem = imported;
        if (model.Current != imported || photo.Source != null || photoFrame.Background != null || fields.Count != 0 || status.Text != model.HistoryItem(imported).Date)
            throw new Exception("A troca de partida não atualizou o painel.");
        if (HistoryItemViewModel.DisplayDate(imported with { Title = "Excel · 01 10 23" }) != "01/10/2023")
            throw new Exception("A data da planilha deve usar dia, mês e ano com quatro dígitos.");
    }

    async Task CheckPhotoSuggestions()
    {
        const string file = "20261225_181408.heic";
        var photo = await File.ReadAllBytesAsync(Path.Combine("Material", file));
        await model.Run(() => model.Import(photo, file, new MatchDate(new DateOnly(2026, 12, 25))));
        var yoshi = fields.Single(entry => (string)entry.Character.SelectedItem == "Yoshi");
        if (SelectedProfile(yoshi)?.Name != "Teste" || model.Players.Single(p => p.Character == "Yoshi").Alias != "Teste")
            throw new Exception("A foto nova deve sugerir o jogador de Yoshi no editor e no placar.");
        if (model.Current.Players != null)
            throw new Exception("A sugestão não deve salvar a partida automaticamente.");
        var pending = model.HistoryItem(model.Current);
        if (pending.Date != "25/12/2026")
            throw new Exception("A data da foto sem horário não deve exibir meia-noite.");
        if (pending.Status != "Pendente" || !pending.Characters.Any(c => c.Name == "Yoshi") ||
            pending.Characters.Any(c => c.Medal != ""))
            throw new Exception("O histórico deve mostrar personagens sem medalhas antes de salvar.");
        var expected = model.Players;
        await model.Run(() => model.Select(model.History.Last(match => !match.HasPhoto)));
        await model.Run(model.Initialize);
        if (model.Current.Players != null || !model.Players.SequenceEqual(expected) || fields.Count != expected.Length ||
            photoFrame.Background == null || result.Children.Count < 3)
            throw new Exception("A foto pendente deve recuperar o editor, a prévia e as colocações ao reabrir.");
        await model.Run(() => model.Select(model.History.Last(match => !match.HasPhoto)));
    }

    void CheckPlayerButtons()
    {
        if (addPlayer.IsEnabled || fields.Any(entry => !entry.Remove.IsEnabled))
            throw new Exception("Com quatro jogadores só deve ser possível remover.");
        AddPlayer();
        if (fields.Count != 4)
            throw new Exception("O placar não pode ter mais de quatro jogadores.");

        var third = fields[2];
        third.Character.SelectedItem = "Peach";
        third.Counts[0].Value = 7;
        RemovePlayer(fields[1]);
        if (fields[1] != third || (string)third.Character.SelectedItem != "Peach" || third.Counts[0].Value != 7 ||
            (string)third.Person.SelectedItem != "Jogador 2" || !third.Person.Items.Contains("ANA"))
            throw new Exception("Remover a coluna do meio deve preservar as demais e liberar o jogador removido.");

        RemovePlayer(fields[2]);
        RemovePlayer(third);
        if (fields.Count != 2 || fields.Any(entry => entry.Remove.IsEnabled) || !addPlayer.IsEnabled || columns.Children.Contains(third.Counts[2]))
            throw new Exception("Com dois jogadores a remoção e a terceira colocação devem ficar indisponíveis.");

        AddPlayer();
        if (fields.Count != 3 || !columns.Children.Contains(third.Counts[2]) || fields.Any(entry => !entry.Remove.IsEnabled) ||
            fields[2].Character.Items.Contains("Peach") || !double.IsNaN(fields[2].Counts[0].Value))
            throw new Exception("O novo jogador deve começar em branco e respeitar os personagens em uso.");
        AddPlayer();
        if (fields.Count != 4 || addPlayer.IsEnabled)
            throw new Exception("Adicionar o quarto jogador deve desabilitar o botão de inclusão.");
    }

    internal async Task CheckSelections()
    {
        try
        {
            await CheckHistory();
            await CheckPhotoSuggestions();
            profiles.Clear();
            profiles.AddRange([new("João", "Mario"), new("Ana", "Mario"), new("Felipe", "Toad")]);
            var suggestions = SelectionViewModel.SuggestPlayers([new("Toad", "", 2, 1, 0), new("Mario", "", 1, 2, 0)], profiles);
            foreach (var player in suggestions)
                AddColumn(player);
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
            CheckPlayerButtons();
        }
        finally
        {
            Close();
        }
    }
}
