using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;
using Windows.UI;

namespace FLexMK;

sealed partial class Dashboard : Window
{
    readonly DashboardViewModel model;
    readonly Grid root = new()
    {
        RequestedTheme = ElementTheme.Dark
    };
    readonly StackPanel panel = new()
    {
        Spacing = 15
    };
    readonly ListView history = new();
    readonly TextBlock status = Label("", 15);
    readonly StackPanel result = new()
    {
        Spacing = 7
    };
    readonly StackPanel inputs = new()
    {
        Spacing = 7
    };
    readonly Grid columns = new()
    {
        ColumnSpacing = 8,
        RowSpacing = 6
    };
    static readonly CornerRadius CardCornerRadius = new(10);
    readonly Border photoFrame = new()
    {
        CornerRadius = CardCornerRadius
    };
    readonly Image photo = new()
    {
        MaxHeight = 295,
        Stretch = Stretch.Uniform
    };
    readonly Button addPlayer = new()
    {
        Content = new FontIcon { Glyph = "\uE710", FontSize = 18 },
        Background = new SolidColorBrush(Color.FromArgb(255, 21, 125, 87)),
        Foreground = new SolidColorBrush(Microsoft.UI.Colors.White),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Width = 40,
        Height = 40,
        Padding = new(0),
        CornerRadius = new(20)
    };
    static TextBlock Label(string text, int size = 16) => new()
    {
        Text = text,
        FontSize = size,
        TextWrapping = TextWrapping.Wrap
    };
    static Button ActionButton(string text, RoutedEventHandler handler)
    {
        var button = new Button
        {
            Content = text,
            Padding = new(18, 9, 18, 9)
        };
        button.Click += handler;
        return button;
    }

    public Dashboard(DashboardViewModel model)
    {
        this.model = model;
        model.PhotoReady += ShowPhoto;
        model.EditorReady += BuildEditor;
        model.PropertyChanged += (_, change) => Render(change.PropertyName);
        ConfigureWindow();
        BuildLayout();
        ConnectEvents();
    }

    void ConfigureWindow()
    {
        Title = "Placar";
        ExtendsContentIntoTitleBar = true;
        SystemBackdrop = new DesktopAcrylicBackdrop();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Material", "Placar.ico"));
        AppWindow.Resize(new(1120, 880));
    }

