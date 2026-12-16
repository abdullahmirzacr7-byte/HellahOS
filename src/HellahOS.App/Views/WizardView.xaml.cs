using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HellahOS.Core.Debloat;
using HellahOS.Core.Engine;
using HellahOS.Core.Models;
using HellahOS.Core.Performance;

namespace HellahOS.App.Views;

/// <summary>
/// معالج Debloat على شكل خطوات مرقّمة (شريط 1..6 أعلى الصفحة + السابق/التالي أسفلها):
/// قياس قبل → المستوى → المعاينة → التنفيذ → قياس بعد (مع نسب التحسن) → إنهاء بإعادة التشغيل أو دخول UEFI.
/// كل تعديل يمر عبر TweakEngine (نسخ احتياطي + تحقق) وحذف التطبيقات يقتصر على المثبّت.
/// </summary>
public partial class WizardView : UserControl, Ui.IRefreshable
{
    enum StepId { Measure, Choose, Preview, Apply, After, Done }

    static readonly (int Num, string Label, StepId Id)[] Steps =
    [
        (1, "قياس قبل", StepId.Measure),
        (2, "المستوى", StepId.Choose),
        (3, "المعاينة", StepId.Preview),
        (4, "التنفيذ", StepId.Apply),
        (5, "قياس بعد", StepId.After),
        (6, "الإنهاء", StepId.Done),
    ];

    static readonly TweakEngine Engine = new();

    int _step;

    BenchmarkResult? _before;
    BenchmarkResult? _after;
    bool _measuring;
    string _measureNote = "";

    DebloatPreset _preset = DebloatPreset.Standard;
    DebloatPlan? _plan;
    List<(string PackageName, string FullName)>? _installedApps;
    bool _running;

    TextBlock _log = null!;

    public WizardView()
    {
        InitializeComponent();
        Build();
    }

    public void RefreshView() => Build();

    // ===== الهيكل العام: عنوان + شريط الخطوات + المحتوى + السابق/التالي =====
    void Build()
    {
        RootPanel.Children.Clear();
        RootPanel.Children.Add(Ui.SectionTitle("Debloat",
            "تنظيف Windows خطوة بخطوة: قِس أداء جهازك قبل وبعد، راجع كل تغيير قبل التنفيذ. لا يتغير شيء قبل موافقتك."));
        RootPanel.Children.Add(BuildStepBar());

        var content = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        switch (Steps[_step].Id)
        {
            case StepId.Measure: BuildMeasure(content); break;
            case StepId.Choose: BuildChoose(content); break;
            case StepId.Preview: BuildPreview(content); break;
            case StepId.Apply: BuildApply(content); break;
            case StepId.After: BuildAfter(content); break;
            case StepId.Done: BuildDone(content); break;
        }
        RootPanel.Children.Add(content);
        RootPanel.Children.Add(BuildNavBar());
    }

    Border BuildStepBar()
    {
        var bar = Ui.Card(new Thickness(0, 0, 0, 0), 12);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 0; i < Steps.Length; i++)
        {
            var s = Steps[i];
            bool current = i == _step;
            bool done = i < _step;

            var chip = new StackPanel { Margin = new Thickness(i == 0 ? 0 : 14, 0, 0, 0) };
            var circle = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = current ? Ui.Brush("PrimaryBrush") : done ? Ui.Brush("SuccessSoft") : Ui.Brush("FieldBrush"),
                BorderBrush = current ? Ui.Brush("PrimaryBrush") : done ? Ui.Brush("SuccessBrush") : Ui.Brush("BorderStrong"),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new TextBlock
                {
                    Text = s.Num.ToString(),
                    FontSize = 12,
                    FontFamily = (FontFamily)Application.Current!.FindResource("FontMedium"),
                    Foreground = current ? Brushes.White : Ui.Brush("MutedTextBrush"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };
            chip.Children.Add(circle);
            chip.Children.Add(new TextBlock
            {
                Text = s.Label,
                FontSize = 11,
                FontFamily = (FontFamily)Application.Current!.FindResource("FontRegular"),
                Foreground = current ? Ui.Brush("TextBrush") : Ui.Brush("MutedTextBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0),
            });
            row.Children.Add(chip);
        }
        bar.Child = row;
        return bar;
    }

    StackPanel BuildNavBar()
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 16, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        var prev = Ui.Button("السابق", "BtnSecondary");
        prev.MinHeight = 38;
        prev.IsEnabled = _step > 0 && !_running && Steps[_step].Id != StepId.Apply;
        prev.Click += (_, _) => { if (_step > 0 && !_running) { _step--; Build(); } };
        row.Children.Add(prev);

        var id = Steps[_step].Id;
        if (id == StepId.Apply || id == StepId.Done) return row; // هاتان الخطوتان بلا «التالي»

        var (label, style, enabled) = id switch
        {
            StepId.Measure => ("التالي", "BtnPrimary", _before is not null),
            StepId.Choose => ("التالي", "BtnPrimary", true),
            StepId.Preview => ("تنفيذ الآن", _preset == DebloatPreset.Full ? "BtnDanger" : "BtnPrimary", true),
            StepId.After => ("التالي", "BtnPrimary", _after is not null),
            _ => ("التالي", "BtnPrimary", true),
        };

        var next = Ui.Button(label, style);
        next.MinHeight = 38;
        next.Margin = new Thickness(10, 0, 0, 0);
        next.IsEnabled = enabled && !_running;
        if (!enabled && id == StepId.Measure)
            next.ToolTip = "ابدأ القياس أولًا حتى تظهر نسبة التحسن في الخطوة 5.";
        next.Click += (_, _) => GoNext();
        row.Children.Add(next);

        return row;
    }

