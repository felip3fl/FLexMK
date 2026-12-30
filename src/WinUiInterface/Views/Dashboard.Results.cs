using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Placar;

sealed partial class Dashboard
{
    void Display(Player[] players)
    {
        var presentation = new ResultViewModel(players, model.Profiles);
        var scores = presentation.Scores;
        result.Children.Clear();
        var title = Label(presentation.Title, 25);
        title.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 208, 87));
        result.Children.Add(title);
        var medals = ResultViewModel.Medals;
        result.Children.Add(Label(presentation.Summary, 14));
        Color[] colors = [Color.FromArgb(255, 255, 208, 87), Color.FromArgb(255, 207, 216, 228), Color.FromArgb(255, 232, 161, 100), Color.FromArgb(255, 255, 113, 113)];
        var grid = new Grid
        {
            ColumnSpacing = 8,
            RowSpacing = 5
        };
        result.MinWidth = 158 * scores.Length;
        panel.MinWidth = Math.Max(columns.MinWidth, result.MinWidth);
        for (int i = 0; i < 4 + colors.Length; i++)
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        result.Children.Add(grid);
        bool usesFavorite = false;
        foreach (var score in scores)
            AddScoreCard(score);
        if (usesFavorite)
            result.Children.Add(Label("* Personagem preferido. A partida não informa qual foi usado.", 13));
        void AddScoreCard(Score s)
        {
            int column = grid.ColumnDefinitions.Count;
            grid.ColumnDefinitions.Add(new());
            var p = s.Player;
            var(name, favorite) = presentation.PortraitFor(p);
            usesFavorite |= favorite;
            var card = new Border
            {
                CornerRadius = new(10),
                Background = new SolidColorBrush(Color.FromArgb(155, 17, 23, 36))
            };
            Grid.SetRowSpan(card, grid.RowDefinitions.Count);
            Cell(grid, card, 0, column);
            void Line(int row, string text, int size, bool highlight = false)
            {
                var label = Label(text, size);
                label.TextAlignment = TextAlignment.Center;
                label.VerticalAlignment = VerticalAlignment.Center;
                label.Margin = new(4, 3, 4, 3);
                if (highlight)
                    label.Foreground = title.Foreground;
                Cell(grid, label, row, column);
            }

            var portrait = Portrait(name);
            portrait.Margin = new(6, 12, 6, 0);
            portrait.SizeChanged += (_, e) => portrait.Height = Math.Clamp(e.NewSize.Width * 0.75, 80, 180);
            Cell(grid, portrait, 0, column);
            Line(1, name == null ? "Não identificado" : name + (favorite ? " *" : ""), 16);
            Line(2, string.IsNullOrWhiteSpace(p.Alias) ? "Sem jogador" : p.Name, 15);
            Line(3, $"{s.Points} pts", 22, s.Points == scores[0].Points);
            for (int i = 0; i < s.Placements.Length; i++)
            {
                var place = s.Placements[i];
                var unit = place.Points == 1 ? "ponto" : "pontos";
                var text = Label($"{medals[i]}   {place.Points} {unit}  ({place.Count}×)", 14);
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(text, $"{i + 1}º lugar, {place.Points} {unit}, {place.Count} ocorrências");
                text.TextAlignment = TextAlignment.Center;
                text.Foreground = new SolidColorBrush(colors[i]);
                text.Margin = new(4, 3, 4, i == 3 ? 12 : 3);
                Cell(grid, text, 4 + i, column);
            }
        }
    }
}
