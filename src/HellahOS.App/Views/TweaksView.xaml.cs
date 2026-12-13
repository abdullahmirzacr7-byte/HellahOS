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
    readonly List<(TweakDefinition Tweak, Button ActionButton, TextBlock StatusText)> _rows = new();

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

        var status = new Textblock_state(tweak, state);
        var actionBtn = new Button
        {
            Style = (Style)Application.Current.FindResource("MainButton"),
            Content = state == TweakState.Applied ? "تراجع" : "تطبيق",
        };

        var header = new StackPanel { Orientation = Orientation.Horizontal };
        header.Children.Add(new TextBlock { Text = tweak.Name, FontSize = 15, FontWeight = FontWeights.Bold });
        header.Children.Add(new Border
        {
            Background = SafetyBrush(tweak.Safety), CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 2, 8, 2),
            Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = SafetyLabel(tweak.Safety), FontSize = 10, Foreground = Brushes.White }
        });

        var card = new Border
        {
            Style = (Style)Application.Current.FindResource("CardBorder"),
            Margin = new Thickness(0, 0, 0, 12),
        };
        var panel = new StackPanel();
        panel.Children.Add(header);
        panel.Children.Add(new Textblock_desc(tweak.Description));
        panel.Children.Add(new Textblock_desc($"الافتراضي: {tweak.DefaultValue}  •  المقترح: {tweak.RecommendedValue}  •  {(tweak.RequiresAdmin ? "يتطلب صلاحيات المسؤول" : "بلا صلاحيات إضافية")}", small: true));

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        status.SetState(state);
        footer.Children.Add(status.Text);
        footer.Children.Add(actionBtn);
        if (state == TweakState.Unsupported && tweak.RequiresAdmin && !Engine.Environment.IsAdmin)
        {
            actionBtn.IsEnabled = false;
            status.Text.Text += " — شغّل التطبيق كمدير لتفعيله";
        }
        panel.Children.Add(footer);

        actionBtn.Click += (_, _) =>
        {
            actionBtn.IsEnabled = false;
            var current = Engine.Inspect(tweak);
            var result = current == TweakState.Applied ? Engine.Revert(tweak) : Engine.Apply(tweak);
            MessageBox.Show(result.Message, "Hellah OS", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        };

        _rows.Add((tweak, actionBtn, status.Text));
        card.Child = panel;
        return card;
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
