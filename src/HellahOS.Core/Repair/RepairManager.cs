using System.Diagnostics;

namespace HellahOS.Core.Repair;

/// <summary>أداة إصلاح: الاسم، الوصف، متى تُستخدم، هل تحتاج مسؤول، هل تحتاج إعادة تشغيل (القسم 4.7).</summary>
public record RepairTool(
    string Id,
    string Title,
    string Description,
    string WhenToUse,
    bool RequiresAdmin,
    bool RequiresRestart,
    string[] Command);

/// <summary>نتيجة تشغيل أداة إصلاح.</summary>
public record RepairResult(bool Success, string Output, int ExitCode);

/// <summary>مدير الإصلاح: يشغّل أدوات SFC وDISM وأدوات الشبكة مع تسجيل المخرجات (القسم 4.7 و8).</summary>
public class RepairManager
{
    public static readonly IReadOnlyList<RepairTool> Tools =
    [
        new("sfc", "فحص ملفات النظام (SFC)", "يفحص ملفات Windows المحمية ويصلح التالفة منها.",
            "عند ظهور أخطاء غريبة أو رسائل ملفات ناقصة.", true, true,
            ["sfc", "/scannow"]),

        new("dism-check", "فحص حالة صورة النظام (DISM CheckHealth)", "فحص سريع لعلامات تلف مخزن مكونات Windows.",
            "خطوة أولى سريعة قبل الفحوص العميقة.", true, false,
            ["DISM", "/Online", "/Cleanup-Image", "/CheckHealth"]),

        new("dism-scan", "فحص عميق لصورة النظام (DISM ScanHealth)", "فحص كامل لمخزن المكونات — قد يأخذ وقتًا.",
            "إذا أظهر CheckHealth احتمال تلف.", true, false,
            ["DISM", "/Online", "/Cleanup-Image", "/ScanHealth"]),

        new("dism-restore", "إصلاح صورة النظام (DISM RestoreHealth)", "يصلح مخزن المكونات التالف عبر Windows Update.",
            "إذا أكد ScanHealth وجود تلف.", true, true,
            ["DISM", "/Online", "/Cleanup-Image", "/RestoreHealth"]),

        new("dns-flush", "تنظيف ذاكرة DNS", "يمسح كاش DNS — يحل مواقع لا تفتح أو تجاوب IP قديم.",
            "مشاكل فتح مواقع معينة.", false, false,
            ["ipconfig", "/flushdns"]),

        new("winsock-reset", "إعادة تعيين Winsock", "يعيد تهيئة طبقة الشبكة لبروتوكولات Windows.",
            "انقطاع إنترنت بدون سبب واضح. يحتاج إعادة تشغيل.", true, true,
            ["netsh", "winsock", "reset"]),

        new("network-reset", "إعادة تعيين شبكة IP", "يعيد إعدادات TCP/IP لوضعها الافتراضي.",
            "مشاكل اتصال مستمرة بعد محاولات أخرى. يحتاج إعادة تشغيل.", true, true,
            ["netsh", "int", "ip", "reset"]),

        new("activation-check", "التحقق من حالة تنشيط Windows", "يعرض حالة التنشيط ونسخة النظام.",
            "للتأكد من تنشيط النظام بعد تغيير عتاد.", false, false,
            ["cmd", "/c", "slmgr", "/xpr"]),
    ];

    /// <summary>تشغيل أداة — يعيد مخرجات الأمر الحقيقية (لا نجاح بلا نتيجة فعلية — القسم 13).</summary>
    public RepairResult Run(RepairTool tool)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = tool.Command[0],
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
            };
            foreach (var arg in tool.Command.Skip(1)) psi.ArgumentList.Add(arg);

            using var p = Process.Start(psi);
            if (p is null) return new RepairResult(false, "تعذر بدء العملية.", -1);
            // قراءة غير متزامنة (تمنع انسداد الأنبوب) + مهلة 15 دقيقة: sfc/DISM قد تطول،
            // لكن انتظارًا لا نهائيًا يترك الزر «مشغولًا» للأبد — يُقتل بعد المهلة برسالة واضحة.
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(900_000))
            {
                try { p.Kill(); } catch { }
                return new RepairResult(false, "انتهت مهلة تشغيل الأداة (15 دقيقة) — أوقِفت الأداة ولم تكتمل.", -1);
            }
            string output = stdout.Result + stderr.Result;
            return new RepairResult(p.ExitCode == 0, output, p.ExitCode);
        }
        catch (Exception ex) { return new RepairResult(false, ex.Message, -1); }
    }
}
