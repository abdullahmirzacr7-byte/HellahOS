using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using HellahOS.Core.Backup;
using HellahOS.Core.Engine;
using HellahOS.Core.Logging;
using HellahOS.Core.Models;
using HellahOS.Core.Tweaks;

namespace HellahOS.App.Views;

/// <summary>النسخ الاحتياطي: نقاط استعادة، التعديلات المطبقة والتراجع، وتصدير السجل.</summary>
public partial class BackupView : UserControl, Ui.IRefreshable
{
    private readonly RestorePointManager _restorePoints = new();
    private readonly BackupManager _backups = new();
    private readonly TweakEngine _engine = new();

    public BackupView()
    {
        InitializeComponent();
        _ = BuildAsync();
    }

    public void RefreshView() => _ = BuildAsync();

    /// <summary>كل القراءات الثقيلة (WMI لنقاط الاستعادة + فحص كل التعديلات) تُجمع خارج خيط الواجهة.</summary>
    sealed record Snapshot(
        List<(DateTime Created, string Description)> Points,
        Dictionary<string, TweakState> States,
        int BackupCount);

    async Task BuildAsync()
    {
        RootPanel.Children.Clear();
        RootPanel.Children.Add(new TextBlock
        {
            Text = "جارٍ قراءة نقاط الاستعادة والتعديلات المطبقة…",
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 24, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        });

        var tweaks = Everything().ToList();
        var engine = _engine;
        var restorePoints = _restorePoints;
        var backups = _backups;
        try
        {
            var snap = await Task.Run(() => new Snapshot(
                restorePoints.ListRestorePoints(),
                tweaks.ToDictionary(t => t.Id, t => engine.Inspect(t)),
                backups.GetAll().Count));
            Build(snap);
        }
        catch (Exception ex)
        {
            // فشل القراءة يظهر كرسالة بدل بقاء الصفحة فارغة أو معلّقة.
            RootPanel.Children.Clear();
            RootPanel.Children.Add(Ui.Banner(true, false, "تعذّر تحميل الصفحة", ex.Message, null, null));
        }
    }

