using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace FLexMK;

sealed partial class Dashboard
{
    List<Profile> profiles => model.Profiles;

    const int MinPlayers = 2;
    const int MaxPlayers = 4;

    record Entry(Border Preview, Button Remove, ComboBox Person, ComboBox Character, NumberBox[] Counts)
    {
        public bool UseFavorite { get; set; }
    }

    bool updatingOptions;
    readonly List<Entry> fields = [];
    async Task Register()
    {
        var form = new StackPanel
        {
            Spacing = 14,
            MinWidth = 310
        };
        var mode = new ComboBox
        {
            Header = "Cadastro",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = profiles.Select(p => Profile.Key(p.Name)).Prepend("+ Novo jogador").ToArray(),
            SelectedIndex = 0
        };
        var name = new TextBox
        {
            Header = "Nome ou apelido",
            PlaceholderText = "Como aparecerá no placar",
            MaxLength = 32,
            CharacterCasing = CharacterCasing.Upper
        };
        var favorite = new ComboBox
        {
            Header = "Personagem preferido (opcional)",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = Profile.Characters.Prepend("Sem preferência").ToArray(),
            SelectedIndex = 0
        };
        var error = Label("", 14);
        form.Children.Add(mode);
        form.Children.Add(name);
        form.Children.Add(favorite);
        form.Children.Add(error);
        var dialog = new ContentDialog
        {
            XamlRoot = root.XamlRoot,
            RequestedTheme = ElementTheme.Dark,
            Title = "Jogadores",
            Content = form,
            PrimaryButtonText = "Cadastrar",
            CloseButtonText = "Cancelar"
        };
        mode.SelectionChanged += (_, _) =>
        {
            var existing = profiles.ElementAtOrDefault(mode.SelectedIndex - 1);
            name.IsReadOnly = existing != null;
            name.Text = Profile.Key(existing?.Name ?? "");
            favorite.SelectedIndex = Array.IndexOf(Profile.Characters, existing?.Favorite) + 1;
            dialog.PrimaryButtonText = existing == null ? "Cadastrar" : "Salvar preferência";
            error.Text = "";
        };
        dialog.PrimaryButtonClick += async (_, args) =>
        {
            var deferral = args.GetDeferral();
            try
            {
                string input = name.Text, choice = favorite.SelectedIndex > 0 ? (string)favorite.SelectedItem : "";
                bool edit = mode.SelectedIndex > 0;
                await model.SaveProfile(input, choice, edit);
            }
            catch (Exception ex)
            {
                args.Cancel = true;
                error.Text = ex.Message;
            }
            finally
            {
                deferral.Complete();
            }
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            return;
        await model.ReloadProfiles();
    }

    Profile SelectedProfile(Entry entry) => profiles.FirstOrDefault(p => Profile.Key(p.Name) == entry.Person.SelectedItem as string);
    void RefreshOptions()
    {
        if (updatingOptions)
            return;
        updatingOptions = true;
        try
        {
            var selections = fields.Select(entry => new SelectionViewModel(entry.Person.SelectedIndex > 0 ? (string)entry.Person.SelectedItem : null, (string)entry.Character.SelectedItem, entry.UseFavorite)).ToArray();
            SelectionViewModel.Update(selections, profiles);
            for (int i = 0; i < fields.Count; i++)
            {
                var selection = selections[i];
                Apply(fields[i].Person, selection.People, selection.SelectedPerson);
                Apply(fields[i].Character, selection.Characters, selection.SelectedCharacter);
            }

            static void Apply(ComboBox box, string[] options, string selected)
            {
                if (!box.Items.Cast<string>().SequenceEqual(options))
                    box.ItemsSource = options;
                box.SelectedIndex = Array.IndexOf(options, selected);
            }
        }
        finally
        {
            updatingOptions = false;
        }
        model.PreviewCharacters(fields.Select(entry => (string)entry.Character.SelectedItem));
    }

    void AddPlayer()
    {
        if (fields.Count >= MaxPlayers)
            return;
        AddColumn(new("", "", -1, -1, -1));
        ArrangeInputs();
    }

    void RemovePlayer(Entry entry)
    {
        if (fields.Count <= MinPlayers || !fields.Remove(entry))
            return;
        ArrangeInputs();
    }

    void ArrangeInputs()
    {
        int players = fields.Count;
        RefreshOptions();
        columns.MinWidth = 112 + 150 * players;
        panel.MinWidth = Math.Max(columns.MinWidth, result.MinWidth);
        SetupTable(columns, players, "", "Personagem", "Jogador", "1º lugar", "2º lugar", players == 2 ? "" : "3º lugar");
        addPlayer.IsEnabled = players < MaxPlayers;
        Cell(columns, addPlayer, 0, 0);
        for (int i = 0; i < players; i++)
        {
            var entry = fields[i];
            entry.Person.PlaceholderText = Player.DefaultName(i);
            entry.Remove.IsEnabled = players > MinPlayers;
            var removeLabel = $"Remover jogador {i + 1}";
            AutomationProperties.SetName(entry.Remove, removeLabel);
            ToolTipService.SetToolTip(entry.Remove, removeLabel);
            Cell(columns, entry.Preview, 0, i + 1);
            Cell(columns, entry.Remove, 0, i + 1);
            Cell(columns, entry.Character, 1, i + 1);
            Cell(columns, entry.Person, 2, i + 1);
            for (int j = 0; j < Math.Min(players, 3); j++)
            {
                AutomationProperties.SetName(entry.Counts[j], $"Jogador {i + 1}, {j + 1}º lugar");
                Cell(columns, entry.Counts[j], j + 3, i + 1);
            }
        }
    }

    void AddColumn(Player p)
    {
        var person = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            PlaceholderText = Player.DefaultName(fields.Count),
            ItemsSource = profiles.Select(x => Profile.Key(x.Name)).Prepend(Player.DefaultName(fields.Count)).ToArray()
        };
        person.SelectedIndex = profiles.FindIndex(profile => Profile.Key(profile.Name) == Profile.Key(p.Alias ?? "")) + 1;
        var detected = CharacterName(p.Character);
        var character = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            PlaceholderText = "Personagem",
            ItemsSource = Profile.Characters.Prepend("Selecione").ToArray()
        };
        character.SelectedIndex = Array.IndexOf(Profile.Characters, detected) + 1;
        var preview = CharacterCard();
        preview.Child = Portrait(detected);
        int[] values = [p.First, p.Second, p.Third];
        var numbers = new NumberBox[3];
        for (int j = 0; j < 3; j++)
        {
            numbers[j] = new NumberBox
            {
                SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                Minimum = 0,
                Maximum = 999,
                SmallChange = 1,
                Value = values[j] < 0 ? double.NaN : values[j],
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
        }

        var remove = new Button
        {
            Content = new FontIcon { Glyph = "\uE711", FontSize = 12 },
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new(0, 5, 5, 0),
            Width = 26,
            Height = 26,
            Padding = new(0),
            CornerRadius = new(13),
            Background = new SolidColorBrush(Color.FromArgb(255, 197, 43, 56)),
            Foreground = new SolidColorBrush(Microsoft.UI.Colors.White)
        };
        var entry = new Entry(preview, remove, person, character, numbers)
        {
            UseFavorite = detected == null
        };
        remove.Click += (_, _) => RemovePlayer(entry);
        character.SelectionChanged += (_, _) =>
        {
            preview.Child = Portrait(CharacterName((string)character.SelectedItem));
            if (updatingOptions)
                return;
            entry.UseFavorite = false;
            RefreshOptions();
        };
        person.SelectionChanged += (_, _) =>
        {
            if (updatingOptions)
                return;
            if (character.SelectedIndex == 0)
                entry.UseFavorite = true;
            RefreshOptions();
        };
        fields.Add(entry);
    }
}
