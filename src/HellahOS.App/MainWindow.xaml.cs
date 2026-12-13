using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HellahOS.App.Views;

namespace HellahOS.App;

public partial class MainWindow : Window
{
    Button? _activeNav;

    public MainWindow()
    {
        InitializeComponent();

        // الأقسام الـ 11 — القسم 9 من الوثيقة
        var sections = new (string Title, FrameworkElement View)[]
        {
            ("لوحة التحكم", new DashboardView()),
            ("تحسين الأداء", new TweaksView(HellahOS.Core.Models.TweakCategory.Performance)),
            ("تحسين الألعاب", new TweaksView(HellahOS.Core.Models.TweakCategory.Gaming)),
            ("الخصوصية والأمان", new TweaksView(HellahOS.Core.Models.TweakCategory.Privacy)),
            ("إدارة الخدمات", Placeholder("قسم إدارة الخدمات — قيد التطوير")),
            ("تنظيف النظام", Placeholder("قسم تنظيف النظام — قيد التطوير")),
            ("إصلاح النظام", Placeholder("قسم إصلاح النظام — قيد التطوير")),
            ("النسخ الاحتياطي والاستعادة", Placeholder("قسم النسخ الاحتياطي — قيد التطوير")),
            ("تخصيص Windows", new TweaksView(HellahOS.Core.Models.TweakCategory.Customization)),
            ("الإعدادات", Placeholder("قسم الإعدادات — قيد التطوير")),
            ("حول التطبيق", new AboutView()),
        };

        foreach (var (title, view) in sections)
        {
            var btn = new Button
            {
                Content = title,
                Style = (Style)FindResource("NavButton"),
                Tag = view,
            };
            btn.Click += NavClick;
            NavPanel.Children.Add(btn);
        }

        if (NavPanel.Children.Count > 0)
            NavClick(NavPanel.Children[0], new RoutedEventArgs());
    }

    void NavClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        if (_activeNav is not null) _activeNav.Foreground = FindResource("TextBrush") as Brush;
        btn.Foreground = FindResource("PrimaryBrush") as Brush;
        _activeNav = btn;
        ContentHost.Content = btn.Tag;
    }

    static TextBlock Placeholder(string msg) => new()
    {
        Text = msg,
        FontSize = 16,
        Opacity = 0.55,
        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };
}
