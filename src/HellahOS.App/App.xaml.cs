using System.Windows;
using System.Windows.Threading;

namespace HellahOS.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // حماية عامة: أي خطأ غير مُتوقع يظهر رسالة مفهومة بدل إغلاق التطبيق (القسم 13: معالجة الأخطاء)
        Dispatcher.UnhandledException += (_, args) =>
        {
            MessageBox.Show(
                $"حدث خطأ غير متوقع في الواجهة:\n{args.Exception.Message}\n\n" +
                "لا يُغيّر هذه الرسالة أي إعدادات النظام. يمكنك الاستمرار أو إعادة التشغيل.",
                "Hellah OS", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };
    }
}
