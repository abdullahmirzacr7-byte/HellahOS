using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using HellahOS.Core.Debloat;
using HellahOS.Core.Engine;
using HellahOS.Core.Models;

namespace HellahOS.App.Views;

/// <summary>
/// معالج التحسين خطوة بخطوة: اختيار مستوى التنظيف → معاينة كل ما سيتغير → تأكيد وتنفيذ → إنهاء مع خيارات
/// إعادة التشغيل أو الدخول إلى BIOS/UEFI. كل تعديل يمر عبر TweakEngine وحذف التطبيقات يقتصر على المثبّت.
/// </summary>
public partial class WizardView : UserControl, Ui.IRefreshable
{
    enum Step { Choose, Preview, Apply, Done }

    static readonly TweakEngine Engine = new();

    DebloatPreset _preset = DebloatPreset.Standard;
    DebloatPlan? _plan;
    List<(string PackageName, string FullName)>? _installedApps;
    bool _running;

    TextBlock _log = null!;

    public WizardView()
    {
        InitializeComponent();
        Build(Step.Choose);
    }

    public void RefreshView() => Build(Step.Choose);

    // ===== 1) اختيار المستوى =====
    void Build(Step step)
    {
        RootPanel.Children.Clear();

        RootPanel.Children.Add(Ui.SectionTitle(
            "Debloat",
            "تنظيف Windows خطوة بخطوة: اختر المستوى، راجع كل ما سيتغير، ثم نفّذ. لا يتغير شيء قبل موافقتك."));

        switch (step)
        {
            case Step.Choose: BuildChoose(); break;
            case Step.Preview: BuildPreview(); break;
            case Step.Apply: BuildApply(); break;
            case Step.Done: BuildDone(); break;
        }
    }

    void BuildChoose()
    {
        foreach (var preset in Enum.GetValues<DebloatPreset>())
        {
            var plan = DebloatManager.Plan(preset);
            bool selected = _preset == preset;

            var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
            card.Background = selected ? Ui.Brush("PrimarySoft") : Ui.Brush("CardBrush");
            card.BorderBrush = selected ? Ui.Brush("PrimaryBrush") : Ui.Brush("BorderStrong");
            card.Cursor = System.Windows.Input.Cursors.Hand;
            card.MouseLeftButtonUp += (_, _) => { _preset = preset; Build(Step.Choose); };

            var stack = new StackPanel();
            var head = new StackPanel { Orientation = Orientation.Horizontal };
            head.Children.Add(Ui.IconTile("sparkles", Ui.Brush(preset == DebloatPreset.Full ? "WarningBrush" : "PrimaryBrush"), 38));
            var titleStack = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = plan.Title,
                Style = (Style)Application.Current!.FindResource("TblCardTitle"),
            });
            head.Children.Add(titleStack);
            stack.Children.Add(head);

            stack.Children.Add(new TextBlock
            {
                Text = plan.Description,
                Style = (Style)Application.Current!.FindResource("TblBody"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0),
            });

