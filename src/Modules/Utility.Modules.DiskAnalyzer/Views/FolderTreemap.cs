using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Utility.Core.Models;

namespace Utility.Modules.DiskAnalyzer.Views;

public sealed partial class FolderTreemap : UserControl
{
    private Canvas _canvas = null!;

    public event Action<DirectoryUsageSummary>? FolderInvoked;

    public static readonly DependencyProperty ItemsProperty =
        DependencyProperty.Register(
            nameof(Items),
            typeof(IReadOnlyList<DirectoryUsageSummary>),
            typeof(FolderTreemap),
            new PropertyMetadata(null, OnItemsChanged));

    public IReadOnlyList<DirectoryUsageSummary>? Items
    {
        get => (IReadOnlyList<DirectoryUsageSummary>?)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public FolderTreemap()
    {
        InitializeComponent();
        _canvas = TreemapCanvas;
        MinHeight = 220;
        SizeChanged += (_, _) => RenderTreemap();
    }

    private static void OnItemsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FolderTreemap treemap)
            treemap.RenderTreemap();
    }

    private void RenderTreemap()
    {
        _canvas.Children.Clear();
        var items = Items?
            .Where(item => item.TotalBytes > 0)
            .OrderByDescending(item => item.TotalBytes)
            .ToList();

        if (items is null || items.Count == 0 || ActualWidth <= 0 || ActualHeight <= 0)
            return;

        Layout(items, new Windows.Foundation.Rect(0, 0, ActualWidth, ActualHeight), true);
    }

    private void Layout(
        IReadOnlyList<DirectoryUsageSummary> items,
        Windows.Foundation.Rect bounds,
        bool horizontal)
    {
        if (items.Count == 0 || bounds.Width < 1 || bounds.Height < 1)
            return;
        if (items.Count == 1)
        {
            AddTile(items[0], bounds);
            return;
        }

        var total = items.Sum(item => (double)item.TotalBytes);
        var half = total / 2;
        var accumulated = 0d;
        var splitIndex = 0;
        for (; splitIndex < items.Count - 1; splitIndex++)
        {
            accumulated += items[splitIndex].TotalBytes;
            if (accumulated >= half)
            {
                splitIndex++;
                break;
            }
        }

        splitIndex = Math.Clamp(splitIndex, 1, items.Count - 1);
        var first = items.Take(splitIndex).ToArray();
        var firstRatio = first.Sum(item => (double)item.TotalBytes) / total;

        if (horizontal)
        {
            var firstWidth = bounds.Width * firstRatio;
            Layout(first, new Windows.Foundation.Rect(bounds.X, bounds.Y, firstWidth, bounds.Height), false);
            Layout(items.Skip(splitIndex).ToArray(),
                new Windows.Foundation.Rect(bounds.X + firstWidth, bounds.Y,
                    bounds.Width - firstWidth, bounds.Height), false);
        }
        else
        {
            var firstHeight = bounds.Height * firstRatio;
            Layout(first, new Windows.Foundation.Rect(bounds.X, bounds.Y, bounds.Width, firstHeight), true);
            Layout(items.Skip(splitIndex).ToArray(),
                new Windows.Foundation.Rect(bounds.X, bounds.Y + firstHeight,
                    bounds.Width, bounds.Height - firstHeight), true);
        }
    }

    private void AddTile(DirectoryUsageSummary item, Windows.Foundation.Rect bounds)
    {
        var tile = new Button
        {
            Width = Math.Max(0, bounds.Width - 3),
            Height = Math.Max(0, bounds.Height - 3),
            Padding = new Thickness(8),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Background = new SolidColorBrush(GetTileColor(item.Name)),
            BorderThickness = new Thickness(0),
            Content = new StackPanel
            {
                Spacing = 3,
                Children =
                {
                    new TextBlock
                    {
                        Text = item.Name,
                        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                        TextWrapping = TextWrapping.Wrap,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        MaxLines = 2
                    },
                    new TextBlock
                    {
                        Text = FormatBytes(item.TotalBytes),
                        Opacity = 0.85,
                        FontSize = 12
                    }
                }
            }
        };
        ToolTipService.SetToolTip(tile,
            $"{item.Path}\n{FormatBytes(item.TotalBytes)} · {item.FileCount:N0} files · {item.SubdirectoryCount:N0} subfolders");
        tile.Click += (_, _) => FolderInvoked?.Invoke(item);
        Canvas.SetLeft(tile, bounds.X + 1.5);
        Canvas.SetTop(tile, bounds.Y + 1.5);
        _canvas.Children.Add(tile);
    }

    private static Windows.UI.Color GetTileColor(string value)
    {
        var hash = StringComparer.OrdinalIgnoreCase.GetHashCode(value) & 0x7fffffff;
        var hue = hash % 360;
        var sector = hue / 60d;
        var x = 0.55 * (1 - Math.Abs(sector % 2 - 1));
        var (r, g, b) = sector switch
        {
            < 1 => (0.55, x, 0.08),
            < 2 => (x, 0.55, 0.08),
            < 3 => (0.08, 0.55, x),
            < 4 => (0.08, x, 0.55),
            < 5 => (x, 0.08, 0.55),
            _ => (0.55, 0.08, x)
        };
        return Windows.UI.Color.FromArgb(255, (byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value:N1} {units[unit]}";
    }
}
