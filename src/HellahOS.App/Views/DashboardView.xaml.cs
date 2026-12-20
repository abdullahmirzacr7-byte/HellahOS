using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Threading.Tasks;
using HellahOS.Core.Engine;
using HellahOS.Core.Logging;
using HellahOS.Core.Models;
using HellahOS.Core.SystemInfo;
using HellahOS.Core.Tweaks;

namespace HellahOS.App.Views;

/// <summary>لوحة التحكم: بيانات حقيقية للجهاز، إحصاءات لحظية، سجل عمليات، وتطبيق شامل.</summary>
public partial class DashboardView : UserControl, Ui.IRefreshable
{
    private readonly IReadOnlyList<TweakDefinition> _tweaks = BuiltInTweaks.Everything();
    private readonly TweakEngine _engine = new();
    private readonly StackPanel _statusHost = new();
    private readonly List<Button> _levelButtons = new();
    private bool _busy;

    public DashboardView()
    {
        InitializeComponent();
        _ = BuildAsync();
    }

    public void RefreshView() => _ = BuildAsync();

    /// <summary>القراءات الثقيلة (WMI وسجل Windows وسجل العمليات) تُجمع خارج واجهة المستخدم ثم تُرسم.</summary>
    sealed record Snapshot(SystemEnvironment Env, int Cpu, long RamAvail, string Gpu, int Applied,
        List<LogEntry> Logs, string Plan);

    async Task BuildAsync()
    {
        RootPanel.Children.Clear();
        RootPanel.Children.Add(new TextBlock
        {
            Text = "جارٍ قراءة حالة الجهاز…",
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 24, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        });

        var tweaks = _tweaks;
        var engine = _engine;
        var snap = await Task.Run(() =>
        {
            var env = SystemEnvironment.Detect();
            var (cpu, ram) = ReadLiveStats();
            var gpu = ReadGpuName();
            int applied = tweaks.Count(t => engine.Inspect(t) == TweakState.Applied);
            var logs = new OperationLogger().ReadAll(30).OrderByDescending(e => e.Timestamp).ToList();
            return new Snapshot(env, cpu, ram, gpu, applied, logs, ReadActivePowerPlan());
        });
        Build(snap);
    }

