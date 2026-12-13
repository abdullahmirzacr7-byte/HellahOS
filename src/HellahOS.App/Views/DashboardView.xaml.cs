using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HellahOS.Core.Engine;
using HellahOS.Core.Models;
using HellahOS.Core.SystemInfo;

namespace HellahOS.App.Views;

/// <summary>لوحة التحكم — القسم 4.1. تصميم Monitor: كثافة معلومات + فعل واحد واضح.</summary>
public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();

        var env = SystemEnvironment.Detect();
        var engine = new TweakEngine();
        var allTweaks = HellahOS.Core.Tweaks.BuiltInTweaks.Everything();
        int applied = 0;
        foreach (var t in allTweaks)
            if (engine.Inspect(t) == TweakState.Applied) applied++;

        var (cpuLoad, ramAvailMb) = ReadLiveStats();
        var drive = new System.IO.DriveInfo("C");
        string gpu = ReadGpuName();

        RootPanel.Children.Add(SpecSection("بيانات الجهاز", new (string, string)[]
        {
            ("Windows", $"{env.WindowsVersion} · Build {env.Build}"),
            ("بنية النظام", env.Architecture),
            ("المعالج", Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "غير معروف"),
            ("كرت الشاشة", gpu),
            ("الذاكرة", $"{env.TotalRamMb:N0} MB · متاح الآن {ramAvailMb:N0} MB"),
            ("المعالج الآن", $"{cpuLoad}%"),
            ("التخزين C:", $"{drive.TotalFreeSpace / 1024.0 / 1024 / 1024:N0} GB من {drive.TotalSize / 1024.0 / 1024 / 1024:N0} GB"),
            ("صلاحيات المسؤول", env.IsAdmin ? "مفعّلة" : "غير مفعّلة — بعض التعديلات معطلة"),
            ("خطة الطاقة", ReadActivePowerPlan()),
            ("التعديلات المطبقة", $"{applied} من {allTweaks.Count}"),
        }));

        RootPanel.Children.Add(BulkApplySection(allTweaks, engine));
    }

    /// <summary>قسم معلومات: صفوف (تسمية جانبية، قيمة موازية) داخل بطاقة واحدة.</summary>
    Border SpecSection(string title, (string Label, string Value)[] rows)
    {
        var card = new Border { Style = (Style)Application.Current.FindResource("Card"), Margin = new Thickness(0, 14, 0, 18) };
        var panel = new StackPanel();

        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        header.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current.FindResource("PageSubtitle"), FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.FindResource("TextBrush") });
        panel.Children.Add(header);

        foreach (var (label, value) in rows)
        {
            var row = new Grid { Margin = new Thickness(0, 7, 0, 7) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180, GridUnitType.Auto) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            row.Children.Add(new TextBlock { Text = label, Style = (Style)Application.Current.FindResource("MetaText") });
            var valueText = new TextBlock
            {
                Text = value,
                FontSize = 13,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 0),
            };
            valueText.SetValue(Grid.ColumnProperty, 1);
            row.Children.Add(valueText);

            panel.Children.Add(row);
            panel.Children.Add(new Border { Height = 1, Background = (Brush)Application.Current.FindResource("BorderBrush"), Margin = new Thickness(0, 7, 0, 7) });
        }

        card.Child = panel;
        return card;
    }

    /// <summary>قسم التطبيق الشامل: ثلاثة أزرار مستوى + شرح.</summary>
    Border BulkApplySection(IReadOnlyList<TweakDefinition> tweaks, TweakEngine engine)
    {
        var card = new Border { Style = (Style)Application.Current.FindResource("Card"), Margin = new Thickness(0, 0, 0, 8) };
        var panel = new StackPanel();

        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 4) };
        header.Children.Add(new TextBlock { Text = "تطبيق شامل بضغطة زر", Style = (Style)Application.Current.FindResource("PageSubtitle"), FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.FindResource("TextBrush") });
        panel.Children.Add(header);
        panel.Children.Add(new TextBlock
        {
            Text = "اختر مستوى التطبيق — يطبق التعديلات المناسبة له فقط. كل تعديل يُحفظ أصله ويمكن التراجع عنه.",
            Style = (Style)Application.Current.FindResource("MetaText"), Margin = new Thickness(0, 0, 0, 12),
        });

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        ApplyLevelButton(row, "بسيط", "آمن فقط", SafetyLevel.Safe, tweaks, engine, brush: (Brush)Application.Current.FindResource("SuccessBrush"));
        ApplyLevelButton(row, "متوسط", "آمن + متوسط", SafetyLevel.Moderate, tweaks, engine, brush: (Brush)Application.Current.FindResource("WarningBrush"));
        ApplyLevelButton(row, "احترافي", "شامل المتقدمة", SafetyLevel.Advanced, tweaks, engine, brush: (Brush)Application.Current.FindResource("DangerBrush"));

        panel.Children.Add(row);
        card.Child = panel;
        return card;
    }

    void ApplyLevelButton(StackPanel row, string name, string desc, SafetyLevel level,
        IReadOnlyList<TweakDefinition> tweaks, TweakEngine engine, Brush brush)
    {
        int count = tweaks.Count(t => t.Safety <= level);

        var btn = new Button
        {
            Style = (Style)Application.Current.FindResource("SecondaryButton"),
            Padding = new Thickness(14, 10, 14, 10),
            Margin = new Thickness(0, 0, 10, 0),
        };
        var panel = new StackPanel();
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(new Border
        {
            Background = brush, CornerRadius = new CornerRadius(999), Width = 8, Height = 8,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0),
        });
        top.Children.Add(new TextBlock { Text = name, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.FindResource("TextBrush") });
        panel.Children.Add(top);
        panel.Children.Add(new TextBlock { Text = $"{desc} · {count} تعديلًا", Style = (Style)Application.Current.FindResource("MetaText"), Margin = new Thickness(0, 4, 0, 0) });
        btn.Content = panel;

        btn.Click += async (_, _) =>
        {
            var confirm = MessageBox.Show(
                $"سيتم تطبيق مستوى «{name}» على {count} تعديلًا عبر كل الأقسام.\nكل تعديل يُحفظ أصله قبل التغيير ويمكن التراجع عنه.\nمتابعة؟",
                "تطبيق شامل", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;
            btn.IsEnabled = false;
            var result = await System.Threading.Tasks.Task.Run(() => engine.ApplyBatch(tweaks, level));
            MessageBox.Show(result.Summary, "انتهى التطبيق الشامل", MessageBoxButton.OK,
                result.Failed > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
            btn.IsEnabled = true;
        };
        row.Children.Add(btn);
    }

    static string ReadActivePowerPlan()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("powercfg", "/getactivescheme")
            {
                RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8
            };
            using var p = System.Diagnostics.Process.Start(psi);
            return p?.StandardOutput.ReadToEnd().Trim() ?? "غير معروفة";
        }
        catch { return "غير معروفة"; }
    }

    static (int CpuLoad, long RamAvailMb) ReadLiveStats()
    {
        int cpuLoad = 0;
        long ramAvail = 0;
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher("SELECT LoadPercentage FROM Win32_Processor");
            foreach (var mo in searcher.Get()) { cpuLoad = Convert.ToInt32(mo["LoadPercentage"] ?? 0); break; }
        }
        catch { }
        try { ramAvail = Microsoft.VisualBasic.Devices.ComputerInfoFallback.AvailablePhysicalMemoryMb(); }
        catch { }
        return (cpuLoad, ramAvail);
    }

    static string ReadGpuName()
    {
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
            foreach (var mo in searcher.Get()) return mo["Name"]?.ToString() ?? "غير معروف";
        }
        catch { }
        return "غير معروف";
    }
}
