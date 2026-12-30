using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Placar;

sealed partial class Dashboard
{
    List<Profile> profiles => model.Profiles;

    record Entry(Border Preview, ComboBox Person, ComboBox Character, NumberBox[] Counts)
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
            var active = fields.Take(count.SelectedIndex + 2).ToArray();
            var selections = active.Select(entry => new SelectionViewModel(entry.Person.SelectedIndex > 0 ? (string)entry.Person.SelectedItem : null, (string)entry.Character.SelectedItem, entry.UseFavorite)).ToArray();
            SelectionViewModel.Update(selections, profiles);
            for (int i = 0; i < active.Length; i++)
            {
                var selection = selections[i];
                Apply(active[i].Person, selection.People, selection.SelectedPerson);
                Apply(active[i].Character, selection.Characters, selection.SelectedCharacter);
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
    }

    void ArrangeInputs()
    {
        if (fields.Count == 0 || count.SelectedIndex < 0)
            return;
        int players = count.SelectedIndex + 2;
        RefreshOptions();
        columns.MinWidth = 112 + 150 * players;
        panel.MinWidth = Math.Max(columns.MinWidth, result.MinWidth);
        SetupTable(columns, players, "", "Personagem", "Jogador", "1º lugar", "2º lugar", players == 2 ? "" : "3º lugar");
        for (int i = 0; i < players; i++)
        {
            var entry = fields[i];
            Cell(columns, entry.Preview, 0, i + 1);
            Cell(columns, entry.Character, 1, i + 1);
            Cell(columns, entry.Person, 2, i + 1);
            for (int j = 0; j < Math.Min(players, 3); j++)
                Cell(columns, entry.Counts[j], j + 3, i + 1);
        }
    }

    void AddColumn(Player p, bool suggestPlayer = false)
    {
        var person = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            PlaceholderText = Player.DefaultName(fields.Count),
            ItemsSource = profiles.Select(x => Profile.Key(x.Name)).Prepend(Player.DefaultName(fields.Count)).ToArray()
        };
        person.SelectedIndex = SelectionViewModel.SuggestedIndex(profiles, p, suggestPlayer);
        var detected = CharacterName(p.Character);
        var character = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            PlaceholderText = "Personagem",
            ItemsSource = Profile.Characters.Prepend("Selecione").ToArray()
        };
        character.SelectedIndex = Array.IndexOf(Profile.Characters, detected) + 1;
        var preview = new Border
        {
            Child = Portrait(detected)
        };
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
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(numbers[j], $"Jogador {fields.Count + 1}, {j + 1}º lugar");
        }

        var entry = new Entry(preview, person, character, numbers)
        {
            UseFavorite = detected == null
        };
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
