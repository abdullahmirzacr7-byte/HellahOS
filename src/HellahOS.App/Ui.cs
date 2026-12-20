using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using System.Windows.Media;
using System.Windows.Threading;
using HellahOS.Core.Models;

namespace HellahOS.App;

/// <summary>
/// نظام المكونات المشترك: ألوان وتدرجات وأيقونات وأزرار وبطاقات وحالات.
/// كل صفحة تستخدم هذه الدوال حتى يبدو التطبيق منتجًا واحدًا.
/// </summary>
public static class Ui
{
    // ===== أساسيات =====
    public static Brush Brush(string key)
    {
        if (Application.Current?.FindResource(key) is Brush brush) return brush;
        throw new InvalidOperationException($"لم يُعرف المورد: {key}");
    }

    public static Brush Solid(string hex)
    {
        var color = ColorConverter.ConvertFromString(hex) is Color parsed ? parsed : Colors.Black;
        return new SolidColorBrush(color);
    }

    // ===== الأيقونات (خطوط واحدة، بطاقة واحدة) =====
    static readonly Dictionary<string, string> IconPaths = new()
    {
        ["grid"] = "M3 3h8v8H3zM13 3h8v5h-8zM13 12h8v9h-8zM3 13h8v8H3z",
        ["activity"] = "M22 12h-4l-3 9L9 3l-3 9H2",
        ["gamepad"] = "M6 10h12a4 4 0 0 1 4 4v3a4 4 0 0 1-4 4h-4l-2-2H10l-2 2H6a4 4 0 0 1-4-4v-3a4 4 0 0 1 4-4zM8 13h2M14 13h2M9 15h2",
        ["shield"] = "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10zM9 12l2 2 4-4",
        ["server"] = "M4 4h16v6H4zM4 14h16v6H4zM8 8h.01M8 18h.01",
        ["trash"] = "M3 6h18M8 6V4h8v2M19 6l-1 14H6L5 6M10 11v6M14 11v6",
        ["tool"] = "M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z",
        ["database"] = "M12 8c4.97 0 9-1.34 9-3s-4.03-3-9-3-9 1.34-9 3 4.03 3 9 3zm0 0v10c0 1.66 4.03 3 9 3s9-1.34 9-3V8c0-1.66-4.03-3-9-3S3 6.34 3 8z",
        ["sliders"] = "M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3M1 14h6M9 8h6M17 16h6",
        ["settings"] = "M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM12 2v3M12 19v3M4.9 4.9l2.1 2.1M17 17l2.1 2.1M2 12h3M19 12h3M4.9 19.1L7 17M17 7l2.1-2.1",
        ["info"] = "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20zM12 16v-4M12 8h.01",
        ["search"] = "M11 19a8 8 0 1 0 0-16 8 8 0 0 0 0 16zM21 21l-4.35-4.35",
        ["check"] = "M20 6L9 17l-5-5",
        ["x"] = "M18 6L6 18M6 6l12 12",
        ["alert"] = "M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0zM12 9v4M12 17h.01",
        ["refresh"] = "M23 4v6h-6M1 20v-6h6M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15",
        ["download"] = "M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4M7 10l5 5 5-5M12 15V3",
        ["clock"] = "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20zM12 6v6l4 2",
        ["cpu"] = "M6 6h12v12H6zM9 9h6v6H9zM9 3v3M15 3v3M9 18v3M15 18v3M3 9h3M3 14h3M18 9h3M18 14h3",
        ["memory"] = "M4 5h16v14H4zM8 5v14M16 5v14M4 9h4M4 14h4M16 9h4M16 14h4",
        ["disk"] = "M12 8a4 4 0 0 1 4 4v8a4 4 0 0 1-4 4a4 4 0 0 1-4-4v-8a4 4 0 0 1 4-4zM8 8a4 4 0 0 1 4-4h4a4 4 0 0 1 4 4v2H8z",
        ["power"] = "M12 2v10M18.4 6.6a9 9 0 1 1-12.8 0",
        ["user"] = "M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2M16 7a4 4 0 1 1-8 0 4 4 0 0 1 8 0z",
        ["lock"] = "M5 11h14M7 11V7a5 5 0 0 1 10 0v4M7 11h10v10H7z",
        ["folder"] = "M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z",
        ["file"] = "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8zM14 2v6h6",
        ["terminal"] = "M4 17l6-6-6-6M12 19h8",
        ["bell"] = "M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9M13.73 21a2 2 0 0 1-3.46 0",
        ["eye"] = "M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8zM12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6z",
        ["key"] = "M21 2l-2 2m-7.61 7.61a5.5 5.5 0 1 1-7.778 7.778 5.5 5.5 0 0 1 7.777-7.777zm0 0L15.5 7.5m0 0l3 3L22 7l-3-3m-3.5 3.5L19 4",
        ["filter"] = "M22 3H2l8 9.46V19l4 2v-8.54L22 3z",
        ["chevron"] = "M15 18l-6-6 6-6",
        ["arrow"] = "M5 12h14M12 5l7 7-7 7",
        ["restart"] = "M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8M3 3v5h5M12 7v5l4 2",
        ["sparkles"] = "M12 3l1.9 5.1L19 10l-5.1 1.9L12 17l-1.9-5.1L5 10l5.1-1.9L12 3zM19 15l.9 2.1L22 18l-2.1.9L19 21l-.9-2.1L16 18l2.1-.9L19 15z",
        ["layers"] = "M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5",
        ["edit"] = "M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7M18.5 2.5a2.12 2.12 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z",
        ["plus"] = "M12 5v14M5 12h14",
        ["moon"] = "M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z",
        ["layout"] = "M4 4h16v16H4zM4 10h16M10 10v10",
        ["monitor"] = "M2 3h20v14H2zM8 21h8M12 17v4",
    };

