using System.IO;
using System.Windows;
using System.Windows.Controls;
using HellahOS.Core.Backup;
using HellahOS.Core.Logging;

namespace HellahOS.App.Views;

/// <summary>الإعدادات: صفحة معلومات حقيقية، مع توضيح أن خيارات الإعداد لم تُنفّذ بعد.</summary>
public partial class SettingsView : UserControl, Ui.IRefreshable
{
    private readonly RestorePointManager _restorePoints = new();

    public SettingsView()
    {
        InitializeComponent();
        Build();
    }

    public void RefreshView() => Build();

    void Build()
    {
        RootPanel.Children.Clear();

        var banner = Ui.Banner(true, false,
            "الإعدادات قيد التطوير",
            "لا يوجد إعدادات محفوظة بعد. هذه الصفحة تعرض معلومات النظام ومسارات العمل فقط، بلا أي خيارات وهمية.",
            null, null);
        banner.Margin = new Thickness(0, 0, 0, 14);
        RootPanel.Children.Add(banner);

        var env = HellahOS.Core.SystemInfo.SystemEnvironment.Detect();
        string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HellahOS", "logs");
        string backupDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HellahOS", "backups");

        int restorePoints = 0;
        try { restorePoints = _restorePoints.ListRestorePoints().Count; }
        catch { restorePoints = 0; }

        var card = Ui.Card(new Thickness(0, 0, 0, 14), 16);
        var stack = new StackPanel();
        stack.Children.Add(Ui.SectionTitle("معلومات النظام", "قراءة مباشرة من الجهاز ومسارات العمل."));
        stack.Children.Add(Ui.InfoGrid(new (string, string)[]
        {
            ("Windows", $"{env.WindowsVersion} · Build {env.Build}"),
            ("البنية", env.Architecture),
            ("صلاحيات المسؤول", env.IsAdmin ? "مفعّلة" : "غير مفعّلة"),
            ("النسخة", "v0.2 · .NET 8"),
            ("مسار السجل", logDir),
            ("مسار النسخ الاحتياطي", backupDir),
            ("نقاط الاستعادة", $"{restorePoints} متوفرة"),
        }));
        card.Child = stack;
        RootPanel.Children.Add(card);

        var planned = Ui.Card(new Thickness(0, 0, 0, 0), 16);
        var plannedStack = new StackPanel();
        plannedStack.Children.Add(Ui.SectionTitle("مخطط العمل القادم",
            "أشياء تُضاف لاحقًا؛ لا توجد أزرار أو خيارات لهذه البنود الآن."));
        foreach (var item in new[]
        {
            "إعداد اللغة واتجاه النافذة (RTL/LTR).",
            "خيارات السجل: حفظ/مسح/تصدير إعدادات.",
            "ملفات شخصية (Profiles): موازن، ألعاب، أداء، خصوصية.",
        })
        {
            plannedStack.Children.Add(new TextBlock
            {
                Text = "• " + item,
                FontSize = 12.5,
                Foreground = Ui.Brush("MutedTextBrush"),
                Margin = new Thickness(0, 8, 0, 0),
                TextWrapping = TextWrapping.Wrap,
            });
        }
        planned.Child = plannedStack;
        RootPanel.Children.Add(planned);
    }
}