    void Build(Snapshot snap)
    {
        RootPanel.Children.Clear();
        _statusHost.Children.Clear();
        _levelButtons.Clear();

        var env = snap.Env;
        var cpuLoad = snap.Cpu;
        var ramAvailable = snap.RamAvail;
        var drive = new DriveInfo("C");
        var gpu = snap.Gpu;
        int applied = snap.Applied;
        var logs = snap.Logs;

        if (!env.IsAdmin)
        {
            RootPanel.Children.Add(Ui.Banner(true, false,
                "صلاحيات المسؤول غير مفعّلة",
                "بعض التعديلات التي تكتب في HKLM ستظهر «غير مدعومة». شغّل التطبيق كمسؤول لتفعيلها.",
                null, null));
            ((Border)RootPanel.Children[0]).Margin = new Thickness(0, 0, 0, 14);
        }

        // ===== بطاقات الإحصاء: أربع قياسات حقيقية =====
        long ramTotal = env.TotalRamMb;
        long ramUsed = Math.Max(0, ramTotal - ramAvailable);
        long diskTotal = drive.TotalSize;
        long diskFree = drive.TotalFreeSpace;
        long diskUsed = Math.Max(0, diskTotal - diskFree);

        var stats = new Grid();
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        AddStat(stats, 0, 0, Ui.StatCard(
            "المعالج",
            $"{cpuLoad}%",
            $"استهلاك لحظي · {ramTotal / 1024:N0} GB ذاكرة",
            Ui.Brush("PrimaryBrush"), "cpu", Math.Clamp(cpuLoad, 0, 100)));

        AddStat(stats, 0, 1, Ui.StatCard(
            "الذاكرة",
            $"{ramAvailable / 1024:N1} GB متاحة",
            $"من {ramTotal / 1024:N0} GB · {ramUsed / 1024:N0} GB مستخدمة",
            Ui.Brush("SecondaryBrush"), "memory",
            ramTotal > 0 ? Math.Clamp(ramUsed * 100.0 / ramTotal, 0, 100) : 0));

        AddStat(stats, 1, 0, Ui.StatCard(
            "التخزين C:",
            $"{diskFree / 1024.0 / 1024 / 1024:N1} GB متاح",
            $"من {diskTotal / 1024.0 / 1024 / 1024:N1} GB · {diskUsed / 1024.0 / 1024 / 1024:N1} GB مستخدم",
            Ui.Brush("InfoBrush"), "disk",
            diskTotal > 0 ? Math.Clamp(diskUsed * 100.0 / diskTotal, 0, 100) : 0));

        AddStat(stats, 1, 1, Ui.StatCard(
            "التعديلات المطبقة",
            $"{applied} / {_tweaks.Count}",
            "تعديلًا مطبقًا حاليًا من المكتبة",
            Ui.Brush("SuccessBrush"), "check",
            _tweaks.Count > 0 ? applied * 100.0 / _tweaks.Count : 0));

        RootPanel.Children.Add(stats);

        // ===== بيانات الجهاز =====
        var device = Ui.Card(new Thickness(0, 16, 0, 0));
        var deviceStack = new StackPanel();
        deviceStack.Children.Add(Ui.SectionTitle(
            "بيانات الجهاز",
            "قراءة مباشرة من النظام — تُحدَّث عند فتح الصفحة أو الضغط على تحديث."));

        string? processor = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER");
        if (string.IsNullOrWhiteSpace(processor)) processor = "غير معروف";

        string power = snap.Plan.Replace("\r", " ").Replace("\n", " ");

        deviceStack.Children.Add(Ui.InfoGrid(new (string, string)[]
        {
            ("Windows", $"{env.WindowsVersion} · Build {env.Build}"),
            ("البنية", env.Architecture),
            ("المعالج", processor),
            ("كرت الشاشة", gpu),
            ("الذاكرة", $"{ramTotal:N0} MB · متاح الآن {ramAvailable:N0} MB"),
            ("التخزين C:", $"{diskFree / 1024.0 / 1024 / 1024:N1} GB من {diskTotal / 1024.0 / 1024 / 1024:N1} GB"),
            ("خطة الطاقة", power.Length > 180 ? power[..180] + "…" : power),
            ("صلاحيات المسؤول", env.IsAdmin ? "مفعّلة — صلاحيات كاملة" : "غير مفعّلة — بعض التعديلات معطلة"),
            ("التعديلات المطبقة", $"{applied} من {_tweaks.Count}"),
            ("سجل العمليات", $"{logs.Count} عملية في آخر 30 يومًا"),
            ("آخر عملية", logs.Count == 0 ? "لا توجد عمليات" : $"{logs[0].TweakName} · {Ui.FormatTime(logs[0].Timestamp)}"),
            ("النسخة", "v0.2 · .NET 8"),
        }));

        device.Child = deviceStack;
        RootPanel.Children.Add(device);

        // ===== آخر العمليات =====
        var recent = Ui.Card(new Thickness(0, 16, 0, 0));
        var recentStack = new StackPanel();
        recentStack.Children.Add(Ui.SectionTitle(
            "آخر العمليات",
            logs.Count == 0
                ? "ستظهر أول تعديل هنا بعد تطبيقه أو التراجع عنه."
                : $"آخر 5 عمليات من {logs.Count} مسجّلة في آخر 30 يومًا."));

        if (logs.Count == 0)
        {
            recentStack.Children.Add(Ui.EmptyState("clock", "لا توجد عمليات بعد",
                "طبق تعديلًا أو تراجع عنه ليظهر هنا مع القيمة الأصلية والنتيجة."));
        }
        else
        {
            foreach (var entry in logs.Take(5))
            {
                bool failed = string.Equals(entry.Status, "Failed", StringComparison.OrdinalIgnoreCase);
                var logRow = new Grid { Margin = new Thickness(0, 9, 0, 9) };
                logRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
                logRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                logRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });

                logRow.Children.Add(new Ellipse
                {
                    Width = 7,
                    Height = 7,
                    Fill = failed ? Ui.Brush("DangerBrush") : Ui.Brush("SuccessBrush"),
                    VerticalAlignment = VerticalAlignment.Center,
                });

                var texts = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
                texts.Children.Add(new TextBlock
                {
                    Text = entry.TweakName,
                    Style = (Style)Application.Current!.FindResource("TblBody"),
                    TextWrapping = TextWrapping.Wrap,
                });
                texts.Children.Add(new TextBlock
                {
                    Text = $"{entry.Action} · {(failed ? "فشل" : "تم")}",
                    FontSize = 10.5,
                    Foreground = Ui.Brush("FaintTextBrush"),
                    Margin = new Thickness(0, 2, 0, 0),
                });
                Grid.SetColumn(texts, 1);
                                logRow.Children.Add(texts);

                var time = new TextBlock
                {
                    Text = Ui.FormatTime(entry.Timestamp),
                    FontSize = 10.5,
                    Foreground = Ui.Brush("FaintTextBrush"),
                    TextAlignment = TextAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                Grid.SetColumn(time, 2);
                                logRow.Children.Add(time);

                recentStack.Children.Add(logRow);
                if (!ReferenceEquals(entry, logs.Take(5).Last()))
                    recentStack.Children.Add(new Border { Height = 1, Background = Ui.Brush("BorderBrush"), Margin = new Thickness(0, 0, 0, 9) });
            }
        }

        recent.Child = recentStack;
        RootPanel.Children.Add(recent);

        // ===== التطبيق الشامل =====
        var bulk = Ui.Card(new Thickness(0, 16, 0, 4));
        var bulkStack = new StackPanel();
        bulkStack.Children.Add(Ui.SectionTitle(
            "تطبيق شامل بضغطة زر",
            "اختر مستوى التطبيق — يطبق التعديلات المناسبة له فقط. كل تعديل يُحفظ أصله ويمكن التراجع عنه."));
        Ui.Attach(bulkStack, _statusHost);

