using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HellahOS.Core.Engine;
using HellahOS.Core.Models;
using HellahOS.Core.SystemInfo;

namespace HellahOS.App.Views;

/// <summary>لوحة التحكم — القسم 4.1 من الوثيقة.</summary>
public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();

        var env = SystemEnvironment.Detect();
        var engine = new TweakEngine();
        var allTweaks = HellahOS.Core.Tweaks.BuiltInTweaks.Everything();
        int applied = 0, total = 0;
        foreach (var t in allTweaks)
        {
            total++;
            if (engine.Inspect(t) == HellahOS.Core.Models.TweakState.Applied) applied++;
        }

        // إحصاءات حية (فكرة مقتبسة من أدوات التحسين الحديثة)
        var (cpuLoad, ramAvailMb) = ReadLiveStats();
        var drive = new System.IO.DriveInfo("C");
        string gpu = ReadGpuName();

        var cards = new (string Title, string Value)[]
        {
            ("إصدار Windows", env.WindowsVersion),
            ("رقم الإصدار (Build)", env.Build.ToString()),
            ("بنية النظام", env.Architecture),
            ("المعالج", System.Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "غير معروف"),
            ("كرت الشاشة", gpu),
            ("الذاكرة RAM", $"{env.TotalRamMb:N0} MB (متاح الآن {ramAvailMb:N0} MB)"),
            ("استخدام المعالج الآن", $"{cpuLoad}%"),
            ("التخزين C:", $"{drive.TotalFreeSpace / 1024.0 / 1024 / 1024:N0} GB متاحة من {drive.TotalSize / 1024.0 / 1024 / 1024:N0} GB"),
            ("صلاحيات المسؤول", env.IsAdmin ? "متوفرة" : "غير متوفرة — بعض التعديلات معطلة"),
            ("خطة الطاقة", ReadActivePowerPlan()),
            ("التعديلات المطبقة", $"{applied} من {total}"),
        };

        foreach (var (title, value) in cards)
        {
            var border = new Border { Style = (Style)Application.Current.FindResource("CardBorder"), Margin = new Thickness(0, 0, 0, 12) };
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = title, FontSize = 12, Opacity = 0.6, Margin = new Thickness(0, 0, 0, 6) });
            panel.Children.Add(new TextBlock { Text = value, FontSize = 15, TextWrapping = TextWrapping.Wrap });
            border.Child = panel;
            CardsPanel.Children.Add(border);
        }

        // ===== الأوضاع الجماعية: بسيط / متوسط / احترافي (طلب المستخدم + القسم 11) =====
        var section = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        section.Children.Add(new TextBlock { Text = "تطبيق شامل بضغطة زر", FontSize = 20, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        section.Children.Add(new TextBlock { Text = "يطبق كل التعديلات المناسبة للمستوى الذي تختاره — يمكنك التراجع عن أي تعديل لاحقًا.", FontSize = 12, Opacity = 0.6, Margin = new Thickness(0, 0, 0, 12), TextWrapping = TextWrapping.Wrap });

        var profilesRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0) };
        var batchEngine = new TweakEngine();
        var allTweaksList = HellahOS.Core.Tweaks.BuiltInTweaks.Everything();

        var profiles = new (string Name, string Desc, SafetyLevel Max, string Accent)[]
        {
            ("بسيط", "التعديلات الآمنة فقط — مناسبة لأي جهاز، بدون مخاطرة.", HellahOS.Core.Models.SafetyLevel.Safe, "#4CD080"),
            ("متوسط", "الآمنة + المتوسطة — توازن بين الأداء والسلامة.", HellahOS.Core.Models.SafetyLevel.Moderate, "#E8B34B"),
            ("احترافي", "كل التعديلات شاملة المتقدمة — لمستخدمي الألعاب التنافسية.", HellahOS.Core.Models.SafetyLevel.Advanced, "#E06060"),
        };

        foreach (var (name, desc, maxSafety, accent) in profiles)
        {
            var card = new Border
            {
                Style = (Style)Application.Current.FindResource("ProfileCard"),
                Margin = new Thickness(0, 0, 12, 0),
            };
            var panel = new StackPanel();
            var header = new StackPanel { Orientation = Orientation.Horizontal };
            header.Children.Add(new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(accent)),
                CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 2, 10, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = name, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White },
            });
            panel.Children.Add(header);
            panel.Children.Add(new TextBlock { Text = desc, FontSize = 11.5, Opacity = 0.75, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0), MinHeight = 48 });

            int inScope = allTweaksList.Count(t => t.Safety <= maxSafety);
            panel.Children.Add(new TextBlock { Text = $"يشمل {inScope} تعديلًا", FontSize = 11, Opacity = 0.55, Margin = new Thickness(0, 6, 0, 10) });

            var applyBtn = new Button
            {
                Style = (Style)Application.Current.FindResource("MainButton"),
                Content = "تطبيق",
                HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
            };
            var chosen = maxSafety; var chosenName = name;
            applyBtn.Click += async (_, _) =>
            {
                var confirm = MessageBox.Show(
                    $"سيتم تطبيق مستوى «{chosenName}» على {allTweaksList.Count(t => t.Safety <= chosen)} تعديلًا عبر كل الأقسام.\n" +
                    "كل تعديل يُحفظ أصله قبل التغيير ويمكن التراجع عنه.\nمتابعة؟",
                    "تطبيق شامل", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;
                applyBtn.IsEnabled = false;
                var result = await System.Threading.Tasks.Task.Run(() => batchEngine.ApplyBatch(allTweaksList, chosen));
                MessageBox.Show(result.Summary, "انتهى التطبيق الشامل", MessageBoxButton.OK,
                    result.Failed > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
                applyBtn.IsEnabled = true;
            };
            panel.Children.Add(applyBtn);
            card.Child = panel;
            profilesRow.Children.Add(card);
        }
        section.Children.Add(profilesRow);
        RootPanel.Children.Add(section);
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

    /// <summary>قراءة حمل المعالج والذاكرة المتاحة الآن — عبر WMI وGlobalMemoryStatusEx.</summary>
    static (int CpuLoad, long RamAvailMb) ReadLiveStats()
    {
        int cpuLoad = 0;
        long ramAvail = 0;
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher(
                "SELECT LoadPercentage FROM Win32_Processor");
            foreach (var mo in searcher.Get())
            { cpuLoad = Convert.ToInt32(mo["LoadPercentage"] ?? 0); break; }
        }
        catch { }
        try { ramAvail = Microsoft.VisualBasic.Devices.ComputerInfoFallback.AvailablePhysicalMemoryMb(); }
        catch { }
        return (cpuLoad, ramAvail);
    }

    /// <summary>اسم كرت الشاشة من WMI.</summary>
    static string ReadGpuName()
    {
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher(
                "SELECT Name FROM Win32_VideoController");
            foreach (var mo in searcher.Get())
                return mo["Name"]?.ToString() ?? "غير معروف";
        }
        catch { }
        return "غير معروف";
    }
}
