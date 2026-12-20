using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using HellahOS.Core.Services;
using HellahOS.Core.SystemInfo;
using System.ServiceProcess;

namespace HellahOS.App.Views;

/// <summary>إدارة خدمات النظام: بحث، مجموعات، حالة، وأزرار آمنة مع حماية الخدمات الأساسية.</summary>
public partial class ServicesView : UserControl, Ui.IRefreshable
{
    private readonly ServicesManager _manager = new();
    private readonly StackPanel _statusHost = new();
    private readonly StackPanel _listHost = new();
    private readonly TextBlock _summary = new();
    private TextBox _searchBox = null!;
    private List<ServiceInfo> _all = new();
    private bool _loading;
    private bool _acting; // أثناء تنفيذ تغيير بدء تشغيل خدمة

    public ServicesView()
    {
        InitializeComponent();
        BuildShell();
        Loaded += async (_, _) => await LoadAsync();
    }

    public void RefreshView() => _ = LoadAsync(true);

    void BuildShell()
    {
        RootPanel.Children.Clear();

        var top = new StackPanel();
                if (!SystemEnvironment.Detect().IsAdmin)
                {
                    var adminBanner = Ui.Banner(true, false,
                        "صلاحيات المسؤول غير مفعّلة",
                        "تغيير بدء تشغيل الخدمات يتطلب صلاحيات المسؤول. شغّل التطبيق كمدير.",
                        null, null);
                    adminBanner.Margin = new Thickness(0, 0, 0, 12);
                    top.Children.Add(adminBanner);
                }

                var protectedBanner = Ui.Banner(false, false,
                    "الخدمات الأساسية محمية",
                    "WinDefend, wscsvc, mpssvc, wuauserv وخدمات النظام الأساسية لا تُعرض كقابلة للتعطيل. راجع التوصية قبل أي تغيير.",
                    null, null);
                protectedBanner.Margin = new Thickness(0, 12, 0, 0);
                top.Children.Add(protectedBanner);
                RootPanel.Children.Add(top);

        var toolbar = Ui.Card(new Thickness(0, 12, 0, 0), 14);
        var stack = new StackPanel();

        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var searchStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        searchStack.Children.Add(new TextBlock
        {
            Text = "بحث في الخدمات",
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Margin = new Thickness(0, 0, 0, 6),
        });
        var search = Ui.Search(out _searchBox, "", OnSearchChanged);
        search.Height = 38;
        searchStack.Children.Add(search);
        Grid.SetColumn(searchStack, 0);
        row.Children.Add(searchStack);

        var refresh = Ui.IconButton("refresh", "تحديث القائمة", () => _ = LoadAsync(true));
        refresh.Margin = new Thickness(12, 0, 0, 0);
        Grid.SetColumn(refresh, 1);
        row.Children.Add(refresh);

        stack.Children.Add(row);

        _summary.FontSize = 11;
        _summary.Foreground = Ui.Brush("FaintTextBrush");
        _summary.Margin = new Thickness(0, 10, 0, 0);
        _summary.TextAlignment = TextAlignment.Right;
        Ui.Attach(stack, _summary);

        toolbar.Child = stack;
        RootPanel.Children.Add(toolbar);
        Ui.Attach(RootPanel, _statusHost);
        Ui.Attach(RootPanel, _listHost);
    }

    void OnSearchChanged(object? sender, TextChangedEventArgs e) => RefreshList();

    async Task LoadAsync(bool force = false)
    {
        if (_loading) return;
        if (!force && _all.Count > 0) return;

        _loading = true;
        _summary.Text = "جارٍ تحميل الخدمات...";
        _listHost.Children.Clear();
        _listHost.Children.Add(new TextBlock
        {
            Text = "جارٍ تحميل الخدمات من Windows...",
            FontSize = 12.5,
            Foreground = Ui.Brush("MutedTextBrush"),
            Margin = new Thickness(2, 12, 0, 12),
        });

        try
        {
            _all = await Task.Run(() => _manager.GetAll());
            RefreshList();
            _summary.Text = $"{_all.Count} خدمة";
        }
        catch (Exception ex)
        {
            _summary.Text = "تعذر تحميل الخدمات";
            _statusHost.Children.Clear();
            _statusHost.Children.Add(Ui.Banner(true, false, "تعذر تحميل الخدمات", ex.Message, null, null));
        }
        finally
        {
            _loading = false;
        }
    }

