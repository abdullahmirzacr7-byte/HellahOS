using System.Windows;
using System.Windows.Controls;
using Path = System.Windows.Shapes.Path;
using System.Windows.Media;
using HellahOS.Core.Models;
using HellahOS.Core.SystemInfo;
using HellahOS.Core.Tweaks;
using HellahOS.Core.Update;
using HellahOS.App.Views;

namespace HellahOS.App;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, FrameworkElement> _views = new();
    private readonly List<NavEntry> _nav = new();
    private readonly SystemEnvironment _env = SystemEnvironment.Detect();

    public MainWindow()
    {
        InitializeComponent();

        BuildLogo();
        BuildNav();
        BuildFooter();
        BuildTopActions();

        Navigate("dashboard");

        // فحص التحديثات تلقائيًا بعد فتح النافذة — يعرض إشعارًا فقط عند توفر إصدار أحدث
        Loaded += (_, _) => _ = CheckForUpdateAsync();
    }

    /// <summary>فحص إصدار جديد عند التشغيل: إشعار واضح + زر تحديث مباشر (تنزيل ثم استبدال وإعادة تشغيل).</summary>
    async Task CheckForUpdateAsync()
    {
        try
        {
            var current = UpdateChecker.CurrentVersion;
            var info = await UpdateChecker.CheckAsync(current);
            if (info is null) return; // لا جديد أو تعذر الفحص — لا إزعاج للمستخدم

            var nl = Environment.NewLine;
            string notes = string.IsNullOrWhiteSpace(info.Notes) ? "" :
                nl + (info.Notes.Length > 300 ? info.Notes[..300] + "…" : info.Notes)
                    .Replace('\r', ' ').Replace('\n', ' ');
            bool updateNow = Ui.Confirm("إصدار جديد متاح",
                "الإصدار " + info.Version + " متاح للتنزيل (الحالي " + current + ")." + notes + nl + nl +
                "التحديث ينزّل الملف الجديد ويتحقق منه ثم يعيد تشغيل التطبيق تلقائيًا. تحديث الآن؟",
                "تحديث الآن", "لاحقًا", danger: false, owner: this);
            if (!updateNow) return;

            var tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "HellahOS-update.exe");
            MessageBox.Show(this,
                "جارٍ تنزيل التحديث… لا تُغلق التطبيق. ستُعاد تشغيله تلقائيًا عند الاكتمال.",
                "تحديث Hellah OS", MessageBoxButton.OK, MessageBoxImage.Information);
            await UpdateChecker.DownloadAsync(info, tmp);
            UpdateChecker.ApplyAndRestart(tmp);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                "تعذر إكمال التحديث: " + ex.Message + Environment.NewLine +
                "يمكنك تنزيل الإصدار الجديد يدويًا من صفحة الإصدارات.",
                "تحديث Hellah OS", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private sealed record Page(string Key, string Title, string Icon, string Subtitle);

    private sealed class NavEntry
    {
        public Button Button = null!;
        public Path Icon = null!;
        public Border Indicator = null!;
        public TextBlock Text = null!;
        public bool IsActive;
    }

    private static Page P(string key, string title, string icon, string subtitle) => new(key, title, icon, subtitle);

    private void BuildNav()
    {
        var counts = BuiltInTweaks.Everything()
            .GroupBy(t => t.Category)
            .ToDictionary(g => g.Key, g => g.Count());

        Group("التحكم",
            P("dashboard", "لوحة التحكم", "grid", "نظرة سريعة على جهازك وحالة التعديلات المطبقة."));

        Group("التعديلات",
            P("performance", "تحسين الأداء", "activity", "تعديلات أداء النظام مع بحث ومراجعة قبل التطبيق."),
            P("gaming", "تحسين الألعاب", "gamepad", "تعديلات تهدف إلى تقليل التأخير وتحسين الاستجابة أثناء اللعب."),
            P("privacy", "الخصوصية والأمان", "shield", "إعدادات خصوصية وتشخيص — بدون أي تعديل على الحماية أو الجدار الناري."),
            P("customization", "تخصيص Windows", "layout", "تخصيص الواجهة والتفاعل في Windows."));

        Group("النظام",
            P("services", "إدارة الخدمات", "server", "إعداد بدء تشغيل الخدمات مع حماية الخدمات الأساسية."),
            P("cleanup", "تنظيف النظام", "trash", "افحص مساحات النظام قبل الحذف، وتجنّب الملفات القيد الاستخدام."),
            P("wizard", "Debloat", "sparkles", "تنظيف Windows خطوة بخطوة: اختر المستوى، راجع كل تغيير، ثم نفّذ."),
        P("repair", "إصلاح النظام", "tool", "أدوات تشخيص وإصلاح SFC وDISM والشبكة."),
            P("backup", "النسخ الاحتياطي", "database", "نقاط استعادة، تراجع التعديلات، وتصدير السجلات."));

        Group("عام",
            P("settings", "الإعدادات", "settings", "معلومات النظام والحالة — القسم قيد التطوير."),
            P("about", "حول التطبيق", "info", "عن HellahOS ومتطلباته وسلامته."));
    }

    private void Group(string title, params Page[] pages)
    {
        var counts = BuiltInTweaks.Everything()
            .GroupBy(t => t.Category)
            .ToDictionary(g => g.Key, g => g.Count());

        NavPanel.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 10,
            FontFamily = (FontFamily)FindResource("FontMedium"),
            FontWeight = FontWeights.SemiBold,
            Foreground = FindResource("FaintTextBrush") as Brush ?? Brushes.Gray,
            Margin = new Thickness(8, 14, 8, 6),
        });

        foreach (var page in pages)
        {
            var entry = new NavEntry
            {
                Button = new Button
                {
                    Tag = page.Key,
                    Style = (Style)FindResource("NavItem"),
                    Margin = new Thickness(0, 1, 0, 1),
                },
                Icon = Ui.Icon(page.Icon, Ui.Brush("MutedTextBrush"), 17, 1.8),
                Text = new TextBlock
                {
                    Text = page.Title,
                    FontSize = 13,
                    FontFamily = (FontFamily)FindResource("FontRegular"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                },
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            entry.Indicator = new Border
            {
                Width = 3,
                CornerRadius = new CornerRadius(2),
                Background = Ui.Brush("PrimaryBrush"),
                Visibility = Visibility.Collapsed,
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            Grid.SetColumn(entry.Indicator, 0);
            grid.Children.Add(entry.Indicator);

            var content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0),
            };
            content.Children.Add(entry.Icon);
            content.Children.Add(entry.Text);
            Grid.SetColumn(content, 1);
            grid.Children.Add(content);

            if (counts.TryGetValue(CategoryFor(page.Key), out var count))
            {
                var badge = new Border
                {
                    Background = Ui.Brush("ChipBrush"),
                    CornerRadius = new CornerRadius(999),
                    Padding = new Thickness(7, 2, 7, 2),
                    HorizontalAlignment = HorizontalAlignment.Right,
                };
                badge.Child = new TextBlock
                {
                    Text = count.ToString(),
                    FontSize = 10,
                    Foreground = Ui.Brush("MutedTextBrush"),
                    FontFamily = (FontFamily)FindResource("FontMedium"),
                    VerticalAlignment = VerticalAlignment.Center,
                };
                Grid.SetColumn(badge, 2);
                grid.Children.Add(badge);
            }

            entry.Button.Content = grid;

            entry.Button.MouseEnter += (_, _) =>
            {
                if (!entry.IsActive) entry.Button.Background = Ui.Brush("CardHoverBrush");
            };
            entry.Button.MouseLeave += (_, _) =>
            {
                if (!entry.IsActive) entry.Button.Background = Brushes.Transparent;
            };
            entry.Button.Click += (_, _) => Navigate(page.Key);

            _nav.Add(entry);
            NavPanel.Children.Add(entry.Button);
        }
    }

    private static TweakCategory CategoryFor(string key) => key switch
    {
        "performance" => TweakCategory.Performance,
        "gaming" => TweakCategory.Gaming,
        "privacy" => TweakCategory.Privacy,
        "customization" => TweakCategory.Customization,
        _ => TweakCategory.Performance,
    };

    private void BuildLogo()
    {
        var logo = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(12),
            Background = new LinearGradientBrush(new GradientStopCollection
                        {
                            new GradientStop(Color.FromRgb(0x4C, 0x8D, 0xFF), 0),
                            new GradientStop(Color.FromRgb(0x39, 0xC6, 0xD8), 1),
                        }),
            VerticalAlignment = VerticalAlignment.Top,
        };
        logo.Child = new TextBlock
        {
            Text = "H",
            FontSize = 21,
            FontFamily = (FontFamily)FindResource("FontBold"),
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var texts = new StackPanel { Margin = new Thickness(11, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock
        {
            Text = "Hellah OS",
            FontSize = 16,
            FontFamily = (FontFamily)FindResource("FontBold"),
            Foreground = Ui.Brush("TextBrush"),
        });
        texts.Children.Add(new TextBlock
        {
            Text = "Control Center",
            FontSize = 10,
            FontFamily = (FontFamily)FindResource("FontRegular"),
            Foreground = Ui.Brush("FaintTextBrush"),
            Margin = new Thickness(0, 1, 0, 0),
        });

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        row.Children.Add(logo);
        row.Children.Add(texts);
        LogoPanel.Children.Add(row);

        LogoPanel.Children.Add(new Border
        {
            Height = 1,
            Background = Ui.Brush("BorderBrush"),
            Margin = new Thickness(0, 14, 0, 4),
        });
    }

    private void BuildFooter()
    {
        var initial = string.IsNullOrEmpty(Environment.UserName) ? "H" : Environment.UserName[..1].ToUpperInvariant();

        var avatar = new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(10),
            Background = Ui.Brush("PrimaryButtonBrush"),
            VerticalAlignment = VerticalAlignment.Top,
        };
        avatar.Child = new TextBlock
        {
            Text = initial,
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var user = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        user.Children.Add(new TextBlock
        {
            Text = Environment.UserName,
            FontSize = 12.5,
            FontFamily = (FontFamily)FindResource("FontMedium"),
            FontWeight = FontWeights.SemiBold,
            Foreground = Ui.Brush("TextBrush"),
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        user.Children.Add(new TextBlock
        {
            Text = _env.IsAdmin ? "مدير النظام" : "مستخدم عادي",
            FontSize = 10.5,
            FontFamily = (FontFamily)FindResource("FontRegular"),
            Foreground = Ui.Brush("MutedTextBrush"),
            Margin = new Thickness(0, 1, 0, 0),
        });

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(avatar);
        row.Children.Add(user);

        var dark = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        dark.Children.Add(Ui.Icon("moon", Ui.Brush("MutedTextBrush"), 14, 1.8));
        dark.Children.Add(new TextBlock
        {
            Text = "الوضع الداكن",
            FontSize = 10.5,
            Foreground = Ui.Brush("MutedTextBrush"),
            Margin = new Thickness(8, 0, 0, 6),
            VerticalAlignment = VerticalAlignment.Center,
        });
        dark.Children.Add(new TextBlock
        {
            Text = "مفعّل",
            FontSize = 10,
            FontFamily = (FontFamily)FindResource("FontMedium"),
            Foreground = Ui.Brush("SuccessText"),
            VerticalAlignment = VerticalAlignment.Center,
        });

        var stack = new StackPanel();
        stack.Children.Add(row);
        stack.Children.Add(new Border { Height = 1, Background = Ui.Brush("BorderBrush"), Margin = new Thickness(0, 10, 0, 0) });
        stack.Children.Add(dark);
        stack.Children.Add(new TextBlock
        {
            Text = "v0.2 · .NET 8",
            FontSize = 9,
            Foreground = Ui.Brush("FaintTextBrush"),
            Margin = new Thickness(0, 8, 0, 0),
        });

        SideFooter.Child = stack;
    }

    private void BuildTopActions()
    {
        var actions = new StackPanel { Orientation = Orientation.Horizontal };

        var adminColor = _env.IsAdmin ? Ui.Brush("SuccessText") : Ui.Brush("WarningText");
        var adminBg = _env.IsAdmin ? Ui.Brush("SuccessSoft") : Ui.Brush("WarningSoft");
        var adminDot = _env.IsAdmin ? Ui.Brush("SuccessBrush") : Ui.Brush("WarningBrush");
        actions.Children.Add(Ui.ChipDot(_env.IsAdmin ? "مسؤول" : "مستخدم عادي", adminColor, adminBg, adminDot));

        var refresh = Ui.IconButton("refresh", "تحديث الصفحة", RefreshCurrent);
        refresh.Margin = new Thickness(8, 0, 0, 0);
        actions.Children.Add(refresh);

        TopActions.Children.Add(actions);
    }

    private void Navigate(string key)
    {
        FrameworkElement view;
        if (_views.TryGetValue(key, out var cached))
        {
            view = cached;
        }
        else
        {
            view = CreateView(key);
            _views[key] = view;
        }

ContentHost.Content = view;
        Ui.FadeIn(view);

        var page = AllPages().First(p => p.Key == key);
        Breadcrumb.Text = "Hellah OS";
        PageTitle.Text = page.Title;
        PageSubtitle.Text = page.Subtitle;

        foreach (var entry in _nav)
        {
            entry.IsActive = entry.Button.Tag as string == key;
            entry.Button.Background = entry.IsActive ? Ui.Brush("CardBrush") : Brushes.Transparent;
            entry.Button.Foreground = entry.IsActive ? Ui.Brush("TextBrush") : Ui.Brush("MutedTextBrush");
            entry.Icon.Stroke = entry.IsActive ? Ui.Brush("PrimaryBrush") : Ui.Brush("MutedTextBrush");
            entry.Indicator.Visibility = entry.IsActive ? Visibility.Visible : Visibility.Collapsed;
            entry.Text.FontWeight = entry.IsActive ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }

    private static IReadOnlyList<Page> AllPages() => new[]
    {
        P("dashboard", "لوحة التحكم", "grid", "نظرة سريعة على جهازك وحالة التعديلات المطبقة."),
        P("performance", "تحسين الأداء", "activity", "تعديلات أداء النظام مع بحث ومراجعة قبل التطبيق."),
        P("gaming", "تحسين الألعاب", "gamepad", "تعديلات تهدف إلى تقليل التأخير وتحسين الاستجابة أثناء اللعب."),
        P("privacy", "الخصوصية والأمان", "shield", "إعدادات خصوصية وتشخيص — بدون أي تعديل على الحماية أو الجدار الناري."),
        P("services", "إدارة الخدمات", "server", "إعداد بدء تشغيل الخدمات مع حماية الخدمات الأساسية."),
        P("cleanup", "تنظيف النظام", "trash", "افحص مساحات النظام قبل الحذف، وتجنّب الملفات القيد الاستخدام."),
        P("wizard", "Debloat", "sparkles", "تنظيف Windows خطوة بخطوة: اختر المستوى، راجع كل تغيير، ثم نفّذ."),
        P("repair", "إصلاح النظام", "tool", "أدوات تشخيص وإصلاح SFC وDISM والشبكة."),
        P("backup", "النسخ الاحتياطي", "database", "نقاط استعادة، تراجع التعديلات، وتصدير السجلات."),
        P("customization", "تخصيص Windows", "layout", "تخصيص الواجهة والتفاعل في Windows."),
        P("settings", "الإعدادات", "settings", "معلومات النظام والحالة — القسم قيد التطوير."),
        P("about", "حول التطبيق", "info", "عن HellahOS ومتطلباته وسلامته."),
    };

    private FrameworkElement CreateView(string key) => key switch
    {
        "dashboard" => new DashboardView(),
        "performance" => new TweaksView(TweakCategory.Performance),
        "gaming" => new TweaksView(TweakCategory.Gaming),
        "privacy" => new TweaksView(TweakCategory.Privacy),
        "customization" => new TweaksView(TweakCategory.Customization),
        "services" => new ServicesView(),
        "cleanup" => new CleanupView(),
        "wizard" => new WizardView(),
        "repair" => new RepairView(),
        "backup" => new BackupView(),
        "settings" => new SettingsView(),
        "about" => new AboutView(),
        _ => new DashboardView(),
    };

    private void RefreshCurrent()
    {
        if (ContentHost.Content is Ui.IRefreshable refreshable)
                    refreshable.RefreshView();
    }

}