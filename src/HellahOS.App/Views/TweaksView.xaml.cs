using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using HellahOS.Core.Engine;
using HellahOS.Core.Models;
using HellahOS.Core.Tweaks;

namespace HellahOS.App.Views;

/// <summary>صفحة التعديلات: بطاقة لكل تعديل مع بحث، فلتر مستوى الأمان، تفاصيل، وتطبيق/تراجع.</summary>
public partial class TweaksView : UserControl, Ui.IRefreshable
{
    private enum TweakFilter { All, Applied, Safe, Moderate, Advanced }

    private static readonly TweakEngine Engine = new();

    private readonly TweakCategory _category;
    private readonly List<TweakDefinition> _categoryTweaks;

    private readonly StackPanel _statusHost = new();
    private readonly StackPanel _listHost = new();
    private readonly TextBlock _summary = new();
    private readonly Dictionary<TweakFilter, Button> _filterButtons = new();
    private readonly Dictionary<string, Button> _scopeButtons = new();

    private TextBox _searchBox = null!;
    private string _searchText = "";
    private TweakFilter _filter = TweakFilter.All;
    private bool _busy;

    // حالات التعديلات تُقرأ مرة واحدة خارج الواجهة (Task.Run) ثم تُستعمل للعرض والفلترة
    private readonly Dictionary<string, TweakState> _states = new();
    private bool _statesLoaded;

    public TweaksView(TweakCategory category)
    {
        InitializeComponent();
        _category = category;
        _categoryTweaks = BuiltInTweaks.Everything().Where(t => t.Category == category).ToList();
        Refresh();
    }

    public void RefreshView() => Refresh();

    string Query => _searchText;

