using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Threading.Tasks;
using HellahOS.Core.Repair;

namespace HellahOS.App.Views;

/// <summary>أدوات الإصلاح: SFC/DISM وشبكة، كل أداة تعرض أمرها ونتيجتها الفعلية.</summary>
public partial class RepairView : UserControl, Ui.IRefreshable
{
    private readonly RepairManager _manager = new();
    private readonly StackPanel _statusHost = new();

    public RepairView()
    {
        InitializeComponent();
        Build();
    }

    public void RefreshView() => Build();

    void Build()
    {
        RootPanel.Children.Clear();
        _statusHost.Children.Clear();

        var banner = Ui.Banner(false, false,
            "أدوات تشخيص وإصلاح",
            "كل أداة تعرض أمرها الفعلي ومتى تُستخدم. التنفيذ قد يستغرق عدة دقائق، وقد يحتاج إعادة تشغيل.",
            null, null);
        banner.Margin = new Thickness(0, 0, 0, 14);
        RootPanel.Children.Add(banner);

        var isAdmin = HellahOS.Core.SystemInfo.SystemEnvironment.Detect().IsAdmin;

        foreach (var tool in RepairManager.Tools)
        {
            var requiresAdmin = tool.RequiresAdmin && !isAdmin;
            var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
            var content = new StackPanel();

            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            header.Children.Add(Ui.IconTile(tool.Id == "activation-check" ? "terminal" : "tool",
                requiresAdmin ? Ui.Brush("WarningBrush") : Ui.Brush("PrimaryBrush"), 40));
            Grid.SetColumn(header.Children[0], 0);

            var texts = new StackPanel();
            texts.Children.Add(new TextBlock
            {
                Text = tool.Title,
                Style = (Style)Application.Current!.FindResource("TblCardTitle"),
                TextWrapping = TextWrapping.Wrap,
            });
            texts.Children.Add(new TextBlock
            {
                Text = tool.Description,
                Style = (Style)Application.Current!.FindResource("TblMuted"),
                Margin = new Thickness(0, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap,
            });
            Grid.SetColumn(texts, 1);
            header.Children.Add(texts);

            var badges = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (tool.RequiresAdmin)
                badges.Children.Add(Badge("يتطلب مسؤول", Ui.Brush("WarningText"), Ui.Brush("WarningSoft")));
            if (tool.RequiresRestart)
                        {
                            var restartBadge = Badge("إعادة تشغيل", Ui.Brush("InfoText"), Ui.Brush("InfoSoft"));
                            restartBadge.Margin = new Thickness(8, 0, 0, 0);
                            badges.Children.Add(restartBadge);
                        }
            Grid.SetColumn(badges, 2);
            header.Children.Add(badges);

            content.Children.Add(header);

            content.Children.Add(new TextBlock
            {
                Text = $"متى يُنصح به: {tool.WhenToUse}",
                FontSize = 11.5,
                Foreground = Ui.Brush("MutedTextBrush"),
                Margin = new Thickness(0, 10, 0, 0),
                TextWrapping = TextWrapping.Wrap,
            });

            var command = new Border
            {
                Background = Ui.Brush("SidebarBrush"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 9, 11, 9),
                Margin = new Thickness(0, 10, 0, 0),
            };
            command.Child = new TextBlock
            {
                Text = string.Join(' ', tool.Command),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                Foreground = Ui.Brush("AccentText"),
                TextWrapping = TextWrapping.Wrap,
            };
            content.Children.Add(command);

            var outputHost = new ScrollViewer
            {
                MaxHeight = 210,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Margin = new Thickness(0, 10, 0, 0),
            };
            var output = new TextBlock
            {
                Text = requiresAdmin ? "شغّل التطبيق كمدير لتفعيل هذه الأداة." : "",
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                Foreground = Ui.Brush("MutedTextBrush"),
                TextWrapping = TextWrapping.Wrap,
            };
            outputHost.Content = output;
            content.Children.Add(outputHost);

            var run = Ui.Button("تشغيل", "BtnPrimary");
                        run.MinHeight = 38;
                        run.Click += (_, _) => _ = RunAsync(tool, output, run);
            run.Margin = new Thickness(0, 14, 0, 0);
            if (requiresAdmin)
            {
                run.IsEnabled = false;
                run.ToolTip = "شغّل التطبيق كمسؤول لتفعيل هذه الأداة.";
            }
            content.Children.Add(run);

            card.Child = content;
            RootPanel.Children.Add(card);
        }

        Ui.Attach(RootPanel, BuildMalwarebytesCard());

        Ui.Attach(RootPanel, _statusHost);
    }

    /// <summary>أداة جانبية بسيطة: Malwarebytes — إن كان مثبتًا يشغّل الفحص، وإلا يفتح صفحة التنزيل الرسمية.</summary>
    Border BuildMalwarebytesCard()
    {
        string[] paths =
        [
            Environment.ExpandEnvironmentVariables(@"%ProgramFiles%\Malwarebytes\Anti-Malware\mbam.exe"),
            Environment.ExpandEnvironmentVariables(@"%ProgramFiles(x86)%\Malwarebytes\Anti-Malware\mbam.exe"),
        ];
        var mbam = paths.FirstOrDefault(File.Exists);

        var card = Ui.Card(new Thickness(0, 0, 0, 10), 16);
        var content = new StackPanel();
        var header = new StackPanel { Orientation = Orientation.Horizontal };
        header.Children.Add(Ui.IconTile("shield", Ui.Brush("SuccessBrush"), 40));
        var texts = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock
        {
            Text = "فحص الفيروسات (Malwarebytes)",
            Style = (Style)Application.Current!.FindResource("TblCardTitle"),
        });
        texts.Children.Add(new TextBlock
        {
            Text = mbam is null
                ? "غير مثبت — الزر يفتح صفحة التنزيل الرسمية، وبعد التثبيت يصبح تشغيل الفحص مباشرًا."
                : "مثبت على جهازك — الزر يشغّل Malwarebytes لبدء الفحص.",
            Style = (Style)Application.Current!.FindResource("TblMicro"),
            Foreground = Ui.Brush("MutedTextBrush"),
            TextWrapping = TextWrapping.Wrap,
        });
        header.Children.Add(texts);
        content.Children.Add(header);

        var scan = Ui.Button(mbam is null ? "فتح صفحة تنزيل Malwarebytes" : "تشغيل Malwarebytes وفحص الجهاز", "BtnSecondary");
        scan.MinHeight = 38;
        scan.Margin = new Thickness(0, 14, 0, 0);
        scan.Click += (_, _) =>
        {
            if (mbam is not null)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(mbam) { UseShellExecute = true });
            else
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    "https://www.malwarebytes.com/mwb-download") { UseShellExecute = true });
        };
        content.Children.Add(scan);
        card.Child = content;
        return card;
    }

    async Task RunAsync(RepairTool tool, TextBlock output, Button button)
    {
        button.IsEnabled = false;
        output.Text = "جارٍ التنفيذ... قد يستغرق عدة دقائق.";
        SetStatus(false, "جارٍ التنفيذ", $"يجري «{tool.Title}» الآن.");

        try
        {
            var result = await Task.Run(() => _manager.Run(tool));
            output.Text = result.Success ? result.Output.Trim() : $"رمز الخطأ {result.ExitCode}:\n{result.Output.Trim()}";
            SetStatus(result.Success, result.Success ? "اكتمل التنفيذ" : "تحذير بعد التنفيذ",
                result.Success ? "انتهى الأمر بنجاح. راجع المخرجات أعلاه." : "انتهى الأمر بخطأ. راجع المخرجات ورمز الخطأ.");
        }
        catch (Exception ex)
        {
            output.Text = ex.Message;
            SetStatus(true, "حدث خطأ أثناء التنفيذ", ex.Message);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    void SetStatus(bool ok, string title, string message)
    {
        _statusHost.Children.Clear();
        _statusHost.Children.Add(Ui.Banner(!ok, false, title, message, null, null));
    }

    static Border Badge(string text, Brush foreground, Brush background)
    {
        var b = new Border
        {
            Background = background,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 3, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
        };
        b.Child = new TextBlock
        {
            Text = text,
            FontSize = 10.5,
            Foreground = foreground,
            FontFamily = (FontFamily)Application.Current!.FindResource("FontMedium"),
            FontWeight = FontWeights.SemiBold,
        };
        return b;
    }
}