    void Build(Snapshot snap)
    {
        var states = snap.States;
        var rps = snap.Points;
        RootPanel.Children.Clear();

        var banner = Ui.Banner(false, false,
            "نقطة استعادة قبل التعديلات",
            "لقطة كاملة لإعدادات النظام والسجل قبل تعديلات كبيرة. تتطلب صلاحيات المسؤول. التراجع يستعيد القيمة الأصلية المحفوظة.",
            null, null);
        banner.Margin = new Thickness(0, 0, 0, 14);
        RootPanel.Children.Add(banner);

        // ===== نقاط الاستعادة =====
        var rpCard = Ui.Card(new Thickness(0, 0, 0, 14), 16);
        var rp = new StackPanel();

        var rpHeader = new Grid();
        rpHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
        rpHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        rpHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        rpHeader.Children.Add(Ui.IconTile("clock", Ui.Brush("PrimaryBrush"), 40));
        Grid.SetColumn(rpHeader.Children[0], 0);

        var rpTexts = new StackPanel();
        rpTexts.Children.Add(new TextBlock
        {
            Text = "نقطة استعادة النظام",
            Style = (Style)Application.Current!.FindResource("TblH2"),
        });
        rpTexts.Children.Add(new TextBlock
        {
            Text = "تتيح العودة إلى حالة سابقة قبل إجراء تعديلات كبيرة. لا تُنشأ تلقائيًا.",
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        Grid.SetColumn(rpTexts, 1);
        rpHeader.Children.Add(rpTexts);

        var create = Ui.Button("إنشاء نقطة استعادة الآن", "BtnPrimary");
                create.MinHeight = 38;
                create.Click += (_, _) => _ = CreateRestorePointAsync(create);
        Grid.SetColumn(create, 2);
        rpHeader.Children.Add(create);

        rp.Children.Add(rpHeader);

        rp.Children.Add(new TextBlock
        {
            Text = rps.Count > 0
                ? $"نقاط الاستعادة المتوفرة: {rps.Count}"
                : "لا توجد نقاط استعادة مخزنة أو حماية النظام غير مفعلة.",
            FontSize = 11.5,
            Foreground = Ui.Brush("MutedTextBrush"),
            Margin = new Thickness(0, 14, 0, 0),
        });

        if (rps.Count == 0)
        {
            rp.Children.Add(new TextBlock
            {
                Text = "أنشئ نقطة استعادة قبل تطبيق تعديلات متقدمة.",
                FontSize = 11.5,
                Foreground = Ui.Brush("FaintTextBrush"),
                Margin = new Thickness(0, 6, 0, 0),
            });
        }
        else
        {
            foreach (var (created, desc) in rps.Take(5))
            {
                rp.Children.Add(new TextBlock
                {
                    Text = $"{Ui.FormatTime(created)} — {desc}",
                    FontSize = 11,
                    Foreground = Ui.Brush("FaintTextBrush"),
                    Margin = new Thickness(0, 7, 0, 0),
                    TextWrapping = TextWrapping.Wrap,
                });
            }
        }

        rpCard.Child = rp;
        RootPanel.Children.Add(rpCard);

        // ===== التعديلات المطبقة =====
        var appliedCard = Ui.Card(new Thickness(0, 0, 0, 14), 16);
        var applied = new StackPanel();

        var appliedHeader = new Grid();
        appliedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
        appliedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        appliedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        appliedHeader.Children.Add(Ui.IconTile("shield", Ui.Brush("SuccessBrush"), 40));
        Grid.SetColumn(appliedHeader.Children[0], 0);

        var appliedTexts = new StackPanel();
        appliedTexts.Children.Add(new TextBlock
        {
            Text = "التعديلات المطبقة حاليًا",
            Style = (Style)Application.Current!.FindResource("TblH2"),
        });
        appliedTexts.Children.Add(new TextBlock
        {
            Text = "التراجع يستعيد قيمتك الأصلية المحفوظة — لا قيمًا افتراضية عامة.",
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        Grid.SetColumn(appliedTexts, 1);
        appliedHeader.Children.Add(appliedTexts);

        int appliedCount = 0;
        foreach (var tweak in Everything())
        {
            var state = states.TryGetValue(tweak.Id, out var known) ? known : TweakState.NotApplied;
            if (state is not (TweakState.Applied or TweakState.RequiresRestart)) continue;
            appliedCount++;

            var row = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var texts = new StackPanel();
            texts.Children.Add(new TextBlock
            {
                Text = tweak.Name,
                Style = (Style)Application.Current!.FindResource("TblBody"),
                TextWrapping = TextWrapping.Wrap,
            });
            texts.Children.Add(new TextBlock
            {
                Text = state == TweakState.RequiresRestart ? "مطبق · يحتاج إعادة تشغيل" : "مطبق",
                FontSize = 10.5,
                Foreground = Ui.Brush("SuccessText"),
                Margin = new Thickness(0, 2, 0, 0),
            });
            Grid.SetColumn(texts, 0);
            row.Children.Add(texts);

            var revert = Ui.Button("تراجع", "BtnSecondary");
                        revert.MinHeight = 32;
                        revert.Click += (_, _) => _ = RevertAsync(tweak, revert);
            Grid.SetColumn(revert, 1);
            row.Children.Add(revert);

            applied.Children.Add(row);
        }

        if (appliedCount == 0)
        {
            applied.Children.Add(Ui.EmptyState("check", "لا توجد تعديلات مطبقة",
                "ستظهر هنا التعديلات التي طبّقها Hellah OS ويمكن التراجع عنها."));
        }
        else
        {
            applied.Children.Add(new TextBlock
            {
                Text = $"{appliedCount} تعديلًا مطبقًا",
                FontSize = 11,
                Foreground = Ui.Brush("FaintTextBrush"),
                Margin = new Thickness(0, 12, 0, 0),
            });
        }

        appliedCard.Child = applied;
        RootPanel.Children.Add(appliedCard);

        // ===== التصدير =====
        var exportCard = Ui.Card(new Thickness(0, 0, 0, 4), 16);
        var export = new StackPanel();

        var exportHeader = new Grid();
        exportHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
        exportHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        exportHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        exportHeader.Children.Add(Ui.IconTile("download", Ui.Brush("SecondaryBrush"), 40));
        Grid.SetColumn(exportHeader.Children[0], 0);

        var exportTexts = new StackPanel();
        exportTexts.Children.Add(new TextBlock
        {
            Text = "التصدير والنسخ الاحتياطية",
            Style = (Style)Application.Current!.FindResource("TblH2"),
        });
        exportTexts.Children.Add(new TextBlock
        {
            Text = $"النسخ الاحتياطية المحفوظة للتعديلات: {snap.BackupCount}",
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 4, 0, 0),
        });
        Grid.SetColumn(exportTexts, 1);
        exportHeader.Children.Add(exportTexts);

        var exportBtn = Ui.Button("تصدير سجل العمليات (JSON)", "BtnSecondary", ExportLogs);
        exportBtn.MinHeight = 38;
        Grid.SetColumn(exportBtn, 2);
        exportHeader.Children.Add(exportBtn);

        export.Children.Add(exportHeader);
        exportCard.Child = export;
        RootPanel.Children.Add(exportCard);
    }

    static IReadOnlyList<TweakDefinition> Everything() => BuiltInTweaks.Everything();

    async Task CreateRestorePointAsync(Button button)
    {
        button.IsEnabled = false;
        try
        {
            var (ok, message) = await Task.Run(() => _restorePoints.CreateRestorePoint());
            Ui.Info(ok ? "تم" : "تنبيه", message, Window.GetWindow(this));
        }
        catch (Exception ex)
        {
            Ui.Info("تعذر الإنشاء", ex.Message, Window.GetWindow(this));
        }
        _ = BuildAsync();
    }

    async Task RevertAsync(TweakDefinition tweak, Button button)
    {
        button.IsEnabled = false;
        var original = button.Content;
        button.Content = Ui.BusyContent("جارٍ التراجع…");
        try
        {
            var result = await Task.Run(() => _engine.Revert(tweak));
            Ui.Info(result.State is TweakState.Failed or TweakState.PartiallyApplied ? "تعذّر التراجع" : "تم التراجع",
                result.Message, Window.GetWindow(this));
        }
        catch (Exception ex)
        {
            Ui.Info("حدث خطأ", ex.Message, Window.GetWindow(this));
        }
        finally
        {
            button.Content = original;
            button.IsEnabled = true;
        }
        _ = BuildAsync();
    }

    void ExportLogs()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "JSON|*.json",
            FileName = $"hellahos-log-{DateTime.Now:yyyy-MM-dd}.json",
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            new OperationLogger().ExportTo(dialog.FileName);
            Ui.Info("تم التصدير", $"تم حفظ السجل في:\n{dialog.FileName}", Window.GetWindow(this));
        }
        catch (Exception ex)
        {
            Ui.Info("تعذر التصدير", ex.Message, Window.GetWindow(this));
        }
    }
}