        var row = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        AddLevelButton(row, "بسيط", "آمن فقط", SafetyLevel.Safe, "يُطبّق آمن فقط");
        AddLevelButton(row, "متوسط", "آمن + متوسط", SafetyLevel.Moderate, "يُطبّق آمن ومتوسط");
        AddLevelButton(row, "احترافي", "شامل المتقدمة", SafetyLevel.Advanced, "يُطبّق الكل مع تحذير");

        bulkStack.Children.Add(row);
        bulk.Child = bulkStack;
        RootPanel.Children.Add(bulk);
    }

    void AddStat(Grid grid, int row, int column, FrameworkElement element)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        element.Margin = new Thickness(10);
        grid.Children.Add(element);
    }

    void AddLevelButton(WrapPanel row, string name, string desc, SafetyLevel level, string scope)
    {
        int count = _tweaks.Count(t => t.Safety <= level);

        var btn = new Button
        {
            Style = (Style)Application.Current!.FindResource("BtnSecondary"),
            MinWidth = 210,
            Padding = new Thickness(14, 11, 14, 11),
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        var panel = new StackPanel();
        var top = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        top.Children.Add(new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = level == SafetyLevel.Safe ? Ui.Brush("SuccessBrush")
                 : level == SafetyLevel.Moderate ? Ui.Brush("WarningBrush") : Ui.Brush("DangerBrush"),
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
        });
        top.Children.Add(new TextBlock
        {
            Text = name,
            FontSize = 13,
            FontFamily = (FontFamily)Application.Current!.FindResource("FontMedium"),
            FontWeight = FontWeights.SemiBold,
            Foreground = Ui.Brush("TextBrush"),
            VerticalAlignment = VerticalAlignment.Center,
        });
        panel.Children.Add(top);
        panel.Children.Add(new TextBlock
        {
            Text = $"{desc} · {count} تعديلًا",
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Margin = new Thickness(0, 5, 0, 0),
        });
        btn.Content = panel;

        btn.Click += async (_, _) =>
        {
            if (_busy) return;
            var owner = Window.GetWindow(this);
            bool confirmed = Ui.Confirm(
                $"تطبيق مستوى «{name}»",
                $"سيتم تطبيق {scope} على {count} تعديلًا عبر كل الأقسام.\n" +
                "كل تعديل يُحفظ أصله قبل التغيير ويمكن التراجع عنه من قسم النسخ الاحتياطي.\n\nمتابعة؟",
                "تطبيق", "إلغاء", danger: level == SafetyLevel.Advanced, owner: owner);
            if (!confirmed) return;

            _busy = true;
            var originalContent = btn.Content;
            foreach (var b in _levelButtons) b.IsEnabled = false;
            btn.Content = Ui.BusyContent("جارٍ التطبيق…");
            SetStatus(false, "جارٍ التنفيذ", "يُقرأ كل تعديل ويُحفظ أصله قبل التغيير. قد يستغرق الأمر بعض الوقت.");

            try
            {
                var result = await Task.Run(() => _engine.ApplyBatch(_tweaks, level));
                try { RefreshView(); }
                catch (Exception rex) { SetStatus(true, "تعذّر تحديث العرض", rex.Message); }
                SetStatus(result.Failed > 0, result.Failed > 0 ? "انتهى التطبيق بتحذير" : "اكتمل التطبيق", result.Summary);
                if (result.Applied > 0 && _tweaks.Any(t => t.RequiresRestart))
                    Ui.OfferRestart(Window.GetWindow(this), "التطبيق الجماعي");
            }
            catch (Exception ex)
            {
                try { RefreshView(); }
                catch { /* لا يُسقط الخطأ التطبيق كله */ }
                SetStatus(true, "حدث خطأ أثناء التطبيق", ex.Message);
            }
            finally
            {
                _busy = false;
                foreach (var b in _levelButtons) b.IsEnabled = true;
                // الزر يُعاد بناؤه مع الصفحة عادة؛ هذا للسلامة فقط
                btn.Content = originalContent;
            }
        };

        _levelButtons.Add(btn);
        row.Children.Add(btn);
    }

    void SetStatus(bool warning, string title, string message)
    {
        _statusHost.Children.Clear();
        _statusHost.Children.Add(Ui.Banner(warning, false, title, message, null, null));
    }

    static (int Cpu, long RamAvail) ReadLiveStats()
    {
        int cpu = 0;
        long ram = 0;
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher("SELECT LoadPercentage FROM Win32_Processor");
            foreach (var mo in searcher.Get())
            {
                cpu = Convert.ToInt32(mo["LoadPercentage"] ?? 0);
                break;
            }
        }
        catch { }

        try { ram = Microsoft.VisualBasic.Devices.ComputerInfoFallback.AvailablePhysicalMemoryMb(); }
        catch { }

        return (cpu, ram);
    }

    static string ReadActivePowerPlan()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("powercfg", "/getactivescheme")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
            };
            using var p = System.Diagnostics.Process.Start(psi);
            var output = p?.StandardOutput.ReadToEnd().Trim() ?? "";
            var lines = output.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            return lines.LastOrDefault() ?? "غير معروفة";
        }
        catch { return "غير معروفة"; }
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