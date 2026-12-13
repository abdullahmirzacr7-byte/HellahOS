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
        int applied = 0, total = 0;
        foreach (var t in HellahOS.Core.Tweaks.BuiltInTweaks.All())
        {
            total++;
            if (engine.Inspect(t) == HellahOS.Core.Models.TweakState.Applied) applied++;
        }

        var cards = new (string Title, string Value)[]
        {
            ("إصدار Windows", env.WindowsVersion),
            ("رقم الإصدار (Build)", env.Build.ToString()),
            ("بنية النظام", env.Architecture),
            ("المعالج", System.Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "غير معروف"),
            ("الذاكرة RAM", $"{env.TotalRamMb:N0} MB"),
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
}
