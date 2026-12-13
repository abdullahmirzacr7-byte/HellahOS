using System.Windows;
using System.Windows.Controls;
using HellahOS.Core.Engine;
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
            CardsPanel.Items.Add(border);
        }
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