    public static Path Icon(string name, Brush? stroke = null, double size = 18, double thickness = 1.7)
    {
        var data = IconPaths.TryGetValue(name, out var p) ? p : IconPaths["info"];
        return new Path
        {
            Data = Geometry.Parse(data),
            Stroke = stroke ?? Brush("MutedTextBrush"),
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = null,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = true,
        };
    }

    public static Border IconTile(string icon, Brush color, double size = 38)
    {
        var tile = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.28),
            Background = Brush("SurfaceBrush"),
            VerticalAlignment = VerticalAlignment.Top,
        };
        var grid = new Grid();
        var iconPath = Icon(icon, color, size * 0.52, 1.6);
        iconPath.HorizontalAlignment = HorizontalAlignment.Center;
        iconPath.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(iconPath);
        tile.Child = grid;
        return tile;
    }

    // ===== أزرار =====
    public static Button IconButton(string icon, string tooltip, Action? onClick = null)
    {
        var b = new Button
        {
            Style = (Style)Application.Current!.FindResource("BtnIcon"),
            ToolTip = tooltip,
            Content = Icon(icon, Brush("MutedTextBrush"), 17, 1.8),
        };
        if (onClick is not null) b.Click += (_, _) => onClick();
        return b;
    }

    // ===== مؤشر انتظار متحرك (Spinner) =====
    /// <summary>دائرة تدور بلا توقف — تُستخدم في الأزرار أثناء العمليات الطويلة
    /// لتمييز «العمل جارٍ» عن «الشاشة مجمّدة» (لو تجمدت الواجهة تتوقف الدائرة فورًا).</summary>
    public static Grid Spinner(double size = 15, double thickness = 2.2)
    {
        var arc = new Path
        {
            // قوس ثلاثة أرباع الدائرة: يبدأ من أعلى وينتهي يمينًا مرورًا باليسار والأسفل
            Data = Geometry.Parse("M12 3A9 9 0 1 0 21 12"),
            Stroke = Brush("PrimaryBrush"),
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
        };
        var rotate = new RotateTransform(0);
        arc.RenderTransform = rotate;
        arc.RenderTransformOrigin = new Point(0.5, 0.5);
        rotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation
        {
            From = 0,
            To = 360,
            Duration = new Duration(TimeSpan.FromSeconds(0.85)),
            RepeatBehavior = RepeatBehavior.Forever,
        });
        var grid = new Grid();
        grid.Children.Add(arc);
        return grid;
    }

    /// <summary>محتوى زر في وضع الانشغال: دائرة متحركة + نص — يوضح للمستخدم أن العمل جارٍ.</summary>
    public static StackPanel BusyContent(string text)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        var spinner = Spinner(14, 2.4);
        spinner.Margin = new Thickness(0, 0, 7, 0);
        spinner.VerticalAlignment = VerticalAlignment.Center;
        panel.Children.Add(spinner);
        panel.Children.Add(new TextBlock
        {
            Text = text,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 12.5,
        });
        return panel;
    }

    public static Button Button(string text, string styleKey = "BtnPrimary", Action? onClick = null)
    {
        var b = new Button
        {
            Content = text,
            Style = (Style)Application.Current!.FindResource(styleKey),
        };
        if (onClick is not null) b.Click += (_, _) => onClick();
        return b;
    }

    // ===== بطاقات وشارات =====
    public static Border Card(Thickness? margin = null, double padding = 16)
    {
        var card = new Border { Style = (Style)Application.Current!.FindResource("Card"), Padding = new Thickness(padding) };
        if (margin is not null) card.Margin = margin.Value;
        return card;
    }

    public static Border Chip(string text, Brush foreground, Brush background, double radius = 999, double fontSize = 11)
    {
        var chip = new Border
        {
            Background = background,
            CornerRadius = new CornerRadius(radius),
            Padding = new Thickness(9, 3, 9, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        chip.Child = new TextBlock
        {
            Text = text,
            Foreground = foreground,
            FontSize = fontSize,
            FontFamily = (FontFamily)Application.Current!.FindResource("FontMedium"),
            FontWeight = FontWeights.SemiBold,
        };
        return chip;
    }

    public static FrameworkElement ChipDot(string text, Brush foreground, Brush background, Brush dot, double radius = 999)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = dot, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(new TextBlock
        {
            Text = text,
            Foreground = foreground,
            FontSize = 11,
            FontFamily = (FontFamily)Application.Current!.FindResource("FontMedium"),
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        });
        var chip = new Border
        {
            Background = background,
            CornerRadius = new CornerRadius(radius),
            Padding = new Thickness(9, 4, 9, 4),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = row,
        };
        return chip;
    }

    public static FrameworkElement SafetyChip(SafetyLevel safety)
    {
        return safety switch
        {
            SafetyLevel.Safe => ChipDot("آمن", Brush("SuccessText"), Brush("SuccessSoft"), Brush("SuccessBrush")),
            SafetyLevel.Moderate => ChipDot("متوسط", Brush("WarningText"), Brush("WarningSoft"), Brush("WarningBrush")),
            _ => ChipDot("متقدم", Brush("DangerText"), Brush("DangerSoft"), Brush("DangerBrush")),
        };
    }

    public static string SafetyNote(SafetyLevel safety) => safety switch
    {
        SafetyLevel.Safe => "تأثير محدود وقابل للتراجع بسهولة.",
        SafetyLevel.Moderate => "قد يغيّر سلوك بعض وظائف Windows.",
        _ => "تعديل متقدم — راجع الأثر والتأكيد قبل التطبيق.",
    };

    public static FrameworkElement StatusChip(TweakState state)
    {
        return state switch
        {
            TweakState.Applied => ChipDot("مطبق", Brush("SuccessText"), Brush("SuccessSoft"), Brush("SuccessBrush")),
            TweakState.RequiresRestart => ChipDot("مطبق · يحتاج إعادة تشغيل", Brush("WarningText"), Brush("WarningSoft"), Brush("WarningBrush")),
            TweakState.PartiallyApplied => ChipDot("مطبق جزئيًا", Brush("WarningText"), Brush("WarningSoft"), Brush("WarningBrush")),
            TweakState.Failed => ChipDot("فشل", Brush("DangerText"), Brush("DangerSoft"), Brush("DangerBrush")),
            TweakState.Unsupported => ChipDot("غير مدعوم", Brush("MutedTextBrush"), Brush("ChipBrush"), Brush("MutedTextBrush")),
            _ => ChipDot("غير مطبق", Brush("MutedTextBrush"), Brush("FieldBrush"), Brush("MutedTextBrush")),
        };
    }

    // ===== البحث =====
    public static Border Search(out TextBox box, string? initial = null, TextChangedEventHandler? onChanged = null)
    {
        box = new TextBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = Brush("TextBrush"),
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(6, 0, 6, 0),
            FontSize = 13,
            FontFamily = (FontFamily)Application.Current!.FindResource("FontRegular"),
        };
        if (initial is not null) box.Text = initial;
        if (onChanged is not null) box.TextChanged += onChanged;

        var icon = Icon("search", Brush("MutedTextBrush"), 16);
        icon.VerticalAlignment = VerticalAlignment.Center;
        icon.HorizontalAlignment = HorizontalAlignment.Right;
        icon.Margin = new Thickness(0, 0, 8, 0);

        var grid = new Grid();
        grid.Children.Add(box);
        Grid.SetColumn(icon, 1);
        grid.Children.Add(icon);

        var border = new Border
        {
            Background = Brush("SurfaceBrush"),
            BorderBrush = Brush("BorderStrong"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(10, 0, 10, 0),
            Child = grid,
        };

        box.GotFocus += (_, _) => border.BorderBrush = Brush("PrimaryBrush");
        box.LostFocus += (_, _) => border.BorderBrush = Brush("BorderStrong");
        return border;
    }

    // ===== عناوين ومعلومات =====
    public static StackPanel SectionTitle(string title, string? subtitle = null, double marginBottom = 12)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, marginBottom) };
        panel.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current!.FindResource("TblH2") });
        if (subtitle is not null)
            panel.Children.Add(new TextBlock { Text = subtitle, Style = (Style)Application.Current!.FindResource("TblMuted"), Margin = new Thickness(0, 4, 0, 0) });
        return panel;
    }

    public static Border InfoTile(string label, string value, bool mono = false)
    {
        var tile = new Border
        {
            Padding = new Thickness(12, 10, 12, 10),
            BorderBrush = Brush("BorderBrush"),
            BorderThickness = new Thickness(0, 0, 1, 1),
        };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = label,
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            TextAlignment = TextAlignment.Right,
        });
        stack.Children.Add(new TextBlock
        {
            Text = value,
            Style = (Style)Application.Current!.FindResource(mono ? "TblMono" : "TblBody"),
            FontSize = mono ? 11 : 12.5,
            TextAlignment = TextAlignment.Right,
            Margin = new Thickness(0, 4, 0, 0),
        });
        tile.Child = stack;
        return tile;
    }

    /// <summary>يربط عنصرًا بحاضن جديد بفصله أولًا عن حاضنه السابق — يمنع خطأ
    /// «already the logical child» عند إعادة بناء الصفحات.</summary>
    public static void Attach(Panel parent, UIElement child)
    {
        var old = (child as FrameworkElement)?.Parent as Panel;
        if (ReferenceEquals(parent, old)) return;
        old?.Children.Remove(child);
        parent.Children.Add(child);
    }

    public static Grid InfoGrid((string Label, string Value)[] rows)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // صف لكل زوجين؛ بدونه تُكدَّس كل الخلايا في صف واحد فتتداخل النصوص
        int rowCount = (rows.Length + 1) / 2;
        for (int r = 0; r < rowCount; r++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (int i = 0; i < rows.Length; i++)
        {
            int row = i / 2, col = i % 2;
            var tile = InfoTile(rows[i].Label, rows[i].Value);
            Grid.SetRow(tile, row);
            Grid.SetColumn(tile, col);
            tile.Margin = new Thickness(0, 0, i % 2 == 0 ? 10 : 0, i < rows.Length - 1 ? 8 : 0);
            grid.Children.Add(tile);
        }
        return grid;
    }

    public static Border StatCard(string label, string value, string? sub, Brush accent, string icon, double? percent = null)
    {
        var card = Card(new Thickness(0), 16);
        var stack = new StackPanel();

        var top = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        top.Children.Add(IconTile(icon, accent, 38));
        var textStack = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        textStack.Children.Add(new TextBlock { Text = label, Style = (Style)Application.Current!.FindResource("TblMicro") });
        textStack.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 21,
            FontFamily = (FontFamily)Application.Current!.FindResource("FontBold"),
            Foreground = Brush("TextBrush"),
            Margin = new Thickness(0, 2, 0, 0),
        });
        top.Children.Add(textStack);

        stack.Children.Add(top);

        if (!string.IsNullOrEmpty(sub))
        {
            stack.Children.Add(new TextBlock
            {
                Text = sub,
                Style = (Style)Application.Current!.FindResource("TblMicro"),
                Margin = new Thickness(0, 8, 0, 0),
            });
        }

        if (percent is not null)
        {
            stack.Children.Add(new ProgressBar
            {
                Value = percent.Value,
                Foreground = accent,
                Margin = new Thickness(0, 12, 0, 0),
            });
        }

        card.Child = stack;
        return card;
    }

    // ===== إشعارات وحالات فارغة =====
    public static Border Banner(bool isWarning, bool isDanger, string title, string message, string? actionText = null, Action? action = null)
    {
        var bg = isDanger ? Brush("DangerSoft") : isWarning ? Brush("WarningSoft") : Brush("InfoSoft");
        var border = isDanger ? Brush("DangerBrush") : isWarning ? Brush("WarningBrush") : Brush("InfoBrush");
        var iconColor = isDanger ? Brush("DangerText") : isWarning ? Brush("WarningText") : Brush("InfoText");

        var card = new Border
        {
            Background = bg,
            BorderBrush = border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(11),
            Padding = new Thickness(13, 12, 13, 12),
        };

        var bannerIcon = Icon(isDanger ? "alert" : isWarning ? "alert" : "info", iconColor, 18, 1.8);
        bannerIcon.HorizontalAlignment = HorizontalAlignment.Center;
        bannerIcon.VerticalAlignment = VerticalAlignment.Center;

        var iconBox = new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(9),
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Top,
            Child = new Grid { Children = { bannerIcon } },
        };

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        row.Children.Add(iconBox);

        var texts = new StackPanel { Margin = new Thickness(11, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current!.FindResource("TblCardTitle") });
        texts.Children.Add(new TextBlock { Text = message, Style = (Style)Application.Current!.FindResource("TblMuted"), Margin = new Thickness(0, 3, 0, 0) });
        row.Children.Add(texts);

        var content = new StackPanel();
        content.Children.Add(row);
        if (actionText is not null && action is not null)
        {
            var btn = Button(actionText, "BtnGhost", action);
            btn.HorizontalAlignment = HorizontalAlignment.Left;
            btn.Margin = new Thickness(0, 10, 0, 0);
            content.Children.Add(btn);
        }
        card.Child = content;
        return card;
    }

    public static Border EmptyState(string icon, string title, string subtitle, string? actionText = null, Action? action = null)
    {
        var card = Card(new Thickness(0), 26);
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 420 };
        stack.Children.Add(IconTile(icon, Brush("PrimaryBrush"), 52));
        stack.Children.Add(new TextBlock
        {
            Text = title,
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 14, 0, 4),
        });
        stack.Children.Add(new TextBlock
        {
            Text = subtitle,
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        if (actionText is not null && action is not null)
        {
            var btn = Button(actionText, "BtnSecondary", action);
            btn.HorizontalAlignment = HorizontalAlignment.Center;
            btn.Margin = new Thickness(0, 16, 0, 0);
            stack.Children.Add(btn);
        }
        card.Child = stack;
        return card;
    }

    // ===== حركة خفيفة =====
    public static void FadeIn(FrameworkElement element, double delayMs = 0, double durationMs = 160)
    {
        element.Opacity = 0;
        var anim = new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(durationMs),
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
        };
        element.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    // ===== صياغة =====
    public static string FormatSize(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024) return $"{bytes / 1024.0 / 1024 / 1024:N1} GB";
        if (bytes >= 1024L * 1024) return $"{bytes / 1024.0 / 1024:N1} MB";
        if (bytes >= 1024) return $"{bytes / 1024.0:N0} KB";
        return $"{bytes} B";
    }

    public static string FormatTime(DateTime value) => value.ToString("dd/MM/yyyy HH:mm");

    public interface IRefreshable
{
    void RefreshView();
}