            var meta = new TextBlock
            {
                Text = preset == DebloatPreset.Basic
                    ? $"{plan.Tweaks.Count} تعديل خصوصية · لا حذف تطبيقات"
                    : $"{plan.Tweaks.Count} تعديلًا · حذف حتى {plan.AppPatterns.Count} تطبيقًا مثبتًا مسبقًا",
                Style = (Style)Application.Current!.FindResource("TblMicro"),
                Margin = new Thickness(0, 8, 0, 0),
            };
            stack.Children.Add(meta);
            card.Child = stack;
            RootPanel.Children.Add(card);
        }

        var note = Ui.Banner(false, false, "قبل أن تبدأ",
            "سيُنشأ تلقائيًا: نقطة استعادة للنظام + نسخة احتياطية من قيمة كل تعديل قبل تغييرها. " +
            "قد تومض الشاشة لحظة أثناء التنفيذ وهذا طبيعي، ومعظم التطبيقات المحذوفة ترجع من متجر مايكروسوفت.",
            null, null);
        note.Margin = new Thickness(0, 4, 0, 0);
        RootPanel.Children.Add(note);

        var next = Ui.Button("متابعة إلى المعاينة", "BtnPrimary");
        next.MinHeight = 40;
        next.Margin = new Thickness(0, 14, 0, 0);
        next.Click += (_, _) => { _plan = DebloatManager.Plan(_preset); Build(Step.Preview); _ = LoadAppsAsync(); };
        RootPanel.Children.Add(next);
    }

    // ===== 2) المعاينة =====
    async Task LoadAppsAsync()
    {
        if (_plan is null || _plan.AppPatterns.Count == 0) { _installedApps = []; return; }
        var patterns = _plan.AppPatterns.ToArray();
        var apps = await Task.Run(() => DebloatManager.FindInstalledApps(patterns));
        _installedApps = apps;
        // إن كنا ما زلنا في خطوة المعاينة، أعد رسم القائمة بالنتيجة الفعلية
        if (RootPanel.Children.Count > 0) Build(Step.Preview);
    }

    void BuildPreview()
    {
        if (_plan is null) { Build(Step.Choose); return; }

        var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = $"المعاينة — { _plan.Title}",
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
        });
        stack.Children.Add(new TextBlock
        {
            Text = _plan.Description,
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
        });

        // تعديلات Registry
        stack.Children.Add(new TextBlock
        {
            Text = $"تعديلات الإعدادات ({_plan.Tweaks.Count}) — كلها قابلة للتراجع من قسم النسخ الاحتياطي:",
            Style = (Style)Application.Current!.FindResource("TblBody"),
            Margin = new Thickness(0, 14, 0, 0),
        });
        stack.Children.Add(new TextBlock
        {
            Text = string.Join(" · ", _plan.Tweaks.Select(t => t.Name)),
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Foreground = Ui.Brush("MutedTextBrush"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0),
        });

        // التطبيقات
        if (_plan.AppPatterns.Count > 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = _installedApps is null
                    ? $"جارٍ فحص التطبيقات المثبتة من حتى {_plan.AppPatterns.Count} نمطًا…"
                    : _installedApps.Count == 0
                        ? "لا يوجد من هذه التطبيقات مثبّت على جهازك — لن يُحذف شيء."
                        : $"سيُحذف {_installedApps.Count} تطبيقًا مثبّتًا الآن (ترجع كلها من متجر مايكروسوفت):",
                Style = (Style)Application.Current!.FindResource("TblBody"),
                Margin = new Thickness(0, 14, 0, 0),
            });
            if (_installedApps?.Count > 0)
                stack.Children.Add(new TextBlock
                {
                    Text = string.Join(" · ", _installedApps.Select(a => a.PackageName)),
                    Style = (Style)Application.Current!.FindResource("TblMicro"),
                    Foreground = Ui.Brush("MutedTextBrush"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 6, 0, 0),
                });
        }

        stack.Children.Add(new TextBlock
        {
            Text = "تنبيه: بعض التغييرات لا تكتمل إلا بعد إعادة التشغيل، وسيظهر خيارها في النهاية.",
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Foreground = Ui.Brush("FaintTextBrush"),
            Margin = new Thickness(0, 14, 0, 0),
        });

        card.Child = stack;
        RootPanel.Children.Add(card);

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var back = Ui.Button("رجوع", "BtnSecondary");
        back.MinHeight = 38;
        back.Click += (_, _) => Build(Step.Choose);
        row.Children.Add(back);

        var apply = Ui.Button("تطبيق الآن", _preset == DebloatPreset.Full ? "BtnDanger" : "BtnPrimary");
        apply.MinHeight = 38;
        apply.Margin = new Thickness(10, 0, 0, 0);
        apply.Click += (_, _) => ConfirmAndRun();
        row.Children.Add(apply);
        RootPanel.Children.Add(row);
    }

    void ConfirmAndRun()
    {
        if (_running || _plan is null) return;
        var owner = Window.GetWindow(this);
        var appsText = _plan.AppPatterns.Count == 0 ? ""
            : _installedApps is null ? "\n(قائمة التطبيقات ما زالت تُفحص — ستُحذف المثبّت منها فقط)"
            : $"\nحذف التطبيقات: {(_installedApps.Count == 0 ? "لا شيء مثبّت" : _installedApps.Count.ToString())}";
        bool ok = Ui.Confirm("تأكيد التنفيذ",
            $"سيُطبَّق مستوى «{_plan.Title}»:\n\n" +
            $"تعديلات الإعدادات: {_plan.Tweaks.Count}{appsText}\n\n" +
            "نقطة استعادة ونسخة احتياطية لكل تعديل تُنشأ تلقائيًا. متابعة؟",
            "تنفيذ", "إلغاء", danger: _preset == DebloatPreset.Full, owner: owner);
        if (!ok) return;
        Build(Step.Apply);
        _ = RunAsync();
    }

    // ===== 3) التنفيذ =====
    void BuildApply()
    {
        RootPanel.Children.Add(Ui.Banner(false, false, "جارٍ التنفيذ",
            "لا تُغلق التطبيق. إنشاء نقطة الاستعادة قد يستغرق حتى دقيقة، وكل خطوة تظهر أدناه.",
            null, null));

        var card = Ui.Card(new Thickness(0, 0, 0, 10), 14);
        _log = new TextBlock
        {
            Style = (Style)Application.Current!.FindResource("TblMono"),
            FontSize = 12,
            Foreground = Ui.Brush("MutedTextBrush"),
            TextWrapping = TextWrapping.Wrap,
        };
        card.Child = _log;
        RootPanel.Children.Add(card);
    }

    async Task RunAsync()
    {
        _running = true;
        var dispatcher = Dispatcher;
        void Log(string line) => dispatcher.Invoke(() => _log.Text += line + Environment.NewLine);

        try
        {
            // 1) نقطة استعادة (أفضل جهد — فشلها لا يوقف التنفيذ ويُسجَّل)
            Log("— إنشاء نقطة استعادة للنظام…");
            var (rpOk, rpMsg) = await Task.Run(() =>
                new HellahOS.Core.Backup.RestorePointManager().CreateRestorePoint("Hellah OS — قبل التنظيف"));
            Log(rpOk ? "نقطة الاستعادة: تمت." : $"نقطة الاستعادة: {rpMsg} (التنفيذ يكمل — النسخ الاحتياطي لكل تعديل يعمل دومًا)");

            // 2) تعديلات الإعدادات عبر المحرك (نسخ احتياطي + تحقق لكل تعديل)
            int applied = 0, skipped = 0, failed = 0, needRestart = 0;
            foreach (var tweak in _plan!.Tweaks)
            {
                var result = await Task.Run(() => Engine.Apply(tweak));
                switch (result.State)
                {
                    case TweakState.Failed or TweakState.PartiallyApplied:
                        failed++; Log($"✗ {tweak.Name}: {result.Message}"); break;
                    case TweakState.Applied or TweakState.RequiresRestart:
                        applied++;
                        if (result.State == TweakState.RequiresRestart) needRestart++;
                        Log($"✓ {tweak.Name}");
                        break;
                    default:
                        skipped++; Log($"• {tweak.Name}: مطبق مسبقًا/غير مدعوم"); break;
                }
            }
            Log($"— التعديلات: {applied} نجح · {skipped} تجاوز · {failed} فشل.");

            // 3) حذف التطبيقات المثبّتة فقط
            int removed = 0, failedApps = 0;
            if (_plan.AppPatterns.Count > 0)
            {
                var apps = _installedApps ?? await Task.Run(() => DebloatManager.FindInstalledApps(_plan.AppPatterns.ToArray()));
                Log($"— حذف التطبيقات: {apps.Count} مثبّتًا يطابق القائمة.");
                foreach (var app in apps)
                {
                    var r = await Task.Run(() => DebloatManager.RemoveApp(app.FullName));
                    if (r.Removed) { removed++; Log($"✓ حُذف {app.PackageName}"); }
                    else { failedApps++; Log($"✗ {app.PackageName}: {r.Message}"); }
                }
            }
            Log($"— انتهى التنفيذ: {applied} تعديلًا و{removed} تطبيقًا. {(needRestart > 0 ? "بعض التعديلات تحتاج إعادة تشغيل." : "")}");
        }
        catch (Exception ex)
        {
            Log($"✗ خطأ غير متوقع: {ex.Message}");
        }
        finally
        {
            _running = false;
            dispatcher.Invoke(() => Build(Step.Done));
        }
    }

    // ===== 4) النهاية =====
    void BuildDone()
    {
        RootPanel.Children.Add(Ui.Banner(false, false, "اكتمل التنفيذ",
            "هذه آخر خطوة. لتكتمل بعض التغييرات أعد التشغيل، أو ادخل إلى BIOS/UEFI لتطبيق توصيات العتاد إن كنت تحتاجها.",
            null, null));

        var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = "ماذا بعد؟",
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
        });
        stack.Children.Add(new TextBlock
        {
            Text = "• إعادة التشغيل الآن: يُعاد الجهاز خلال 30 ثانية مع إمكانية الإلغاء." + Environment.NewLine +
                   "• إعادة التشغيل إلى BIOS/UEFI: للوحات الحديثة فقط — احفظ عملك أولًا." + Environment.NewLine +
                   "• لاحقًا: تبقى التعديلات مطبقة، ويمكن التراجع من قسم النسخ الاحتياطي.",
            Style = (Style)Application.Current!.FindResource("TblBody"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0),
        });
        card.Child = stack;
        RootPanel.Children.Add(card);

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var owner = Window.GetWindow(this);

        var restart = Ui.Button("إعادة التشغيل الآن", "BtnPrimary");
        restart.MinHeight = 40;
        restart.Click += (_, _) => Ui.OfferRestart(owner, "انتهى معالج التحسين");
        row.Children.Add(restart);

        var bios = Ui.Button("إعادة التشغيل إلى BIOS/UEFI", "BtnSecondary");
        bios.MinHeight = 40;
        bios.Margin = new Thickness(10, 0, 0, 0);
        bios.Click += (_, _) =>
        {
            bool ok = Ui.Confirm("إعادة التشغيل إلى BIOS/UEFI",
                "سيُعاد تشغيل الجهاز ثم يدخل إعدادات اللوحة مباشرة (shutdown /r /fw)." + Environment.NewLine +
                "يعمل على الأجهزة الحديثة بإقلاع UEFI فقط. احفظ عملك المفتوح أولًا. متابعة؟",
                "إعادة التشغيل إلى UEFI", "إلغاء", danger: true, owner: owner);
            if (!ok) return;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("shutdown", "/r /fw /t 10")
            { UseShellExecute = false, CreateNoWindow = true });
        };
        row.Children.Add(bios);

        var later = Ui.Button("لاحقًا", "BtnGhost");
        later.MinHeight = 40;
        later.Margin = new Thickness(10, 0, 0, 0);
        later.Click += (_, _) => Build(Step.Choose);
        row.Children.Add(later);

        RootPanel.Children.Add(row);
    }
}