    void GoNext()
    {
        if (_running) return;
        switch (Steps[_step].Id)
        {
            case StepId.Measure:
                if (_before is null) return;
                _step = 1; _plan = null; Build(); _ = LoadAppsAfterChoose();
                break;
            case StepId.Choose:
                _plan = DebloatManager.Plan(_preset);
                _installedApps = null;
                _step = 2; Build(); _ = LoadAppsAsync();
                break;
            case StepId.Preview:
                ConfirmAndRun();
                break;
            case StepId.After:
                if (_after is null) return;
                _step = 5; Build();
                break;
        }
    }

    async Task LoadAppsAfterChoose() { } // التطبيقات تُفحص عند دخول المعاينة فقط

    // ===== خطوة 1: قياس قبل =====
    void BuildMeasure(StackPanel content)
    {
        var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = "قياس الأداء — قبل التعديلات",
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
        });
        stack.Children.Add(new TextBlock
        {
            Text = "ثلاثة قياسات فعلية: حمل المعالج، الذاكرة المتاحة، وزمن استجابة القرص. " +
                   "يستغرق القياس بضع ثوانٍ، وستُكرر نفس القياسات بعد التنفيذ لعرض نسبة التحسن.",
            Style = (Style)Application.Current!.FindResource("TblBody"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
        });

        if (_before is not null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = $"القياس تم في {_before.TakenAt:HH:mm:ss}",
                Style = (Style)Application.Current!.FindResource("TblMicro"),
                Foreground = Ui.Brush("SuccessText"),
                Margin = new Thickness(0, 10, 0, 0),
            });
            foreach (var line in BenchmarkCompare.Rows(null, _before))
                stack.Children.Add(new TextBlock
                {
                    Text = $"• {line.Label}: {line.After}",
                    Style = (Style)Application.Current!.FindResource("TblBody"),
                    Margin = new Thickness(0, 6, 0, 0),
                });
        }
        else
        {
            var run = Ui.Button(_measuring ? "جارٍ القياس…" : "ابدأ القياس", "BtnPrimary");
            run.MinHeight = 38;
            run.IsEnabled = !_measuring;
            run.Margin = new Thickness(0, 14, 0, 0);
            run.Click += (_, _) => _ = MeasureAsync(isAfter: false);
            stack.Children.Add(run);
            if (_measuring)
                stack.Children.Add(new TextBlock
                {
                    Text = _measureNote,
                    Style = (Style)Application.Current!.FindResource("TblMicro"),
                    Foreground = Ui.Brush("MutedTextBrush"),
                    Margin = new Thickness(0, 8, 0, 0),
                });
        }

        card.Child = stack;
        content.Children.Add(card);
    }

    async Task MeasureAsync(bool isAfter)
    {
        if (_measuring) return;
        _measuring = true;
        _measureNote = "يُقاس المعالج والذاكرة والقرص — لا تفتح برامج ثقيلة خلال القياس.";
        Build();
        try
        {
            var result = await Task.Run(BenchmarkRunner.Run);
            if (isAfter) _after = result; else _before = result;
        }
        catch (Exception ex)
        {
            _measureNote = "تعذر إكمال القياس: " + ex.Message;
        }
        finally
        {
            _measuring = false;
            Build();
        }
    }

    // ===== خطوة 2: المستوى =====
    void BuildChoose(StackPanel content)
    {
        foreach (var preset in Enum.GetValues<DebloatPreset>())
        {
            var plan = DebloatManager.Plan(preset);
            bool selected = _preset == preset;

            var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
            card.Background = selected ? Ui.Brush("PrimarySoft") : Ui.Brush("CardBrush");
            card.BorderBrush = selected ? Ui.Brush("PrimaryBrush") : Ui.Brush("BorderStrong");
            card.Cursor = System.Windows.Input.Cursors.Hand;
            card.MouseLeftButtonUp += (_, _) => { _preset = preset; Build(); };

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
            stack.Children.Add(new TextBlock
            {
                Text = preset == DebloatPreset.Basic
                    ? $"{plan.Tweaks.Count} تعديل خصوصية · لا حذف تطبيقات"
                    : $"{plan.Tweaks.Count} تعديلًا · حذف حتى {plan.AppPatterns.Count} تطبيقًا مثبتًا مسبقًا",
                Style = (Style)Application.Current!.FindResource("TblMicro"),
                Margin = new Thickness(0, 8, 0, 0),
            });
            card.Child = stack;
            content.Children.Add(card);
        }

        var note = Ui.Banner(false, false, "قبل أن تبدأ",
            "سيُنشأ تلقائيًا: نقطة استعادة للنظام + نسخة احتياطية من قيمة كل تعديل قبل تغييرها. " +
            "قد تومض الشاشة لحظة أثناء التنفيذ وهذا طبيعي، ومعظم التطبيقات المحذوفة ترجع من متجر مايكروسوفت.",
            null, null);
        content.Children.Add(note);
    }

    // ===== خطوة 3: المعاينة =====
    async Task LoadAppsAsync()
    {
        if (_plan is null || _plan.AppPatterns.Count == 0) { _installedApps = []; return; }
        var patterns = _plan.AppPatterns.ToArray();
        var apps = await Task.Run(() => DebloatManager.FindInstalledApps(patterns));
        _installedApps = apps;
        if (Steps[_step].Id == StepId.Preview) Build();
    }

    void BuildPreview(StackPanel content)
    {
        if (_plan is null) { _step = 1; Build(); return; }

        var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = $"المعاينة — {_plan.Title}",
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
        });
        stack.Children.Add(new TextBlock
        {
            Text = _plan.Description,
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
        });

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
            Text = "تنبيه: بعض التغييرات لا تكتمل إلا بعد إعادة التشغيل، وسيظهر خيارها في خطوة الإنهاء.",
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Foreground = Ui.Brush("FaintTextBrush"),
            Margin = new Thickness(0, 14, 0, 0),
        });

        card.Child = stack;
        content.Children.Add(card);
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
        _step = 3; Build();
        _ = RunAsync();
    }

    // ===== خطوة 4: التنفيذ =====
    void BuildApply(StackPanel content)
    {
        content.Children.Add(Ui.Banner(false, false, "جارٍ التنفيذ",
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
        content.Children.Add(card);
    }

    async Task RunAsync()
    {
        _running = true;
        var dispatcher = Dispatcher;
        void Log(string line) => dispatcher.Invoke(() => _log.Text += line + Environment.NewLine);

        try
        {
            Log("— إنشاء نقطة استعادة للنظام…");
            var (rpOk, rpMsg) = await Task.Run(() =>
                new HellahOS.Core.Backup.RestorePointManager().CreateRestorePoint("Hellah OS — قبل التنظيف"));
            Log(rpOk ? "نقطة الاستعادة: تمت." : $"نقطة الاستعادة: {rpMsg} (التنفيذ يكمل — النسخ الاحتياطي لكل تعديل يعمل دومًا)");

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
            Log($"— انتهى التنفيذ: {applied} تعديلًا و{removed} تطبيقًا." +
                (needRestart > 0 ? " بعض التعديلات تحتاج إعادة تشغيل." : ""));
        }
        catch (Exception ex)
        {
            Log($"✗ خطأ غير متوقع: {ex.Message}");
        }
        finally
        {
            _running = false;
            _after = null;
            dispatcher.Invoke(() => { _step = 4; Build(); });   // إلى خطوة «قياس بعد»
        }
    }

    // ===== خطوة 5: قياس بعد =====
    void BuildAfter(StackPanel content)
    {
        var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = "قياس الأداء — بعد التعديلات",
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
        });
        stack.Children.Add(new TextBlock
        {
            Text = "نفس القياسات الثلاثة تُكرر الآن، ثم تُقارن مع قياس «قبل» لعرض نسبة التحسن. " +
                   "القياسات لحظية وتتأثر بحمل الجهاز — الفروق الصغيرة طبيعية.",
            Style = (Style)Application.Current!.FindResource("TblBody"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
        });

        if (_after is not null)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            foreach (var line in BenchmarkCompare.Rows(_before, _after))
            {
                int row = grid.RowDefinitions.Count;
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var label = new TextBlock
                {
                    Text = line.Label,
                    Style = (Style)Application.Current!.FindResource("TblBody"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 10, 0, 0),
                };
                Grid.SetRow(label, row); Grid.SetColumn(label, 0); grid.Children.Add(label);

                var before = new TextBlock
                {
                    Text = $"قبل: {line.Before}",
                    Style = (Style)Application.Current!.FindResource("TblMicro"),
                    Foreground = Ui.Brush("MutedTextBrush"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 10, 0, 0),
                };
                Grid.SetRow(before, row); Grid.SetColumn(before, 1); grid.Children.Add(before);

                var after = new TextBlock
                {
                    Text = $"بعد: {line.After}",
                    Style = (Style)Application.Current!.FindResource("TblMicro"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 10, 0, 0),
                };
                Grid.SetRow(after, row); Grid.SetColumn(after, 2); grid.Children.Add(after);

                var pct = new TextBlock
                {
                    Text = line.ImprovementPct is null ? "" :
                        (line.ImprovementPct >= 0 ? $"▲ {line.ImprovementPct:N1}%" : $"▼ {Math.Abs(line.ImprovementPct!.Value):N1}%"),
                    FontSize = 12,
                    FontFamily = (FontFamily)Application.Current!.FindResource("FontMedium"),
                    Foreground = line.ImprovementPct >= 0 ? Ui.Brush("SuccessText") : Ui.Brush("DangerText"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(12, 10, 0, 0),
                };
                Grid.SetRow(pct, row); Grid.SetColumn(pct, 3); grid.Children.Add(pct);
            }
            stack.Children.Add(grid);
        }
        else
        {
            var run = Ui.Button(_measuring ? "جارٍ القياس…" : "ابدأ قياس «بعد»", "BtnPrimary");
            run.MinHeight = 38;
            run.IsEnabled = !_measuring;
            run.Margin = new Thickness(0, 14, 0, 0);
            run.Click += (_, _) => _ = MeasureAsync(isAfter: true);
            stack.Children.Add(run);
        }

        card.Child = stack;
        content.Children.Add(card);
    }

    // ===== خطوة 6: الإنهاء =====
    void BuildDone(StackPanel content)
    {
        content.Children.Add(Ui.Banner(false, false, "اكتمل التنفيذ",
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
                   "• البدء من جديد: يعيدك للخطوة 1 بقياس جديد.",
            Style = (Style)Application.Current!.FindResource("TblBody"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0),
        });
        card.Child = stack;
        content.Children.Add(card);

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var owner = Window.GetWindow(this);

        var restart = Ui.Button("إعادة التشغيل الآن", "BtnPrimary");
        restart.MinHeight = 40;
        restart.Click += (_, _) => Ui.OfferRestart(owner, "انتهى معالج Debloat");
        row.Children.Add(restart);

        var bios = Ui.Button("إعادة التشغيل إلى BIOS/UEFI", "BtnSecondary");
        bios.MinHeight = 40;
        bios.Margin = new Thickness(10, 0, 0, 0);
        bios.Click += (_, _) =>
        {
            bool ok = Ui.Confirm("إعادة التشغيل إلى BIOS/UEFI",
                "سيُعاد تشغيل الجهاز ثم يدخل إعدادات اللوحة مباشرة (أمر fw)." + Environment.NewLine +
                "يعمل على الأجهزة الحديثة بإقلاع UEFI فقط. احفظ عملك المفتوح أولًا. متابعة؟",
                "إعادة التشغيل إلى UEFI", "إلغاء", danger: true, owner: owner);
            if (!ok) return;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                Environment.SystemDirectory + @"\shutdown.exe", "/r /fw /t 10")
            { UseShellExecute = false, CreateNoWindow = true });
        };
        row.Children.Add(bios);

        var again = Ui.Button("البدء من جديد", "BtnGhost");
        again.MinHeight = 40;
        again.Margin = new Thickness(10, 0, 0, 0);
        again.Click += (_, _) =>
        {
            _step = 0; _before = null; _after = null;
            _plan = null; _installedApps = null; _preset = DebloatPreset.Standard;
            Build();
        };
        row.Children.Add(again);

        content.Children.Add(row);
    }
}