    // ===== البناء =====
    void Build()
    {
        RootPanel.Children.Clear();
        _statusHost.Children.Clear();
        _filterButtons.Clear();
        _scopeButtons.Clear();

        RootPanel.Children.Add(Ui.SectionTitle(
            CategoryTitle(_category),
            "استخدم البحث أو فلتر مستوى الأمان. اقرأ التفاصيل قبل التطبيق."));

        var toolbar = Ui.Card(new Thickness(0, 0, 12, 0), 14);
        var stack = new StackPanel();

        // ===== الصف الأول: بحث + نطاق + تطبيق الكل =====
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var searchStack = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        searchStack.Children.Add(new TextBlock
        {
            Text = "بحث في التعديلات",
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Margin = new Thickness(0, 0, 0, 6),
        });
        var search = Ui.Search(out _searchBox, _searchText, OnSearchChanged);
        search.Height = 38;
        searchStack.Children.Add(search);
        Grid.SetColumn(searchStack, 0);
        row.Children.Add(searchStack);

        var scopeStack = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0, 0, 0) };
        scopeStack.Children.Add(new TextBlock
        {
            Text = "نطاق التطبيق",
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Margin = new Thickness(0, 0, 0, 6),
        });
        var scopeRow = new StackPanel { Orientation = Orientation.Horizontal };
        AddScopeButton(scopeRow, "آمنة فقط", "safe");
        AddScopeButton(scopeRow, "حتى المتوسطة", "moderate");
        AddScopeButton(scopeRow, "الكل", "all");
        scopeStack.Children.Add(scopeRow);
        Grid.SetColumn(scopeStack, 1);
        row.Children.Add(scopeStack);

        var applyStack = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0, 0, 0) };
        var applyAll = Ui.Button("تطبيق الكل", "BtnPrimary");
        applyAll.Click += ApplyAll_Click;
        applyAll.MinHeight = 38;
        applyAll.ToolTip = "يُطبّق تعديلات هذا القسم ضمن النطاق المختار بعد تأكيد.";
        applyStack.Children.Add(applyAll);
        Grid.SetColumn(applyStack, 2);
        row.Children.Add(applyStack);

        stack.Children.Add(row);

        // ===== الصف الثاني: فلاتر المستوى =====
        var filterRow = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        int safe = _categoryTweaks.Count(t => t.Safety == SafetyLevel.Safe);
        int moderate = _categoryTweaks.Count(t => t.Safety == SafetyLevel.Moderate);
        int advanced = _categoryTweaks.Count(t => t.Safety == SafetyLevel.Advanced);

        AddFilterButton(filterRow, $"الكل ({_categoryTweaks.Count})", TweakFilter.All);
        AddFilterButton(filterRow, $"مفعّلة ({_categoryTweaks.Count(IsApplied)})", TweakFilter.Applied);
        AddFilterButton(filterRow, $"آمن ({safe})", TweakFilter.Safe);
        AddFilterButton(filterRow, $"متوسط ({moderate})", TweakFilter.Moderate);
        AddFilterButton(filterRow, $"متقدم ({advanced})", TweakFilter.Advanced);
        stack.Children.Add(filterRow);

        _summary.FontSize = 11;
        _summary.Foreground = Ui.Brush("FaintTextBrush");
        _summary.Margin = new Thickness(0, 10, 0, 0);
        _summary.TextAlignment = TextAlignment.Right;
        Ui.Attach(stack, _summary);

        toolbar.Child = stack;
        RootPanel.Children.Add(toolbar);
        Ui.Attach(RootPanel, _statusHost);
        Ui.Attach(RootPanel, _listHost);

        ApplyList();
    }

    // ===== تحميل الحالات خارج الواجهة =====
    void Refresh()
    {
        _statesLoaded = false;
        Build();
        _ = LoadStatesAsync();
    }

    async Task LoadStatesAsync()
    {
        var tweaks = _categoryTweaks.ToList();
        try
        {
            var snapshot = await Task.Run(() => tweaks.Select(t => (t.Id, State: Engine.Inspect(t))).ToList());
            foreach (var (id, state) in snapshot) _states[id] = state;
            _statesLoaded = true;
            Build();
        }
        catch (Exception ex)
        {
            // استثناء غير ملقوط هنا كان يُبتلع بصمت (_ = ) وتعلّق الصفحة على «جارٍ التحميل…» للأبد.
            SetStatus(true, "تعذّرت قراءة حالة التعديلات", ex.Message);
        }
    }

    bool IsApplied(TweakDefinition t) =>
        _states.TryGetValue(t.Id, out var s) && s is TweakState.Applied or TweakState.RequiresRestart or TweakState.PartiallyApplied;

    void AddFilterButton(WrapPanel row, string text, TweakFilter filter)
    {
        var b = new Button
        {
            Content = text,
            Style = (Style)Application.Current!.FindResource("SmallButton"),
            Tag = filter,
            Margin = new Thickness(0, 0, 8, 8),
        };
        b.Click += (_, _) => SetFilter(filter);
        _filterButtons[filter] = b;
        row.Children.Add(b);
    }

    void AddScopeButton(StackPanel row, string text, string key)
    {
        var b = new Button
        {
            Content = text,
            Style = (Style)Application.Current!.FindResource("SmallButton"),
            Margin = new Thickness(0, 0, 8, 0),
        };
        b.Click += (_, _) => SetScope(key);
        _scopeButtons[key] = b;
        row.Children.Add(b);
    }

    void SetFilter(TweakFilter filter)
    {
        _filter = filter;
        UpdateFilterButtons();
        ApplyList();
    }

    void SetScope(string key)
        {
            _scope = key;
            UpdateScopeButtons();
        }

    private string _scope = "safe";

    void UpdateFilterButtons()
    {
        foreach (var kv in _filterButtons)
        {
            bool active = kv.Key == _filter;
            kv.Value.Background = active ? Ui.Brush("PrimarySoft") : Ui.Brush("FieldBrush");
            kv.Value.BorderBrush = active ? Ui.Brush("PrimaryBrush") : Ui.Brush("BorderStrong");
            kv.Value.Foreground = active ? Ui.Brush("AccentText") : Ui.Brush("TextBrush");
        }
    }

    void UpdateScopeButtons()
    {
        foreach (var kv in _scopeButtons)
        {
            bool active = kv.Key == _scope;
            kv.Value.Background = active ? Ui.Brush("PrimarySoft") : Ui.Brush("FieldBrush");
            kv.Value.BorderBrush = active ? Ui.Brush("PrimaryBrush") : Ui.Brush("BorderStrong");
            kv.Value.Foreground = active ? Ui.Brush("AccentText") : Ui.Brush("TextBrush");
        }
    }

    void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        _searchText = (sender as TextBox)?.Text ?? "";
        ApplyList();
    }

    void ApplyList()
    {
        _listHost.Children.Clear();

        if (!_statesLoaded)
        {
            _listHost.Children.Add(new TextBlock
            {
                Text = "جارٍ قراءة حالة التعديلات…",
                Style = (Style)Application.Current!.FindResource("TblMuted"),
                Margin = new Thickness(0, 18, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
            });
            _summary.Text = "جارٍ التحميل…";
            return;
        }

        var query = _searchText.Trim();
        var items = _categoryTweaks
            .Where(t => _filter switch
            {
                TweakFilter.All => true,
                TweakFilter.Applied => IsApplied(t),
                TweakFilter.Safe => t.Safety == SafetyLevel.Safe,
                TweakFilter.Moderate => t.Safety == SafetyLevel.Moderate,
                _ => t.Safety == SafetyLevel.Advanced,
            })
            .Where(t => query.Length == 0
                        || t.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                        || t.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.Safety)
            .ThenBy(t => t.Name, StringComparer.Ordinal)
            .ToList();

        if (items.Count == 0)
        {
            _listHost.Children.Add(Ui.EmptyState("search", "لا توجد نتائج",
                "جرّب كلمة أخرى أو أعد ضبط البحث والفلتر.",
                "إعادة ضبط", ResetFilters));
        }
        else
        {
            foreach (var tweak in items)
                _listHost.Children.Add(BuildCard(tweak));
        }

        int applied = _categoryTweaks.Count(IsApplied);

        _summary.Text = $"يعرض {items.Count} من {_categoryTweaks.Count} تعديلًا · {applied} مطبقًا";
    }

    void ResetFilters()
    {
        _searchText = "";
        _searchBox.Text = "";
        _filter = TweakFilter.All;
        UpdateFilterButtons();
        ApplyList();
    }

    // ===== البطاقة =====
    Border BuildCard(TweakDefinition tweak)
    {
        var state = _states.TryGetValue(tweak.Id, out var cached) ? cached : TweakState.NotApplied;
        bool applied = state is TweakState.Applied or TweakState.RequiresRestart or TweakState.PartiallyApplied;
        bool unsupported = state == TweakState.Unsupported;
        bool blockedAdmin = unsupported && tweak.RequiresAdmin && !Engine.Environment.IsAdmin;

        var accent = tweak.Category switch
        {
            TweakCategory.Gaming or TweakCategory.Privacy => Ui.Brush("SecondaryBrush"),
            _ => Ui.Brush("PrimaryBrush"),
        };
        string icon = tweak.Category switch
        {
            TweakCategory.Gaming => "gamepad",
            TweakCategory.Privacy => "shield",
            TweakCategory.Customization => "layout",
            _ => "activity",
        };

        var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
        var content = new StackPanel();

        // ===== العنوان + الوصف + شارة الأمان =====
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        header.Children.Add(Ui.IconTile(icon, accent, 40));
        Grid.SetColumn(header.Children[0], 0);

        var texts = new StackPanel();
        texts.Children.Add(new TextBlock
        {
            Text = tweak.Name,
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
            TextWrapping = TextWrapping.Wrap,
        });
        texts.Children.Add(new TextBlock
        {
            Text = tweak.Description,
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            Margin = new Thickness(0, 5, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        Grid.SetColumn(texts, 1);
        header.Children.Add(texts);

        var safety = Ui.SafetyChip(tweak.Safety);
        Grid.SetColumn(safety, 2);
        safety.Margin = new Thickness(12, 0, 0, 0);
        header.Children.Add(safety);

        content.Children.Add(header);

        // ===== المواصفات =====
        var meta = new Border
        {
            Background = Ui.Brush("FieldBrush"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(11, 10, 11, 10),
            Margin = new Thickness(0, 12, 0, 0),
        };
        var metaStack = new StackPanel();
        metaStack.Children.Add(new TextBlock
        {
            Text = $"الافتراضي: {tweak.DefaultValue}    •    المقترح: {tweak.RecommendedValue}",
            Style = (Style)Application.Current!.FindResource("TblMono"),
            TextWrapping = TextWrapping.Wrap,
        });
        metaStack.Children.Add(new TextBlock
        {
            Text = $"{(tweak.RequiresAdmin ? "يتطلب صلاحيات مسؤول" : "بلا صلاحيات")}    •    " +
                   $"{(tweak.RequiresRestart ? "يحتاج إعادة تشغيل" : "بلا إعادة تشغيل")}    •    " +
                   $"قابل للتراجع: {(tweak.IsRevertible ? "نعم" : "لا")}",
            FontSize = 11,
            Foreground = Ui.Brush("MutedTextBrush"),
            Margin = new Thickness(0, 5, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });
        meta.Child = metaStack;
        content.Children.Add(meta);

        // ===== التذييل: الحالة + تفاصيل + الفعل =====
        var footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var status = Ui.StatusChip(state);
        Grid.SetColumn(status, 0);
        footer.Children.Add(status);

        var detailsBtn = Ui.Button("التفاصيل", "BtnGhost");
        detailsBtn.MinHeight = 32;
        detailsBtn.Margin = new Thickness(0, 0, 10, 0);
        Grid.SetColumn(detailsBtn, 1);
        footer.Children.Add(detailsBtn);

        var action = new Button
        {
            Content = unsupported ? "غير متاح" : applied ? "تراجع" : state == TweakState.Failed ? "إعادة المحاولة" : "تطبيق",
            Style = (Style)Application.Current!.FindResource(applied ? "BtnSecondary" : "BtnPrimary"),
            MinWidth = 112,
            MinHeight = 34,
            Padding = new Thickness(14, 8, 14, 8),
        };

        if (unsupported)
        {
            action.IsEnabled = false;
            action.ToolTip = blockedAdmin
                ? "شغّل التطبيق كمسؤول لتفعيل هذا التعديل."
                : "التعديل غير مدعوم على هذا النظام.";
        }

        action.Click += async (_, _) => await ApplyOrRevertAsync(tweak, state, action);
        Grid.SetColumn(action, 2);
        footer.Children.Add(action);

        content.Children.Add(footer);

        // ===== التفاصيل الموسّعة =====
        var details = new Border
        {
            Background = Ui.Brush("CardAltBrush"),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12, 11, 12, 11),
            Margin = new Thickness(0, 10, 0, 0),
            Visibility = Visibility.Collapsed,
        };
        var d = new StackPanel();
        d.Children.Add(new TextBlock
        {
            Text = Ui.SafetyNote(tweak.Safety),
            Style = (Style)Application.Current!.FindResource("TblMuted"),
        });
        d.Children.Add(new TextBlock
        {
            Text = $"الحالة الحالية: {StateText(state)}    •    " +
                   $"التراجع: {(tweak.IsRevertible ? "مدعوم" : "غير مدعوم")}    •    " +
                   $"إعادة تشغيل: {(tweak.RequiresRestart ? "مطلوبة" : "غير مطلوبة")}    •    " +
                   $"صلاحيات: {(tweak.RequiresAdmin ? "مسؤول" : "غير مطلوبة")}",
            FontSize = 11,
            Foreground = Ui.Brush("MutedTextBrush"),
            Margin = new Thickness(0, 7, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        });

        if (tweak is RegistryTweak rt)
        {
            d.Children.Add(new TextBlock
            {
                Text = $"المفتاح: {(rt.RootKey is null ? "—" : rt.RootKey.Name)}\\{rt.KeyPath}",
                FontFamily = new FontFamily("Consolas"),
                FontSize = 10.5,
                Foreground = Ui.Brush("MutedTextBrush"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0),
            });
            d.Children.Add(new TextBlock
            {
                Text = $"القيمة: {rt.ValueName} — {rt.ValueKind?.ToString() ?? "—"}",
                FontFamily = new FontFamily("Consolas"),
                FontSize = 10.5,
                Foreground = Ui.Brush("MutedTextBrush"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0),
            });
        }

        details.Child = d;

        bool expanded = false;
        detailsBtn.Click += (_, _) =>
        {
            expanded = !expanded;
            details.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            detailsBtn.Content = expanded ? "إخفاء التفاصيل" : "التفاصيل";
        };

        content.Children.Add(details);
        card.Child = content;
        return card;
    }

    async Task ApplyOrRevertAsync(TweakDefinition tweak, TweakState currentState, Button button)
    {
        button.IsEnabled = false;
        var original = button.Content;
        button.Content = Ui.BusyContent("جارٍ التنفيذ…");
        bool reverting = currentState is TweakState.Applied or TweakState.RequiresRestart or TweakState.PartiallyApplied;
        SetStatus(false, "جارٍ التنفيذ",
            reverting ? "يُستعاد الإعداد السابق المحفوظ..."
            : tweak.Safety == SafetyLevel.Advanced
                ? "يُنشأ أولًا نقطة استعادة للنظام، وقد يستغرق ذلك حتى دقيقة. لا تُغلق التطبيق."
                : "يُطبّق التعديل بعد حفظ القيمة الأصلية...");

        try
        {
            var result = await Task.Run(() => reverting ? Engine.Revert(tweak) : Engine.Apply(tweak));
            SafeRefresh();
            bool bad = result.State is TweakState.Failed or TweakState.PartiallyApplied;
            SetStatus(bad, bad ? "تعذّر التنفيذ" : "اكتمل التنفيذ", result.Message);
            if (!bad && result.State == TweakState.RequiresRestart)
                Ui.OfferRestart(Window.GetWindow(this), tweak.Name);
        }
        catch (Exception ex)
        {
            SafeRefresh();
            SetStatus(true, "حدث خطأ أثناء التنفيذ", ex.Message);
        }
        finally
        {
            // لو بقيت البطاقة (فشل دون إعادة بناء) يُعاد الزر لوضعه الطبيعي
            button.Content = original;
            button.IsEnabled = true;
        }
    }

    /// <summary>تحديث العرض دون أن يُسقط استثناء محتمل التطبيق كله (async void يقتل العملية عند أي خطأ).</summary>
    void SafeRefresh()
    {
        try { RefreshView(); }
        catch (Exception ex) { SetStatus(true, "تعذّر تحديث العرض", ex.Message); }
    }

    async void ApplyAll_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        var busyButton = sender as Button;
        var originalContent = busyButton?.Content;
        if (busyButton is not null)
        {
            busyButton.IsEnabled = false;
            busyButton.Content = Ui.BusyContent("جارٍ التطبيق…");
        }

        var maxSafety = _filter switch
        {
            TweakFilter.Safe => SafetyLevel.Safe,
            TweakFilter.Moderate => SafetyLevel.Moderate,
            _ => SafetyLevel.Advanced,
        };
        string scopeName = _filter == TweakFilter.All ? "كل التعديلات"
            : _filter == TweakFilter.Safe ? "الآمنة فقط"
            : "الآمنة + المتوسطة";

        var (_, safe, moderate, advanced) = TweakEngine.CountBySafety(_categoryTweaks);
        var owner = Window.GetWindow(this);
        bool confirmed = Ui.Confirm(
            "تطبيق جماعي",
            $"سيتم تطبيق تعديلات «{CategoryTitle(_category)}» بالنطاق: {scopeName}\n\n" +
            $"الآمنة: {safe} · المتوسطة: {moderate} · المتقدمة: {advanced}\n\n" +
            "كل تعديل يُحفظ أصله قبل التنفيذ ويمكن التراجع عنه من قسم النسخ الاحتياطي.\n\nمتابعة؟",
            "تطبيق", "إلغاء", danger: maxSafety == SafetyLevel.Advanced, owner: owner);
        if (!confirmed)
        {
            _busy = false;
            if (busyButton is not null)
            {
                busyButton.Content = originalContent;
                busyButton.IsEnabled = true;
            }
            return;
        }

        SetStatus(false, "جارٍ التنفيذ", "يُقرأ كل تعديل ويُحفظ أصله قبل التنفيذ. قد يستغرق الأمر بعض الوقت.");

        try
        {
            var result = await Task.Run(() => Engine.ApplyBatch(_categoryTweaks, maxSafety));
            SafeRefresh();
            SetStatus(result.Failed > 0, result.Failed > 0 ? "انتهى التطبيق بتحذير" : "اكتمل التطبيق", result.Summary);
            if (result.Applied > 0 && _categoryTweaks.Any(t => t.RequiresRestart && t.Safety <= maxSafety))
                Ui.OfferRestart(Window.GetWindow(this), "التطبيق الجماعي");
        }
        catch (Exception ex)
        {
            SafeRefresh();
            SetStatus(true, "حدث خطأ أثناء التطبيق", ex.Message);
        }
        finally
        {
            _busy = false;
            if (busyButton is not null)
            {
                busyButton.Content = originalContent;
                busyButton.IsEnabled = true;
            }
        }
    }

    void SetStatus(bool warning, string title, string message)
    {
        _statusHost.Children.Clear();
        _statusHost.Children.Add(Ui.Banner(warning, false, title, message, null, null));
    }

    static string StateText(TweakState state) => state switch
    {
        TweakState.Applied => "مطبق",
        TweakState.RequiresRestart => "مطبق — يحتاج إعادة تشغيل",
        TweakState.PartiallyApplied => "مطبق جزئيًا",
        TweakState.Failed => "فشل التنفيذ",
        TweakState.Unsupported => "غير مدعوم",
        _ => "غير مطبق",
    };

    static string CategoryTitle(TweakCategory category) => category switch
    {
        TweakCategory.Performance => "تحسين الأداء",
        TweakCategory.Gaming => "تحسين الألعاب",
        TweakCategory.Privacy => "الخصوصية والأمان",
        TweakCategory.Customization => "تخصيص Windows",
        _ => "التعديلات",
    };
}