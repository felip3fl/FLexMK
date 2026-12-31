using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace FLexMK;

static class ScrollIndicators
{
    public static void Attach(FrameworkElement host)
    {
        host.Loaded += OnLoaded;

        void OnLoaded(object sender, RoutedEventArgs args)
        {
            host.Loaded -= OnLoaded;
            foreach (var bar in FindBars(host))
                ShowDuringScroll(bar);
        }
    }

    static IEnumerable<ScrollBar> FindBars(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is ScrollBar bar)
                yield return bar;
            else if (child is not ScrollContentPresenter)
                foreach (var nested in FindBars(child))
                    yield return nested;
        }
    }

    static void ShowDuringScroll(ScrollBar bar)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        bar.Opacity = 0;
        bar.ValueChanged += (_, _) =>
        {
            timer.Stop();
            bar.Opacity = 1;
            timer.Start();
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            bar.Opacity = 0;
        };
    }
}
