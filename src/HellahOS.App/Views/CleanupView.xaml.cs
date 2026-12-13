using System.Windows;
using System.Windows.Controls;
using HellahOS.Core.Cleanup;

namespace HellahOS.App.Views;

/// <summary>قسم تنظيف النظام — القسم 4.6 من الوثيقة.</summary>
public partial class CleanupView : UserControl
{
    readonly CleanupManager _manager = new();

    public CleanupView()
    {
        InitializeComponent();
        Refresh();
    }

    void Refresh()
    {
        CategoriesPanel.Children.Clear();
        foreach (var cat in _manager.Analyze())
        {
            var card = new Border
            {
                Style = (Style)Application.Current.FindResource("CardBorder"),
                Margin = new Thickness(0, 0, 0, 10),
            };
            var panel = new StackPanel();

            var header = new StackPanel { Orientation = Orientation.Horizontal };
            header.Children.Add(new TextBlock { Text = cat.Title, FontSize = 15, FontWeight = FontWeights.Bold });
            var sizeBadge = new Border
            {
                Background = cat.SizeBytes > 0 ? FindResource("PrimaryBrush") as System.Windows.Media.Brush : null,
                CornerRadius = new System.Windows.CornerRadius(6),
                Padding = new Thickness(10, 2, 10, 2),
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = FormatSize(cat.SizeBytes), FontSize = 11 },
            };
            header.Children.Add(sizeBadge);
            panel.Children.Add(header);
            panel.Children.Add(new TextBlock { Text = cat.Description, FontSize = 12, Opacity = 0.7, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
            panel.Children.Add(new TextBlock { Text = $"المسار: {cat.Path}", FontSize = 10, Opacity = 0.45, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });

            var btn = new Button
            {
                Style = (Style)Application.Current.FindResource("MainButton"),
                Content = "تنظيف",
                Margin = new Thickness(0, 10, 0, 0),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            };
            btn.Click += (_, _) =>
            {
                var confirm = MessageBox.Show(
                    $"سيتم حذف محتويات «{cat.Title}» ({FormatSize(cat.SizeBytes)}).\nهل أنت متأكد؟",
                    "تأكيد التنظيف", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes) return;
                var result = _manager.Clean(cat);
                MessageBox.Show(result.Message, result.Success ? "تم التنظيف" : "فشل التنظيف",
                    MessageBoxButton.OK, result.Success ? MessageBoxImage.Information : MessageBoxImage.Error);
                Refresh();
            };
            panel.Children.Add(btn);
            card.Child = panel;
            CategoriesPanel.Children.Add(card);
        }
    }

    static string FormatSize(long bytes) => bytes switch
    {
        >= 1024 * 1024 * 1024 => $"{bytes / 1024.0 / 1024 / 1024:N1} GB",
        >= 1024 * 1024 => $"{bytes / 1024.0 / 1024:N1} MB",
        >= 1024 => $"{bytes / 1024.0:N0} KB",
        _ => $"{bytes} bytes"
    };
}