    void BuildLayout()
    {
        root.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star), MinWidth = 236, MaxWidth = 388 });
        root.ColumnDefinitions.Add(new() { Width = new GridLength(3, GridUnitType.Star) });
        var main = new Grid
        {
            Background = new SolidColorBrush(Color.FromArgb(128, 17, 23, 36))
        };
        main.RowDefinitions.Add(new() { Height = GridLength.Auto });
        main.RowDefinitions.Add(new());
        var titleBar = new Grid { Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        titleBar.Children.Add(Label("Placar da partida", 30));
        Grid.SetColumn(main, 1);
        main.Children.Add(titleBar);
        var sidebar = new Grid
        {
            RowSpacing = 12
        };
        sidebar.RowDefinitions.Add(new() { Height = GridLength.Auto });
        sidebar.RowDefinitions.Add(new());
        sidebar.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var actions = new StackPanel
        {
            Spacing = 10
        };
        var footer = Label("Dados salvos neste computador", 13);
        ConfigureHistory();
        Grid.SetRow(history, 1);
        Grid.SetRow(footer, 2);
        sidebar.Children.Add(actions);
        sidebar.Children.Add(history);
        sidebar.Children.Add(footer);
        var scroll = new ScrollViewer
        {
            Content = panel,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            HorizontalScrollMode = ScrollMode.Enabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        ScrollIndicators.Attach(scroll);
        ScrollIndicators.Attach(history);
        Grid.SetRow(scroll, 1);
        scroll.SizeChanged += (_, e) => panel.Width = e.NewSize.Width;
        root.Children.Add(sidebar);
        main.Children.Add(scroll);
        root.Children.Add(main);
        Content = root;
        SetTitleBar(titleBar);
        var heading = new Grid { ColumnSpacing = 12 };
        heading.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        heading.ColumnDefinitions.Add(new());
        heading.Children.Add(new Image
        {
            Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Material", "Placar.png"))),
            Width = 50,
            Height = 50,
            VerticalAlignment = VerticalAlignment.Center
        });
        var titles = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 4
        };
        var projectName = Label("FLex Kart", 24);
        projectName.TextLineBounds = TextLineBounds.Tight;
        projectName.VerticalAlignment = VerticalAlignment.Center;
        titles.Children.Add(projectName);
        titles.Children.Add(Label("Placar do Mario Kart 64", 13));
        Cell(heading, titles, 0, 1);
        actions.Children.Add(heading);
        void AddAction(string text, RoutedEventHandler handler)
        {
            var button = ActionButton(text, handler);
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.Height = 42;
            button.CornerRadius = new(8);
            actions.Children.Add(button);
        }

        AddAction("Abrir foto ou print", async (_, _) => await model.Run(Pick));
        AddAction("Cadastrar jogador", async (_, _) => await model.Run(Register));
        actions.Children.Add(Label("Histórico", 21));
        root.SizeChanged += (_, e) =>
        {
            bool compact = e.NewSize.Width < 980;
            sidebar.Padding = compact ? new(12) : new(20, 16, 20, 20);
            titleBar.Padding = compact ? new(12, 12, 144, 0) : new(24, 16, 144, 0);
            scroll.Margin = compact ? new(12, 15, 12, 12) : new(24, 15, 24, 20);
            photo.MaxHeight = Math.Clamp(e.NewSize.Height * 0.35, 180, 480);
        };
        panel.Children.Add(result);
        panel.Children.Add(status);
        photoFrame.Child = photo;
        panel.Children.Add(photoFrame);
        panel.Children.Add(inputs);
    }

    void ConnectEvents()
    {
        history.SelectionChanged += async (_, _) =>
        {
            if (!model.Busy && history.SelectedItem is Match match)
                await model.Run(() => model.Select(match));
        };
        addPlayer.Click += (_, _) => AddPlayer();
        ToolTipService.SetToolTip(addPlayer, "Adicionar jogador");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(addPlayer, "Adicionar jogador");
        root.Loaded += async (_, _) => await model.Run(model.Initialize);
    }

    void Render(string property)
    {
        switch (property)
        {
            case nameof(model.Busy):
                root.IsHitTestVisible = history.IsEnabled = !model.Busy;
                break;
            case nameof(model.Status):
                status.Text = model.Status;
                break;
            case nameof(model.Current):
                if (history.ItemsSource != model.History)
                {
                    history.ItemsSource = model.History;
                    history.SelectedItem = model.Current;
                    history.ScrollIntoView(model.Current);
                }

                ResetMatch();
                break;
            case nameof(model.Players):
                Display(model.Players);
                break;
            case nameof(model.Profiles):
                foreach (var match in model.History)
                    RefreshHistoryItem(match);
                RefreshOptions();
                if (model.Current?.Players != null)
                    Display(model.Current.Players);
                break;
            case nameof(model.History):
                RefreshHistoryItem(model.Current);
                break;
        }
    }

    async Task Pick()
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        string[] extensions = [".png", ".jpg", ".jpeg", ".jpge", ".heic", ".webp"];
        foreach (var ext in extensions)
            picker.FileTypeFilter.Add(ext);
        var file = await picker.PickSingleFileAsync();
        if (file == null)
            return;
        if (new Uri(file.Path).IsUnc)
            throw new InvalidDataException("Selecione um arquivo local.");
        var data = await File.ReadAllBytesAsync(file.Path);
        var date = await PhotoDate.Read(file);
        await model.Import(data, file.Name, date);
    }

    void ResetMatch()
    {
        result.Children.Clear();
        inputs.Children.Clear();
        columns.Children.Clear();
        columns.ColumnDefinitions.Clear();
        fields.Clear();
        panel.MinWidth = result.MinWidth = columns.MinWidth = 0;
        photo.Source = null;
        photoFrame.Background = null;
        if (model.Players != null)
            Display(model.Players);
    }

    async Task ShowPhoto(byte[] data)
    {
        var bitmap = new BitmapImage
        {
            DecodePixelWidth = 1200
        };
        using (var stream = new MemoryStream(data).AsRandomAccessStream())
            await bitmap.SetSourceAsync(stream);
        photoFrame.Background = await PhotoBackground.Create(data);
        photo.Source = bitmap;
    }

    void BuildEditor()
    {
        var players = model.Players;
        int playerCount = players.Length < MinPlayers ? MaxPlayers : Math.Min(players.Length, MaxPlayers);
        inputs.Children.Add(columns);
        for (int i = 0; i < playerCount; i++)
        {
            var p = players.ElementAtOrDefault(i) ?? new("", "", -1, -1, -1);
            AddColumn(p);
        }

        ArrangeInputs();
        inputs.Children.Add(ActionButton("Salvar placar", async (_, _) => await model.Run(Save)));
    }

    Task Save() => model.Save(fields.Select(entry => new PlayerInput((string)entry.Character.SelectedItem, SelectedProfile(entry)?.Name, entry.Counts.Select(number => number.Value).ToArray())), fields.Count);
    static void Cell(Grid grid, FrameworkElement element, int row, int column)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }

    static void SetupTable(Grid grid, int players, params string[] labels)
    {
        grid.Children.Clear();
        grid.RowDefinitions.Clear();
        grid.ColumnDefinitions.Clear();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        for (int i = 0; i < players; i++)
            grid.ColumnDefinitions.Add(new());
        for (int i = 0; i < labels.Length; i++)
        {
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            if (labels[i] == "")
                continue;
            var label = Label(labels[i], 14);
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Opacity = 0.8;
            Cell(grid, label, i, 0);
        }
    }

    static string CharacterName(string value) => Profile.CharacterName(value);
    static Border CharacterCard() => new()
    {
        CornerRadius = CardCornerRadius,
        Background = new SolidColorBrush(Color.FromArgb(155, 17, 23, 36))
    };

    static Grid Portrait(string name)
    {
        var frame = new Grid
        {
            Height = 94
        };
        if (name == null)
            frame.Children.Add(new SymbolIcon(Symbol.Contact));
        else
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Personagens", name + ".png");
            frame.Children.Add(new Image { Source = new BitmapImage(new Uri(path)), Stretch = Stretch.Uniform });
        }

        return frame;
    }
}
