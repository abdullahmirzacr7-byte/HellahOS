using System.Windows;
using System.Windows.Controls;
using HellahOS.Core.Cleanup;

namespace HellahOS.App.Views;

/// <summary>قسم تنظيف النظام — القسم 4.6 من الوثيقة.</summary>
public partial class CleanupView : UserControl
{
    readonly CleanupManager _manager = new();
    Border? _bulkCard;

    public CleanupView()
    {
        InitializeComponent();
        Refresh();
        AddBulkButton(); // الزر الشامل يظهر مرة واحدة أولًا
    }

    // ===== تطبيق شامل: تنظيف كل الفئات (بثلاث طبقات: بسيط/متوسط/كامل) =====
    void AddBulkButton()
    {
        var bulkCard = new Border { Style = (Style)Application.Current.FindResource("ProfileCard"), Margin = new Thickness(0, 0, 0, 14) };
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "تنظيف شامل بضغطة زر", FontSize = 16, FontWeight = FontWeights.Bold });
        panel.Children.Add(new TextBlock { Text = "يجمع كل الفئات في رصيد واحد للتأييد: ملفات مؤقتة + كاش ألعاب + سلة المحذوفات. الملفات المقفولة تُتخطى.",
            FontSize = 12, Opacity = 0.7, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 10) });
        var btn = new Button
        {
            Style = (Style)Application.Current.FindResource("MainButton"),
            Content = "تنظيف الكل الآن",
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
        };
        btn.Click += (_, _) =>
        {
            var confirm = MessageBox.Show("سيتم تنظيف: مجلدات Temp، كاش DirectX، كاش التحديثات (Delivery Optimization)، وملفات المعاينة — مع سلة المحذوفات نهائيًا.\nهذا يحرر مساحة ويعيد بناء الكاش تلقائيًا. متابعة؟",
                "تأكيد شامل", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;
            btn.IsEnabled = false;
            var results = new List<CleanupResult>();
            foreach (var cat in _manager.Analyze())
            {
                if (cat.Id == "recycle") continue; // السلة تُحذف خطوة منفصلة
                results.Add(_manager.Clean(cat));
            }
            var bin = _manager.Clean(_manager.Analyze().First(c => c.Id == "recycle"));
            results.Add(bin);
            var total = results.Sum(r => r.FreedBytes);
            MessageBox.Show($"تم تنظيف {results.Count(r => r.Success)} فئة.\nالمحررة: {total / 1024.0 / 1024.0:N1} MB",
                "انتهى", MessageBoxButton.OK, MessageBoxImage.Information);
            btn.IsEnabled = true;
            Refresh();
        };
        panel.Children.Add(btn);
        bulkCard.Child = panel;
        _bulkCard = bulkCard;
        CategoriesPanel.Children.Insert(0, bulkCard);
    }

    void Refresh()
    {
        CategoriesPanel.Children.Clear();
        if (_bulkCard is not null) CategoriesPanel.Children.Insert(0, _bulkCard); // الزر الشامل يبقى دائمًا أعلى القائمة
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
