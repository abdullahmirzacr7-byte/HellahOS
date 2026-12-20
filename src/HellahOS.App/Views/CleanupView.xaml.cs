using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using HellahOS.Core.Cleanup;

namespace HellahOS.App.Views;

/// <summary>تنظيف النظام: فحص الفئات ومساحاتها، تنظيف فردي أو شامل مع تأكيد وتخطيط الملفات المقفولة.</summary>
public partial class CleanupView : UserControl, Ui.IRefreshable
{
    private readonly CleanupManager _manager = new();
    private readonly StackPanel _statusHost = new();
    private readonly List<Button> _busyButtons = new();
    private bool _busy;

    public CleanupView()
    {
        InitializeComponent();
        _ = BuildAsync();
    }

    public void RefreshView() => _ = BuildAsync();

    // فئات آخر فحص — يُستعملها التنظيف الشامل لبناء رسالة التأكيد دون مسح جديد على خيط الواجهة
    private IReadOnlyList<CleanupCategory> _cats = Array.Empty<CleanupCategory>();

    /// <summary>فحص الفئات (DirSize يمشي على كل الملفات بما فيها سلة المحذوفات) خارج خيط الواجهة —
    /// كان متزامنًا في Build() فتتجمد الصفحة عند فتحها أو بعد كل تنظيف.</summary>
    async Task BuildAsync()
    {
        RootPanel.Children.Clear();
        _statusHost.Children.Clear();
        RootPanel.Children.Add(new TextBlock
        {
            Text = "جارٍ فحص الفئات وحساب المساحات…",
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 24, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        try
        {
            var cats = await Task.Run(() => _manager.Analyze());
            _cats = cats;
            Build(cats);
        }
        catch (Exception ex)
        {
            RootPanel.Children.Clear();
            RootPanel.Children.Add(Ui.Banner(true, false, "تعذّر فحص الفئات", ex.Message, null, null));
        }
    }

    void Build(IReadOnlyList<CleanupCategory> categories)
    {
        RootPanel.Children.Clear();
        _statusHost.Children.Clear();
        _busyButtons.Clear();

        long total = categories.Sum(c => c.SizeBytes);

        var banner = Ui.Banner(false, false,
            "افحص قبل الحذف",
            "الملفات القيد الاستخدام تُتخطى تلقائيًا. لا يُحذف أي ملف شخصي. سلة المحذوفات تُحذف نهائيًا ولا يمكن استرجاعها.",
            null, null);
        banner.Margin = new Thickness(0, 0, 0, 14);
        RootPanel.Children.Add(banner);

        // ===== التنظيف الشامل =====
        var bulk = Ui.Card(new Thickness(0, 0, 0, 14), 16);
        var bulkStack = new StackPanel();

        var header = new StackPanel { Orientation = Orientation.Horizontal };
        header.Children.Add(Ui.IconTile("trash", Ui.Brush("PrimaryBrush"), 42));
        var texts = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
        texts.Children.Add(new TextBlock
        {
            Text = "تنظيف شامل بضغطة زر",
            Style = (Style)Application.Current!.FindResource("TblH2"),
        });
        texts.Children.Add(new TextBlock
        {
            Text = "يجمع كل الفئات في رصيد واحد للتأييد: ملفات مؤقتة + كاش ألعاب + سلة المحذوفات. الملفات المقفولة تُتخطى.",
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 5, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        header.Children.Add(texts);
        bulkStack.Children.Add(header);

        var summary = new TextBlock
        {
            Text = $"{categories.Count} فئات · إجمالي {Ui.FormatSize(total)}",
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Margin = new Thickness(0, 10, 0, 0),
        };
        bulkStack.Children.Add(summary);

        var button = new Button
        {
            Content = "تنظيف الكل الآن",
            Style = (Style)Application.Current!.FindResource("BtnPrimary"),
            MinHeight = 38,
            Margin = new Thickness(0, 12, 0, 0),
        };
        button.Click += (_, _) => _ = BulkClean(button);
        _busyButtons.Add(button);
        bulkStack.Children.Add(button);

        bulk.Child = bulkStack;
        RootPanel.Children.Add(bulk);
        Ui.Attach(RootPanel, _statusHost);

        // ===== الفئات =====
        foreach (var cat in categories)
            RootPanel.Children.Add(BuildCategory(cat));
    }

    Border BuildCategory(CleanupCategory cat)
    {
        bool recycle = cat.Id == "recycle";
        var card = Ui.Card(new Thickness(0, 0, 0, 10), 14);
        var content = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        header.Children.Add(Ui.IconTile(recycle ? "alert" : "trash", recycle ? Ui.Brush("WarningBrush") : Ui.Brush("PrimaryBrush"), 38));
        Grid.SetColumn(header.Children[0], 0);

        var texts = new StackPanel();
        texts.Children.Add(new TextBlock
        {
            Text = cat.Title,
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
            TextWrapping = TextWrapping.Wrap,
        });
        texts.Children.Add(new TextBlock
        {
            Text = cat.Description,
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        Grid.SetColumn(texts, 1);
        header.Children.Add(texts);

        var sizeBg = cat.SizeBytes > 0 ? Ui.Brush("PrimarySoft") : Ui.Brush("FieldBrush");
        var sizeText = cat.SizeBytes > 0 ? Ui.Brush("AccentText") : Ui.Brush("MutedTextBrush");
        var size = Ui.Chip(Ui.FormatSize(cat.SizeBytes), sizeText, sizeBg);
        Grid.SetColumn(size, 2);
        header.Children.Add(size);

        content.Children.Add(header);

        content.Children.Add(new TextBlock
        {
            Text = $"المسار: {cat.Path}",
            Style = (Style)Application.Current!.FindResource("TblMono"),
            Foreground = Ui.Brush("FaintTextBrush"),
            Margin = new Thickness(0, 10, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });

        var clean = new Button
        {
            Content = "تنظيف هذه الفئة",
            Style = (Style)Application.Current!.FindResource(cat.SizeBytes > 0 ? "BtnPrimary" : "BtnSecondary"),
            MinHeight = 36,
            Margin = new Thickness(0, 14, 0, 0),
        };
        clean.Click += (_, _) => _ = RunCleanAsync(cat, clean);
        if (cat.SizeBytes == 0)
        {
            clean.IsEnabled = false;
            clean.ToolTip = "لا توجد ملفات في هذه الفئة.";
        }
        _busyButtons.Add(clean);
        content.Children.Add(clean);

        card.Child = content;
        return card;
    }

    bool ConfirmCleanup(CleanupCategory cat)
    {
        string message = cat.Id == "recycle"
            ? $"سيتم حذف سلة المحذوفات نهائيًا ({Ui.FormatSize(cat.SizeBytes)}).\nهذا لا يمكن استرجاعه. متابعة؟"
            : $"سيتم حذف محتويات «{cat.Title}» ({Ui.FormatSize(cat.SizeBytes)}).\nالملفات القيد الاستخدام ستُتخطى. متابعة؟";

        return Ui.Confirm("تأكيد التنظيف", message, "تنظيف", "إلغاء",
            danger: cat.Id == "recycle", owner: Window.GetWindow(this));
    }

    async Task RunCleanAsync(CleanupCategory cat, Button button)
    {
        if (_busy) return;
        if (!ConfirmCleanup(cat)) return;

        _busy = true;
        var original = button.Content;
        foreach (var b in _busyButtons) b.IsEnabled = false;
        button.Content = Ui.BusyContent("جارٍ التنظيف…"); // المؤشر حيث نقر المستخدم، لا في أعلى الصفحة فقط
        SetStatus(false, "جارٍ التنظيف", $"جارٍ حذف محتويات «{cat.Title}»…");

        try
        {
            var result = await Task.Run(() => _manager.Clean(cat));
            await BuildAsync();
            SetStatus(result.Success, result.Success ? "اكتمل التنظيف" : "تعذّر التنظيف",
                $"{result.Message}\nالمحررة: {Ui.FormatSize(result.FreedBytes)}");
        }
        catch (Exception ex)
        {
            await BuildAsync();
            SetStatus(true, "حدث خطأ أثناء التنظيف", ex.Message);
        }
        finally
        {
            _busy = false;
            // الأزرار تُبنى من جديد مع الصفحة؛ هذا للسلامة فقط
            button.Content = original;
        }
    }

    async Task BulkClean(Button button)
    {
        if (_busy) return;
        var categories = _cats;
        if (categories.Count == 0)
        {
            // أول تحميل لم يكتمل بعد — افحص في الخلفية بدل مسح متزامن على خيط الواجهة
            _busy = true;
            var originalProbe = button.Content;
            button.IsEnabled = false;
            button.Content = Ui.BusyContent("جارٍ الفحص…");
            try { categories = await Task.Run(() => _manager.Analyze()); }
            finally
            {
                button.Content = originalProbe;
                button.IsEnabled = true;
                _busy = false;
            }
        }
        var recycle = categories.FirstOrDefault(c => c.Id == "recycle");
        if (recycle is null) return;

        string message = $"سيتم تنظيف {categories.Count(c => c.Id != "recycle")} فئة، ثم سلة المحذوفات نهائيًا ({Ui.FormatSize(recycle.SizeBytes)}).\n" +
                        "الملفات القيد الاستخدام ستُتخطى. متابعة؟";

        if (!Ui.Confirm("تأكيد التنظيف الشامل", message, "تنظيف الكل", "إلغاء", danger: true, owner: Window.GetWindow(this)))
            return;

        _busy = true;
        var original = button.Content;
        foreach (var b in _busyButtons) b.IsEnabled = false;
        button.Content = Ui.BusyContent("جارٍ التنظيف…");
        SetStatus(false, "جارٍ التنظيف", "يُحذف كل الفئات ثم سلة المحذوفات. قد يستغرق بعض الوقت...");

        try
        {
            var cats = categories;
            var results = await Task.Run(() =>
            {
                var list = new List<CleanupResult>();
                foreach (var cat in cats.Where(c => c.Id != "recycle"))
                    list.Add(_manager.Clean(cat));
                list.Add(_manager.Clean(cats.First(c => c.Id == "recycle")));
                return list;
            });

            await BuildAsync();
            SetStatus(false, "اكتمل التنظيف الشامل",
                $"تم تنظيف {results.Count(r => r.Success)} فئة.\nالمحررة: {Ui.FormatSize(results.Sum(r => r.FreedBytes))}");
        }
        catch (Exception ex)
        {
            await BuildAsync();
            SetStatus(true, "حدث خطأ أثناء التنظيف الشامل", ex.Message);
        }
        finally
        {
            _busy = false;
            button.Content = original;
        }
    }

    void SetStatus(bool ok, string title, string message)
    {
        _statusHost.Children.Clear();
        _statusHost.Children.Add(Ui.Banner(!ok, false, title, message, null, null));
    }
}