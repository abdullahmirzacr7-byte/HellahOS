using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HellahOS.Core.Services;

namespace HellahOS.App.Views;

/// <summary>قسم إدارة الخدمات — القسم 4.5 مع حماية الخدمات الأساسية.</summary>
public partial class ServicesView : UserControl
{
    readonly ServicesManager _manager = new();
    List<ServiceInfo> _all = new();

    public ServicesView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (_all.Count > 0) return;
            // التحميل في خيط منفصل حتى لا تتجمد الواجهة (WMI قد يأخذ ثوانيًا)
            ServicesPanel.Children.Add(new TextBlock { Text = "جارٍ تحميل الخدمات...", FontSize = 13, Opacity = 0.6, Margin = new Thickness(0, 8, 0, 8) });
            _all = await System.Threading.Tasks.Task.Run(() => _manager.GetAll());
            ServicesPanel.Children.Clear();
            Refresh(SearchBox.Text);
        };
    }

    void Refresh(string filter = "")
    {
        ServicesPanel.Children.Clear();
        if (_all.Count == 0) _all = _manager.GetAll();

        var shown = string.IsNullOrWhiteSpace(filter)
            ? _all
            : _all.Where(s => s.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
                          || s.DisplayName.Contains(filter, StringComparison.OrdinalIgnoreCase)
                          || s.Category.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();

        // تجميع حسب التصنيف — بلا مجموعات "خدمات Windows" قبلها لتوفير المساحة
        var groups = shown.GroupBy(s => s.Category)
            .OrderByDescending(g => g.Key == "أساسية — محمية")
            .ThenByDescending(g => g.Count());

        foreach (var group in groups)
        {
            var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 8) };
            header.Children.Add(new TextBlock { Text = group.Key, FontSize = 15, FontWeight = FontWeights.Bold, Foreground = FindResource("PrimaryBrush") as System.Windows.Media.Brush });
            header.Children.Add(new TextBlock { Text = $"  ({group.Count()})", FontSize = 12, Opacity = 0.6, VerticalAlignment = VerticalAlignment.Center });
            ServicesPanel.Children.Add(new Border { Height = 1, Background = FindResource("CardBorderBrush") as System.Windows.Media.Brush, Margin = new Thickness(0, 0, 0, 8) });
            ServicesPanel.Children.Add(header);

            foreach (var svc in group) ServicesPanel.Children.Add(BuildCard(svc));
        }
    }

    Border BuildCard(ServiceInfo svc)
    {
        var card = new Border
        {
            Style = (Style)Application.Current.FindResource("CardBorder"),
            Margin = new Thickness(0, 0, 0, 10),
            Opacity = svc.Category == "أساسية — محمية" ? 0.75 : 1.0,
        };
        var panel = new StackPanel();

        var header = new StackPanel { Orientation = Orientation.Horizontal };
        header.Children.Add(new TextBlock { Text = svc.DisplayName, FontSize = 14, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
        var statusBadge = new Border
        {
            // شارات ملونة واضحة بدل الرمادي: أخضر يعمل / بنفسجي فاتح متوقف / أحمر معطّل
            Background = svc.Status == "Running"
                ? (System.Windows.Media.Brush)Application.Current.FindResource("SuccessBrush")
                : svc.StartType == "Disabled"
                    ? (System.Windows.Media.Brush)Application.Current.FindResource("DangerBrush")
                    : (System.Windows.Media.Brush)Application.Current.FindResource("PrimarySoftBrush"),
            CornerRadius = new System.Windows.CornerRadius(6),
            Padding = new Thickness(8, 2, 8, 2),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = $"{svc.Status} · {svc.StartType}", FontSize = 10, Foreground = Brushes.White, FontWeight = FontWeights.Medium },
        };
        header.Children.Add(statusBadge);
        if (svc.Category == "أساسية — محمية")
            header.Children.Add(BadgeRed("محمية"));
        panel.Children.Add(header);

        panel.Children.Add(new TextBlock { Text = $"الاسم: {svc.Name} · التصنيف: {svc.Category}", FontSize = 10, Opacity = 0.5, Margin = new Thickness(0, 4, 0, 0) });
        panel.Children.Add(new TextBlock { Text = $"التوصية: {svc.Recommendation}", FontSize = 12, Opacity = 0.8, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });

        if (svc.Category != "أساسية — محمية")
        {
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            // زر التطبيق المعطّل بمعزل سبب: محمية / غير آمنة للمعطّل / هي الحالة الحالية
            var canDisable = svc.SafeToDisable && svc.StartType != "Disabled";
            var disableBtn = MakeBtn("تعطيل", svc, System.ServiceProcess.ServiceStartMode.Disabled,
                enabled: canDisable);
            if (!svc.SafeToDisable)
                disableBtn.ToolTip = "هذه الخدمة ليست مناسبة للمعطّل (قد تؤثر على النظام) — مراجعة التوصية أعلاه.";
            if (svc.Category == "أساسية — محمية")
                disableBtn.ToolTip = "خدمة أساسية محمية من Hellah OS (قاعدة الأمان 14).";
            actions.Children.Add(disableBtn);
            actions.Children.Add(MakeBtn("يدوي", svc, System.ServiceProcess.ServiceStartMode.Manual, enabled: true));
            actions.Children.Add(MakeBtn("تلقائي", svc, System.ServiceProcess.ServiceStartMode.Automatic, enabled: true));
            panel.Children.Add(actions);
        }
        card.Child = panel;
        return card;
    }

    Button MakeBtn(string title, ServiceInfo svc, System.ServiceProcess.ServiceStartMode mode, bool enabled)
    {
        var b = new Button
        {
            Style = (Style)Application.Current.FindResource("MainButton"),
            Content = title,
            Padding = new Thickness(12, 5, 12, 5),
            Margin = new Thickness(0, 0, 8, 0),
            FontSize = 11,
            IsEnabled = enabled,
        };
        if (mode.ToString() == svc.StartType) b.IsEnabled = false;
        b.Click += (_, _) =>
        {
            var confirm = MessageBox.Show(
                $"تغيير بدء تشغيل «{svc.DisplayName}» إلى {mode}؟\n{svc.Recommendation}",
                "تأكيد", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;
            var (ok, msg) = _manager.SetStartType(svc.Name, mode);
            MessageBox.Show(msg, ok ? "تم" : "تنبيه", MessageBoxButton.OK,
                ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            _all = new List<ServiceInfo>(); // إعادة القراءة
            Refresh(SearchBox.Text);
        };
        return b;
    }

    static Border BadgeRed(string text) => new()
    {
        Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xC0, 0x50, 0x50)),
        CornerRadius = new System.Windows.CornerRadius(6),
        Padding = new Thickness(8, 2, 8, 2),
        Margin = new Thickness(8, 0, 0, 0),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock { Text = text, FontSize = 10, Foreground = Brushes.White }
    };

    void SearchBox_TextChanged(object sender, TextChangedEventArgs e) =>
        Refresh(((TextBox)sender).Text);
}
