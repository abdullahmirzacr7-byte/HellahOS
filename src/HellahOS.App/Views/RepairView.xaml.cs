using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HellahOS.Core.Repair;

namespace HellahOS.App.Views;

/// <summary>قسم إصلاح النظام — القسم 4.7: SFC وDISM وأدوات الشبكة.</summary>
public partial class RepairView : UserControl
{
    public RepairView()
    {
        InitializeComponent();
        var manager = new RepairManager();
        var isAdmin = HellahOS.Core.SystemInfo.SystemEnvironment.Detect().IsAdmin;

        foreach (var tool in RepairManager.Tools)
        {
            var card = new Border
            {
                Style = (Style)Application.Current.FindResource("CardBorder"),
                Margin = new Thickness(0, 0, 0, 10),
            };
            var panel = new StackPanel();

            var header = new StackPanel { Orientation = Orientation.Horizontal };
            header.Children.Add(new TextBlock { Text = tool.Title, FontSize = 15, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            if (tool.RequiresAdmin)
                header.Children.Add(Badge("يتطلب مسؤول", "#C05050"));
            if (tool.RequiresRestart)
                header.Children.Add(Badge("إعادة تشغيل", "#D19A2F"));
            panel.Children.Add(header);

            panel.Children.Add(new TextBlock { Text = tool.Description, FontSize = 12, Opacity = 0.75, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
            panel.Children.Add(new TextBlock { Text = $"متى يُنصح به: {tool.WhenToUse}", FontSize = 11, Opacity = 0.55, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
            panel.Children.Add(new TextBlock { Text = $"الأمر: {string.Join(' ', tool.Command)}", FontSize = 10, Opacity = 0.4, FontFamily = new System.Windows.Media.FontFamily("Consolas"), Margin = new Thickness(0, 4, 0, 0) });

            var output = new TextBlock { Text = "", FontSize = 11, FontFamily = new System.Windows.Media.FontFamily("Consolas"), TextWrapping = TextWrapping.Wrap, Opacity = 0.8, Margin = new Thickness(0, 8, 0, 0) };
            panel.Children.Add(output);

            var btn = new Button
            {
                Style = (Style)Application.Current.FindResource("MainButton"),
                Content = "تشغيل",
                Margin = new Thickness(0, 10, 0, 0),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                IsEnabled = !tool.RequiresAdmin || isAdmin,
            };
            if (tool.RequiresAdmin && !isAdmin)
                output.Text = "شغّل التطبيق كمدير لتفعيل هذه الأداة.";
            btn.Click += (_, _) =>
            {
                btn.IsEnabled = false;
                output.Text = "جارٍ التنفيذ... قد يستغرق عدة دقائق.";
                var result = manager.Run(tool);
                output.Text = result.Success ? result.Output.Trim() : $"رمز الخطأ {result.ExitCode}:\n{result.Output.Trim()}";
                btn.IsEnabled = !tool.RequiresAdmin || isAdmin;
            };
            panel.Children.Add(btn);
            card.Child = panel;
            ToolsPanel.Children.Add(card);
        }
    }

    static Border Badge(string text, string color) => new()
    {
        Background = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color)),
        CornerRadius = new System.Windows.CornerRadius(6),
        Padding = new Thickness(8, 2, 8, 2),
        Margin = new Thickness(8, 0, 0, 0),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock { Text = text, FontSize = 10, Foreground = Brushes.White }
    };
}
