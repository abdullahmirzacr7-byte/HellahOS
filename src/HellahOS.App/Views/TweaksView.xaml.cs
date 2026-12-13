using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HellahOS.Core.Engine;
using HellahOS.Core.Models;

namespace HellahOS.App.Views;

/// <summary>صفحة التعديلات: بطاقة لكل تعديل مع زر تطبيق/تراجع وشارة مستوى الأمان (القسم 5 و10).</summary>
public partial class TweaksView : UserControl
{
    static readonly TweakEngine Engine = new();
    readonly TweakCategory _category;
    readonly List<(TweakDefinition Tweak, Button ActionButton, Border StatusChip)> _rows = new();

    public TweaksView(TweakCategory category)
    {
        InitializeComponent();
        _category = category;
        HeaderText.Text = CategoryTitle(category);
        if (SearchBox != null) SearchBox.TextChanged += (_, _) => Refresh();
        Refresh();
    }

    string Query => SearchBox?.Text ?? "";

    /// <summary>«تطبيق الكل» مع نطاق الأمان المختار — تأكيد يعرض العدد قبل التنفيذ (القسم 10 و11).</summary>
    async void ApplyAll_Click(object sender, RoutedEventArgs e)
    {
        var tweaks = HellahOS.Core.Tweaks.BuiltInTweaks.Everything().Where(t => t.Category == _category).ToList();
        var maxSafety = ScopeCombo.SelectedIndex switch
        {
            1 => SafetyLevel.Moderate,
            2 => SafetyLevel.Advanced,
            _ => SafetyLevel.Safe,
        };
        string scopeName = ScopeCombo.SelectedIndex switch
        {
            1 => "الآمنة + المتوسطة",
            2 => "كل التعديلات (شاملة المتقدمة)",
            _ => "الآمنة فقط",
        };
        var (total, safe, moderate, advanced) = TweakEngine.CountBySafety(tweaks);

        var confirm = MessageBox.Show(
            $"سيتم تطبيق تعديلات «{CategoryTitle(_category)}» بالنطاق: {scopeName}\n\n" +
            $"الآمنة: {safe} · المتوسطة: {moderate} · المتقدمة: {advanced}\n\n" +
            "كل تعديل يُحفظ أصله أولًا ويمكن التراجع عنه لاحقًا من قسم النسخ الاحتياطي.\nمتابعة؟",
            "تطبيق جماعي", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        ApplyAllButton.IsEnabled = false;
        var result = await System.Threading.Tasks.Task.Run(() => Engine.ApplyBatch(tweaks, maxSafety));
        MessageBox.Show(result.Summary, "انتهى التطبيق الجماعي", MessageBoxButton.OK,
            result.Failed > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        ApplyAllButton.IsEnabled = true;
        Refresh();
    }


    public void Refresh()
    {
        if (TweaksPanel is null) return;
        TweaksPanel.Children.Clear();
        _rows.Clear();

        var tweaks = HellahOS.Core.Tweaks.BuiltInTweaks.Everything()
            .Where(t => t.Category == _category)
            .Where(t => string.IsNullOrWhiteSpace(Query)
                        || t.Name.Contains(Query, StringComparison.OrdinalIgnoreCase)
                        || t.Description.Contains(Query, StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.Safety);

        foreach (var tweak in tweaks)
            TweaksPanel.Children.Add(BuildCard(tweak));
    }

    Border BuildCard(TweakDefinition tweak)
    {
        var state = Engine.Inspect(tweak);

        var card = new Border
        {
            Style = (Style)Application.Current.FindResource("Card"),
            Margin = new Thickness(0, 0, 0, 10),
        };

        var panel = new StackPanel();

        // ===== الصورة العليا: الاسم + شارة الأمان =====
        var header = new StackPanel { Orientation = Orientation.Horizontal };
        header.Children.Add(new TextBlock { Text = tweak.Name, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        header.Children.Add(MakeSafetyChip(tweak.Safety));
        panel.Children.Add(header);

        // ===== الوصف =====
        panel.Children.Add(new TextBlock
        {
            Text = tweak.Description,
            FontSize = 12, Foreground = (Brush)Application.Current.FindResource("MutedTextBrush"),
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
        });

        // ===== الأسطر الدقيقة =====
        panel.Children.Add(new TextBlock
        {
            Text = $"الافتراضي: {tweak.DefaultValue}  •  المقترح: {tweak.RecommendedValue}   |   " +
                   $"{(tweak.RequiresAdmin ? "يتطلب مسؤول" : "بلا صلاحيات")}   |   " +
                   $"{(tweak.RequiresRestart ? "يحتاج إعادة تشغيل" : "بلا إعادة تشغيل")}",
            FontSize = 11, Foreground = (Brush)Application.Current.FindResource("FaintTextBrush"),
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0),
        });

        // ===== الشريط السفلي: الحالة + الفعل =====
        var btn = new Button
        {
            Style = (Style)Application.Current.FindResource(state == TweakState.Applied ? "SecondaryButton" : "PrimaryButton"),
            Content = state == TweakState.Applied ? "تراجع" : "تطبيق",
            Padding = new Thickness(16, 7, 16, 7),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
        };
        if (state == TweakState.Unsupported && tweak.RequiresAdmin && !Engine.Environment.IsAdmin)
            btn.IsEnabled = false;

        var footerGrid = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120, GridUnitType.Auto) });

        var footer = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        footer.Children.Add(MakeStateChip(state));
        Grid.SetColumn(footer, 0);
        footerGrid.Children.Add(footer);

        Grid.SetColumn(btn, 1);
        footerGrid.Children.Add(btn);
        panel.Children.Add(footerGrid);

        if (state == TweakState.Unsupported && tweak.RequiresAdmin && !Engine.Environment.IsAdmin)
        {
            // توضيح سبب التعطيل أسفل السطر
            panel.Children.Add(new TextBlock
            {
                Text = "شغّل التطبيق كمدير لتفعيل هذا التعديل.",
                FontSize = 11, Foreground = (Brush)Application.Current.FindResource("WarningBrush"), Margin = new Thickness(0, 6, 0, 0),
            });
        }

        actionBtn = btn;
        card.Child = panel;

        btn.Click += (_, _) =>
        {
            btn.IsEnabled = false;
            var current = Engine.Inspect(tweak);
            var result = current == TweakState.Applied ? Engine.Revert(tweak) : Engine.Apply(tweak);
            MessageBox.Show(result.Message, "Hellah OS", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        };

        _rows.Add((tweak, btn, MakeStateChip(state)));
        return card;
    }

    Button? actionBtn;
    TextBlock statusText = new() { FontSize = 12, Foreground = (Brush)Application.Current.FindResource("MutedTextBrush") };

    static Border MakeSafetyChip(SafetyLevel safety)
    {
        var (text, color) = safety switch
        {
            SafetyLevel.Safe => ("آمن", "#4FB27A"),
            SafetyLevel.Moderate => ("متوسط", "#D9A24F"),
            _ => ("متقدم", "#E06B6B"),
        };
        var chip = new Border
        {
            Style = (Style)Application.Current.FindResource("Chip"),
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1A, 0x2B)),
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        chip.Child = new TextBlock { Text = text, Style = (Style)Application.Current.FindResource("ChipText"), Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)) };
        return chip;
    }

    static Border MakeStateChip(TweakState state)
    {
        var (text, color) = state switch
        {
            TweakState.Applied => ("مطبق ✔", "#4FB27A"),
            TweakState.RequiresRestart => ("مطبق · يحتاج إعادة تشغيل", "#D9A24F"),
            TweakState.PartiallyApplied => ("مطبق جزئيًا ⚠", "#D9A24F"),
            TweakState.Failed => ("فشل ✖", "#E06B6B"),
            TweakState.Unsupported => ("غير مدعوم", "#6F6884"),
            _ => ("غير مطبق", "#9B93AB"),
        };
        var chip = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1A, 0x2B)),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 3, 8, 3),
            VerticalAlignment = VerticalAlignment.Center,
        };
        chip.Child = new TextBlock { Text = text, FontSize = 11.5, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)) };
        return chip;
    }

    static string CategoryTitle(TweakCategory c) => c switch
    {
        TweakCategory.Performance => "تحسين الأداء",
        TweakCategory.Gaming => "تحسين الألعاب",
        TweakCategory.Privacy => "الخصوصية والأمان",
        TweakCategory.Customization => "تخصيص Windows",
        _ => "التعديلات"
    };

    static string SafetyLabel(SafetyLevel s) => s switch
    {
        SafetyLevel.Safe => "آمن",
        SafetyLevel.Moderate => "متوسط",
        _ => "متقدم"
    };

    static Brush SafetyBrush(SafetyLevel s) => s switch
    {
        SafetyLevel.Safe => new SolidColorBrush(Color.FromRgb(0x4C, 0xA8, 0x64)),
        SafetyLevel.Moderate => new SolidColorBrush(Color.FromRgb(0xD1, 0x9A, 0x2F)),
        _ => new SolidColorBrush(Color.FromRgb(0xC0, 0x50, 0x50))
    };

    // مساعدات صغيرة لتقليل التكرار
    record Textblock_state(TweakDefinition T, TweakState State)
    {
        public TextBlock Text { get; } = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        public void SetState(TweakState s) => Text.Text = StateLabel(s);
    }

    static string StateLabel(TweakState s) => s switch
    {
        TweakState.Applied => "الحالة: مطبق ✔",
        TweakState.RequiresRestart => "الحالة: مطبق — يتطلب إعادة تشغيل",
        TweakState.PartiallyApplied => "الحالة: مطبق جزئيًا ⚠",
        TweakState.Failed => "الحالة: فشل ✖",
        TweakState.Unsupported => "الحالة: غير مدعوم",
        _ => "الحالة: غير مطبق"
    };
}

file class Textblock_desc : TextBlock
{
    public Textblock_desc(string text, bool small = false)
    {
        Text = text;
        TextWrapping = TextWrapping.Wrap;
        Opacity = small ? 0.5 : 0.8;
        FontSize = small ? 11 : 12;
        Margin = new Thickness(0, 6, 0, 0);
    }
}
