namespace HellahOS.Core.Cleanup;

/// <summary>فئة ملفات قابلة للتنظيف — الاسم، المسار، الوصف، والمساحة (القسم 4.6).</summary>
public record CleanupCategory(string Id, string Title, string Description, string Path, long SizeBytes);

/// <summary>نتيجة عملية تنظيف.</summary>
public record CleanupResult(string CategoryTitle, bool Success, string Message, long FreedBytes);

/// <summary>
/// منظّف النظام: يحلل المساحات وينظف بأنواع ملفات معلنة مسبقًا (القسم 4.6).
/// قواعد الأمان: عرض الأنواع قبل الحذف، اختيار المستخدم، عدم حذف ملفات قيد الاستخدام (تُتخطى بصمت)، لا ملفات شخصية.
/// </summary>
public class CleanupManager
{
    static string WinTemp => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
    static string UserTemp => Path.GetTempPath();
    static string DeliveryOptimization => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        @"SoftwareDistribution\DeliveryOptimization");
    static string DirectxShardCache => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "D3DSCache");
    static string ThumbnailCache => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        @"Microsoft\Windows\Explorer");

    public List<CleanupCategory> Analyze()
    {
        var cats = new List<CleanupCategory>
        {
            new("temp-user", "الملفات المؤقتة للمستخدم", "تخزين مؤقت للتطبيقات — حذفها آمن غالبًا.", UserTemp, DirSize(UserTemp)),
            new("temp-win", "ملفات النظام المؤقتة (Temp)", "ملفات مؤقتة لنظام Windows. بعض الملفات قيد الاستخدام ستُتخطى.", WinTemp, DirSize(WinTemp)),
            new("delivery", "ذاكرة تحسين التوزيع (Windows Update)", "نسخ التنزيلات المشتركة للتحديثات — يمكن حذفها بأمان.", DeliveryOptimization, DirSize(DeliveryOptimization)),
            new("dx-shader", "ذاكرة DirectX Shader Cache", "كاش شيدرات الألعاب — يعاد بناؤها تلقائيًا عند اللعب.", DirectxShardCache, DirSize(DirectxShardCache)),
            new("thumbnails", "ذاكرة صور المعاينة (Thumbnails)", "معاينات مصغرة للملفات — يعاد بناؤها تلقائيًا.", ThumbnailCache, DirSize(ThumbnailCache)),
        };

        long recycleBin = RecycleBinSize();
        cats.Add(new CleanupCategory("recycle", "سلة المحذوفات", "الملفات المحذوفة — الحذف نهائي ولا يمكن استرجاعه.",
            "Shell", recycleBin));

        return cats;
    }

    /// <summary>تنظيف فئة واحدة: حذف محتويات مجلد المؤقت (يتخطى الملفات المقفولة).</summary>
    public CleanupResult Clean(CleanupCategory cat)
    {
        try
        {
            long freed = 0;
            if (cat.Id == "recycle")
            {
                var psi = new System.Diagnostics.ProcessStartInfo("powershell.exe",
                    "-NoProfile -Command \"Clear-RecycleBin -Force -ErrorAction SilentlyContinue\"")
                { CreateNoWindow = true, UseShellExecute = false };
                using var p = System.Diagnostics.Process.Start(psi);
                // النتيجة كانت تُتجاهل: عند انتهاء المهلة كان يُدّعى نجاح وتحررٌ لم يحدث — يُقتل ويُبلَّغ بصدق
                bool exited = p?.WaitForExit(60000) ?? false;
                if (!exited)
                {
                    try { p?.Kill(); } catch { }
                    return new CleanupResult(cat.Title, false, "لم تكتمل عملية تفريغ سلة المحذوفات خلال المهلة — أعد المحاولة.", 0);
                }
                freed = cat.SizeBytes;
            }
            else if (Directory.Exists(cat.Path))
            {
                foreach (var f in Directory.EnumerateFiles(cat.Path))
                {
                    try
                    {
                        var len = new FileInfo(f).Length;
                        File.Delete(f);
                        freed += len;
                    }
                    catch { /* مقفول قيد الاستخدام — تخطَّ (قاعدة 4.6) */ }
                }
                foreach (var d in Directory.EnumerateDirectories(cat.Path))
                {
                    try { Directory.Delete(d, recursive: true); freed += DirSize(d); }
                    catch { }
                }
            }
            return new CleanupResult(cat.Title, true, $"تم التنظيف: {freed / 1024.0 / 1024.0:N0} MB محررة.", freed);
        }
        catch (Exception ex) { return new CleanupResult(cat.Title, false, ex.Message, 0); }
    }

    static long DirSize(string path)
    {
        if (!Directory.Exists(path)) return 0;
        try
        {
            return Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                .Sum(f => { try { return new FileInfo(f).Length; } catch { return 0L; } });
        }
        catch { return 0; }
    }

    static long RecycleBinSize()
    {
        // قراءة حجم سلة المحذوفات عبر SHQueryRecycleBin غير متاحة مباشرة — تقدير من مجلد المستخدم
        try
        {
            var sid = System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value;
            var rb = Path.Combine("C:\\$Recycle.Bin", sid ?? "");
            return DirSize(rb);
        }
        catch { return 0; }
    }
}
