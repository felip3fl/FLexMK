using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;

namespace FLexMK;

sealed partial class Dashboard
{
    void ConfigureHistory()
    {
        history.ItemTemplate = (DataTemplate)Microsoft.UI.Xaml.Markup.XamlReader.Load(
            """<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><Border/></DataTemplate>""");
        history.ContainerContentChanging += (_, args) =>
        {
            if (!args.InRecycleQueue && args.Item is Match match)
                ShowHistoryItem(args.ItemContainer, model.HistoryItem(match));
        };
    }

    void RefreshHistoryItem(Match match)
    {
        if (history.ContainerFromItem(match) is ListViewItem container)
            ShowHistoryItem(container, model.HistoryItem(match));
    }

    static void ShowHistoryItem(SelectorItem container, HistoryItemViewModel item)
    {
        container.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        container.Padding = new(10, 8, 8, 8);
        var card = new StackPanel { Spacing = 6 };
        var header = Label("", 13);
        header.Inlines.Add(new Run { Text = $"{item.Date}  •  " });
        header.Inlines.Add(new Run
        {
            Text = item.Status,
            Foreground = new SolidColorBrush(item.Processed ? Microsoft.UI.Colors.Aquamarine : Microsoft.UI.Colors.Gold)
        });
        card.Children.Add(header);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        foreach (var character in item.Characters)
            row.Children.Add(HistoryPortrait(character));
        if (row.Children.Count > 0)
            card.Children.Add(new Viewbox { Child = row, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left });
        ((Border)container.ContentTemplateRoot).Child = card;
        AutomationProperties.SetName(container, $"{item.Date}, {item.Status}");
    }

    static StackPanel HistoryPortrait(HistoryCharacter character)
    {
        var pair = new StackPanel { Orientation = Orientation.Horizontal };
        var portrait = Portrait(character.Name);
        portrait.Width = portrait.Height = 32;
        pair.Children.Add(portrait);
        var description = character.Name ?? "Personagem não identificado";
        if (character.Favorite)
        {
            portrait.Children.Add(new TextBlock { Text = "*", HorizontalAlignment = HorizontalAlignment.Right });
            description += " (preferido)";
        }
        if (character.Place > 0)
        {
            var medal = Label(character.Medal, 15);
            medal.VerticalAlignment = VerticalAlignment.Center;
            pair.Children.Add(medal);
            description += $" · {character.Place}º lugar";
        }
        ToolTipService.SetToolTip(pair, description);
        AutomationProperties.SetName(pair, description);
        return pair;
    }
}
