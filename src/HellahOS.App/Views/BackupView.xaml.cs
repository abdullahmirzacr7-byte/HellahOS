using System.Windows;
using System.Windows.Controls;
using HellahOS.Core.Backup;
using HellahOS.Core.Engine;
using HellahOS.Core.SystemInfo;

namespace HellahOS.App.Views;

/// <summary>قسم النسخ الاحتياطي والاستعادة — القسم 4.8: نقاط استعادة + التعديلات المطبقة + تراجع شامل.</summary>
public partial class BackupView : UserControl
{
    readonly RestorePointManager _restorePoints = new();
    readonly BackupManager _backups = new();
    readonly TweakEngine _engine = new();

    public BackupView()
    {
        InitializeComponent();
        Refresh();
    }

    void Refresh()
    {
        MainPanel.Children.Clear();

        // ===== نقطة الاستعادة =====
        var rpCard = Card();
        var rpPanel = new StackPanel();
        rpPanel.Children.Add(new TextBlock { Text = "نقطة استعادة النظام (Restore Point)", FontSize = 15, FontWeight = FontWeights.Bold });
        rpPanel.Children.Add(new TextBlock { Text = "لقطة كاملة لإعدادات النظام والسجل قبل إجراء تعديلات كبيرة. تتطلب صلاحيات المسؤول.", FontSize = 12, Opacity = 0.7, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });

        var rpBtn = new Button
        {
            Style = (Style)Application.Current.FindResource("PrimaryButton"),
            Content = "إنشاء نقطة استعادة الآن",
            Margin = new Thickness(0, 10, 0, 0),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
        };
        rpBtn.Click += (_, _) =>
        {
            rpBtn.IsEnabled = false;
            var (ok, msg) = _restorePoints.CreateRestorePoint();
            MessageBox.Show(msg, ok ? "تم" : "تنبيه", MessageBoxButton.OK,
                ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            rpBtn.IsEnabled = true;
        };
        rpPanel.Children.Add(rpBtn);

        var rps = _restorePoints.ListRestorePoints();
        rpPanel.Children.Add(new TextBlock { Text = rps.Count > 0 ? $"نقاط الاستعادة المتوفرة: {rps.Count}" : "لا توجد نقاط استعادة مخزنة أو حماية النظام غير مفعلة.", FontSize = 11, Opacity = 0.55, Margin = new Thickness(0, 8, 0, 0) });
        foreach (var (created, desc) in rps.Take(5))
            rpPanel.Children.Add(new TextBlock { Text = $"• {created:yyyy-MM-dd HH:mm} — {desc}", FontSize = 11, Opacity = 0.65, Margin = new Thickness(0, 2, 0, 0) });
        rpCard.Child = rpPanel;
        MainPanel.Children.Add(rpCard);

        // ===== التعديلات المطبقة =====
        var appliedCard = Card();
        var appliedPanel = new StackPanel();
        appliedPanel.Children.Add(new TextBlock { Text = "التعديلات المطبقة حاليًا", FontSize = 15, FontWeight = FontWeights.Bold });
        appliedPanel.Children.Add(new TextBlock { Text = "التراجع يستعيد قيمتك الأصلية المحفوظة — لا قيمًا افتراضية عامة.", FontSize = 11, Opacity = 0.6, Margin = new Thickness(0, 4, 0, 0) });

        int appliedCount = 0;
        foreach (var tweak in HellahOS.Core.Tweaks.BuiltInTweaks.Everything())
        {
            var state = _engine.Inspect(tweak);
            if (state is not (HellahOS.Core.Models.TweakState.Applied or HellahOS.Core.Models.TweakState.RequiresRestart)) continue;
            appliedCount++;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            row.Children.Add(new TextBlock { Text = $"✔ {tweak.Name}", FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            var revertBtn = new Button
            {
                Style = (Style)Application.Current.FindResource("PrimaryButton"),
                Content = "تراجع",
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(12, 0, 0, 0),
                FontSize = 11,
            };
            revertBtn.Click += (_, _) =>
            {
                var result = _engine.Revert(tweak);
                MessageBox.Show(result.Message, "Hellah OS", MessageBoxButton.OK, MessageBoxImage.Information);
                Refresh();
            };
            row.Children.Add(revertBtn);
            appliedPanel.Children.Add(row);
        }
        if (appliedCount == 0)
            appliedPanel.Children.Add(new TextBlock { Text = "لا توجد تعديلات مطبقة عبر Hellah OS.", FontSize = 12, Opacity = 0.6, Margin = new Thickness(0, 8, 0, 0) });
        appliedCard.Child = appliedPanel;
        MainPanel.Children.Add(appliedCard);

        // ===== تصدير السجلات والنسخ الاحتياطية =====
        var exportCard = Card();
        var exportPanel = new StackPanel();
        exportPanel.Children.Add(new TextBlock { Text = "التصدير", FontSize = 15, FontWeight = FontWeights.Bold });
        exportPanel.Children.Add(new TextBlock { Text = $"النسخ الاحتياطية المحفوظة للتعديلات: {_backups.GetAll().Count}", FontSize = 12, Opacity = 0.7, Margin = new Thickness(0, 6, 0, 0) });

        var exportBtn = new Button
        {
            Style = (Style)Application.Current.FindResource("PrimaryButton"),
            Content = "تصدير سجل العمليات (JSON)",
            Margin = new Thickness(0, 10, 0, 0),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
        };
        exportBtn.Click += (_, _) =>
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON|*.json", FileName = $"hellahos-log-{DateTime.Now:yyyy-MM-dd}.json"
            };
            if (dlg.ShowDialog() == true)
            {
                new HellahOS.Core.Logging.OperationLogger().ExportTo(dlg.FileName);
                MessageBox.Show($"تم التصدير إلى:\n{dlg.FileName}", "تم", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        };
        exportPanel.Children.Add(exportBtn);
        exportCard.Child = exportPanel;
        MainPanel.Children.Add(exportCard);
    }

    static Border Card() => new()
    {
        Style = (Style)Application.Current.FindResource("Card"),
        Margin = new Thickness(0, 0, 0, 12),
    };
}