    void RefreshList()
    {
        _listHost.Children.Clear();
        var filter = _searchBox?.Text ?? "";

        var shown = string.IsNullOrWhiteSpace(filter)
            ? _all
            : _all.Where(s => s.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
                          || s.DisplayName.Contains(filter, StringComparison.OrdinalIgnoreCase)
                          || s.Category.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();

        if (shown.Count == 0)
        {
            _listHost.Children.Add(Ui.EmptyState("search", "لا توجد خدمات",
                "جرّب كلمة أخرى في البحث.",
                "إعادة ضبط", () => { if (_searchBox is not null) _searchBox.Text = ""; }));
            return;
        }

        var groups = shown.GroupBy(s => s.Category)
            .OrderByDescending(g => g.Key == "أساسية — محمية")
            .ThenByDescending(g => g.Count());

        foreach (var group in groups)
        {
            var header = new Grid { Margin = new Thickness(0, 16, 0, 8) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            title.Children.Add(new TextBlock
            {
                Text = group.Key,
                Style = (Style)Application.Current!.FindResource("TblH2"),
            });
            Grid.SetColumn(title, 0);
            header.Children.Add(title);

            var count = new Border
            {
                Background = Ui.Brush("PrimarySoft"),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(9, 3, 9, 3),
                VerticalAlignment = VerticalAlignment.Center,
            };
            count.Child = new TextBlock
            {
                Text = $"{group.Count()}",
                FontSize = 11,
                Foreground = Ui.Brush("AccentText"),
                FontFamily = (FontFamily)Application.Current!.FindResource("FontMedium"),
            };
            Grid.SetColumn(count, 1);
            header.Children.Add(count);

            _listHost.Children.Add(header);

            foreach (var svc in group)
                _listHost.Children.Add(BuildCard(svc));
        }
    }

    Border BuildCard(ServiceInfo svc)
    {
        bool protectedSvc = svc.Category == "أساسية — محمية";
        bool running = string.Equals(svc.Status, "Running", StringComparison.OrdinalIgnoreCase);
        bool disabled = string.Equals(svc.StartType, "Disabled", StringComparison.OrdinalIgnoreCase);

        var statusColor = running ? Ui.Brush("SuccessText") : disabled ? Ui.Brush("DangerText") : Ui.Brush("WarningText");
        var statusBg = running ? Ui.Brush("SuccessSoft") : disabled ? Ui.Brush("DangerSoft") : Ui.Brush("WarningSoft");

        var card = Ui.Card(new Thickness(0, 0, 0, 10), 14);
        var content = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        header.Children.Add(Ui.IconTile("server", protectedSvc ? Ui.Brush("WarningBrush") : running ? Ui.Brush("SuccessBrush") : Ui.Brush("InfoBrush"), 38));
        Grid.SetColumn(header.Children[0], 0);

        var texts = new StackPanel();
        texts.Children.Add(new TextBlock
        {
            Text = svc.DisplayName,
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
            TextWrapping = TextWrapping.Wrap,
        });
        texts.Children.Add(new TextBlock
        {
            Text = $"{svc.Name} · {svc.Category} · {StartTypeAr(svc.StartType)}",
            FontSize = 11,
            Foreground = Ui.Brush("FaintTextBrush"),
            Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        texts.Children.Add(new TextBlock
        {
            Text = $"التوصية: {svc.Recommendation}",
            FontSize = 12,
            Foreground = Ui.Brush("MutedTextBrush"),
            Margin = new Thickness(0, 7, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        Grid.SetColumn(texts, 1);
        header.Children.Add(texts);

        var badges = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        badges.Children.Add(Ui.ChipDot($"{StatusAr(svc.Status)} · {StartTypeAr(svc.StartType)}", statusColor, statusBg, statusColor));
        if (protectedSvc)
        {
            badges.Children.Add(new Border
                        {
                            Background = Ui.Brush("WarningSoft"),
                            CornerRadius = new CornerRadius(999),
                            Padding = new Thickness(9, 3, 9, 3),
                            Margin = new Thickness(8, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            Child = new TextBlock
                            {
                                Text = "محمية",
                                FontSize = 10.5,
                                FontWeight = FontWeights.SemiBold,
                                Foreground = Ui.Brush("WarningText"),
                            },
                        });
        }
        Grid.SetColumn(badges, 2);
        header.Children.Add(badges);

        content.Children.Add(header);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        // قاعدة الأمان 14: الخدمة الأساسية المحمية لا يُعرض تعديلها إطلاقًا — لا تعطيل ولا يدوي/تلقائي
        // (كانت أزرار يدوي/تلقائي متاحة للخدمات المحمية فتغيّرت خدمات أساسية عبرها).
        actions.Children.Add(ActionButton("تعطيل", svc, ServiceStartMode.Disabled,
            protectedSvc || !svc.SafeToDisable,
            protectedSvc ? "خدمة أساسية محمية من Hellah OS (قاعدة الأمان 14). لا تُعدَّل." :
            !svc.SafeToDisable ? "هذه الخدمة ليست مناسبة للمعطّل (قد تؤثر على النظام) — راجع التوصية أعلاه." :
            null));
        actions.Children.Add(ActionButton("يدوي", svc, ServiceStartMode.Manual, protectedSvc,
            protectedSvc ? "خدمة أساسية محمية (قاعدة الأمان 14) — لا يُسمح بتعديل بدء تشغيلها." : null));
        actions.Children.Add(ActionButton("تلقائي", svc, ServiceStartMode.Automatic, protectedSvc,
            protectedSvc ? "خدمة أساسية محمية (قاعدة الأمان 14) — لا يُسمح بتعديل بدء تشغيلها." : null));
        content.Children.Add(actions);

        card.Child = content;
        return card;
    }

    Button ActionButton(string text, ServiceInfo svc, System.ServiceProcess.ServiceStartMode mode, bool disabled, string? tooltip)
    {
        bool isCurrent = string.Equals(mode.ToString(), svc.StartType, StringComparison.OrdinalIgnoreCase);
        bool notAdmin = !SystemEnvironment.Detect().IsAdmin;

        var b = new Button
        {
            Content = text,
            Style = (Style)Application.Current!.FindResource("SmallButton"),
            IsEnabled = !disabled && !isCurrent && !notAdmin,
            Margin = new Thickness(0, 0, 8, 0),
        };

        string reason = disabled
            ? svc.Category == "أساسية — محمية" ? "خدمة أساسية محمية (قاعدة الأمان 14)." : "هذه الخدمة ليست مناسبة للمعطّل."
            : isCurrent ? "هذا هو بدء التشغيل الحالي."
            : "تحتاج صلاحيات المسؤول.";
        b.ToolTip = tooltip ?? reason;

        b.Click += async (_, _) =>
        {
            if (b.IsEnabled != true) return;
            if (_acting) return; // لا يُنفَّذ تغييران على الخدمات في نفس الوقت
            string target = mode switch
            {
                System.ServiceProcess.ServiceStartMode.Disabled => "معطّل",
                System.ServiceProcess.ServiceStartMode.Manual => "يدوي",
                _ => "تلقائي",
            };

            bool confirmed = Ui.Confirm(
                "تأكيد تغيير خدمة",
                $"تغيير بدء تشغيل «{svc.DisplayName}» إلى {target}؟\n\n{svc.Recommendation}\n\nمتابعة؟",
                "تغيير", "إلغاء", danger: mode == System.ServiceProcess.ServiceStartMode.Disabled,
                owner: Window.GetWindow(this));
            if (!confirmed) return;

            _acting = true;
            var originalContent = b.Content;
            b.IsEnabled = false;
            b.Content = Ui.BusyContent("جارٍ التغيير…"); // دائرة متحركة: عمل جارٍ لا شاشة مجمّدة
            _statusHost.Children.Clear();
            _statusHost.Children.Add(Ui.Banner(false, false, "جارٍ التغيير",
                $"يُغيَّر بدء تشغيل «{svc.DisplayName}» إلى {target} — قد يستغرق ذلك حتى دقيقة.", null, null));

            try
            {
                var (ok, message) = await Task.Run(() => _manager.SetStartType(svc.Name, mode));
                Ui.Info(ok ? "تم" : "تنبيه", message, Window.GetWindow(this));
                _all = new List<ServiceInfo>();
                await LoadAsync(true);
            }
            catch (Exception ex)
            {
                Ui.Info("حدث خطأ أثناء التغيير", ex.Message, Window.GetWindow(this));
            }
            finally
            {
                _acting = false;
                // الزر يُعاد بناؤه مع تحديث القائمة عادة؛ هذا للسلامة فقط
                b.Content = originalContent;
                b.IsEnabled = true;
            }
        };

        return b;
    }

    static string StatusAr(string status) => status.ToLowerInvariant() switch
    {
        "running" => "يعمل",
        "stopped" => "متوقف",
        "startpending" => "جارٍ البدء",
        "stoppending" => "جارٍ الإيقاف",
        "pausepending" => "موقوف مؤقتًا",
        "continuepending" => "جارٍ الإكمال",
        _ => status,
    };

    static string StartTypeAr(string type) => type.ToLowerInvariant() switch
    {
        "auto" or "automatic" => "تلقائي",
        "automaticdelayed" => "تلقائي مؤجل",
        "manual" => "يدوي",
        "disabled" => "معطّل",
        _ => type,
    };
}