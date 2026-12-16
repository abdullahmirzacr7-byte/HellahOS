using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace HellahOS.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        HellahOS.Core.Update.UpdateChecker.CleanupOldVersion(); // تنظيف exe التحديث السابق
        // حماية عامة: أي خطأ غير مُتوقع يظهر رسالة مفهومة بدل إغلاق التطبيق (القسم 13: معالجة الأخطاء)
        Dispatcher.UnhandledException += (_, args) =>
        {
            // تسجيل التفاصيل الكاملة (القسم 12: السجل) + رسالة مفهومة للمستخدم
            try
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HellahOS", "logs");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, $"crash-{DateTime.Now:yyyy-MM-dd}.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {args.Exception}{Environment.NewLine}{Environment.NewLine}");
            }
            catch { /* لا نُبطل التطبيق بسبب تسجيل الخطأ */ }

            MessageBox.Show(
                $"حدث خطأ غير متوقع في الواجهة:\n{args.Exception.Message}\n\n" +
                "لا يُغيّر هذه الرسالة أي إعدادات النظام. يمكنك الاستمرار أو إعادة التشغيل.",
                "Hellah OS", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };
    }
}