// ===== نوافذ تأكيد/معلومات (مقاسحة موحّدة) =====
    /// <summary>يعرض نافذة وسط الشاشة لإعادة التشغيل بعد تعديلات تحتاجها، مع إمكانية الإلغاء خلال 30 ثانية.</summary>
    public static void OfferRestart(Window? owner, string reason)
    {
        bool restart = Confirm("إعادة التشغيل مطلوبة",
            $"{reason}\n\nبعض التعديلات لا تكتمل إلا بعد إعادة التشغيل.\nهل تريد إعادة التشغيل الآن؟",
            "إعادة التشغيل الآن", "لاحقًا", danger: false, owner: owner);
        if (!restart) return;

        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("shutdown",
            "/r /t 30 /c \"Hellah OS: إعادة تشغيل بعد تطبيق التعديلات\"")
        { UseShellExecute = false, CreateNoWindow = true });

        bool cancel = Confirm("سيُعاد تشغيل الجهاز خلال 30 ثانية",
            "اضغط «إلغاء إعادة التشغيل» لإيقافها، أو «تركها» للمتابعة.",
            "إلغاء إعادة التشغيل", "تركها", danger: true, owner: owner);
        if (cancel)
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("shutdown", "/a")
            { UseShellExecute = false, CreateNoWindow = true });
    }

    public static bool Confirm(string title, string message, string confirmText = "تأكيد", string cancelText = "إلغاء", bool danger = false, Window? owner = null)
    {
        bool result = false;
        var win = new Window
        {
            Title = title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            Owner = owner,
        };
        if (owner is null) win.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var root = new Border
        {
            Width = 420,
            MaxWidth = 900,
            Background = Brush("CardBrush"),
            BorderBrush = Brush("BorderBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(22),
        };
        root.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 28, ShadowDepth = 10, Opacity = 0.5 };

        var iconWrap = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(10),
            Background = danger ? Brush("DangerSoft") : Brush("InfoSoft"),
            VerticalAlignment = VerticalAlignment.Top,
        };
        var dialogIcon = Icon(danger ? "alert" : "info", danger ? Brush("DangerText") : Brush("InfoText"), 19, 1.8);
        dialogIcon.HorizontalAlignment = HorizontalAlignment.Center;
        dialogIcon.VerticalAlignment = VerticalAlignment.Center;

        iconWrap.Child = new Grid { Children = { dialogIcon } };

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current!.FindResource("TblH2") });
        texts.Children.Add(new TextBlock
        {
            Text = message,
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0),
        });

        var header = new StackPanel { Orientation = Orientation.Horizontal };
        header.Children.Add(iconWrap);
        header.Children.Add(texts);
        root.Child = new StackPanel { Children = { header } };

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
        var cancel = Button(cancelText, "BtnGhost");
        cancel.IsDefault = false;
        cancel.Click += (_, _) => win.Close();
        var ok = Button(confirmText, danger ? "BtnDanger" : "BtnPrimary");
        ok.IsDefault = true;
        ok.Click += (_, _) => { result = true; win.Close(); };
        row.Children.Add(cancel);
        row.Children.Add(ok);
        ((StackPanel)root.Child!).Children.Add(row);

        // الجذر الحقيقي لتجميد التطبيق كله: الحوار كان يُعرض بلا Content إطلاقًا
        // → نافذة 460×2 بكسل غير مرئية تعلق التطبيق موداليًا (بدت «تجميدًا» في كل إصدار)
        win.Content = root;
        win.MinWidth = 380;
        win.MinHeight = 200; // حماية: مهما كان القياس، الحوار يظل مرئيًا
        if (owner is not null) win.WindowStartupLocation = WindowStartupLocation.CenterOwner;

        win.KeyDown += (_, e) => { if (e.Key == Key.Escape) win.Close(); };
        win.ShowDialog();
        return result;
    }

    public static void Info(string title, string message, Window? owner = null)
    {
        var win = new Window
        {
            Title = title,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            Owner = owner,
        };
        if (owner is null) win.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var root = new Border
        {
            Width = 400,
            MaxWidth = 900,
            Background = Brush("CardBrush"),
            BorderBrush = Brush("BorderBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(22),
        };
        root.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 28, ShadowDepth = 10, Opacity = 0.5 };

        var texts = new StackPanel();
        texts.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current!.FindResource("TblH2") });
        texts.Children.Add(new TextBlock
        {
            Text = message,
            Style = (Style)Application.Current!.FindResource("TblMuted"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
        });
        root.Child = new StackPanel { Children = { texts } };

        var ok = Button("حسنًا", "BtnPrimary");
        ok.HorizontalAlignment = HorizontalAlignment.Right;
        ok.Margin = new Thickness(0, 20, 0, 0);
        ok.Click += (_, _) => win.Close();
        ((StackPanel)root.Child!).Children.Add(ok);

        // نفس الجذر: بلا Content كانت نافذة فارغة 440×2 غير مرئية
        win.Content = root;
        win.MinWidth = 360;
        win.MinHeight = 180;
        if (owner is not null) win.WindowStartupLocation = WindowStartupLocation.CenterOwner;

        win.KeyDown += (_, e) => { if (e.Key == Key.Escape) win.Close(); };
        win.ShowDialog();
    }
}