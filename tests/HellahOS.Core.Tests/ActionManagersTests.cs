using HellahOS.Core.Cleanup;
using HellahOS.Core.Services;
using Xunit;

namespace HellahOS.Core.Tests;

/// <summary>اختبارات أزرار التنفيذ (الخدمات/التنظيف) — مسارات كان بعضها يعلّق التطبيق.</summary>
public class ActionManagersTests : IDisposable
{
    readonly string _root;

    public ActionManagersTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "HellahOSTestsActions", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); }
        catch { /* تنظيف مؤقت — لا يهم فشله */ }
    }

    [Theory]
    [InlineData("WinDefend")]
    [InlineData("wuauserv")]
    [InlineData("EventLog")]
    [InlineData("BITS")]
    [InlineData("DcomLaunch")]
    public void SetStartType_RefusesProtectedServices_BeforeTouchingAnything(string service)
    {
        // قاعدة الأمان 14: لا يُعدَّل بدء تشغيل أي خدمة أساسية — الرفض يسبق أي استدعاء WMI
        var manager = new ServicesManager();
        var (ok, message) = manager.SetStartType(service, System.ServiceProcess.ServiceStartMode.Manual);

        Assert.False(ok);
        Assert.Contains("محمية", message);
    }

    [Fact]
    public void SetStartType_MissingService_FailsCleanlyWithoutHang()
    {
        var manager = new ServicesManager();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var (ok, _) = manager.SetStartType("HellahOS-NoSuchService-000", System.ServiceProcess.ServiceStartMode.Manual);
        sw.Stop();

        Assert.False(ok);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(65), $"استغرق {sw.Elapsed} — أطول من مهلة WMI القصوى");
    }

    [Fact]
    public void Clean_DeletesFilesAndReportsFreedBytes()
    {
        var dir = Path.Combine(_root, "temp-user");
        Directory.CreateDirectory(dir);
        long total = 0;
        foreach (var i in Enumerable.Range(0, 5))
        {
            var bytes = new byte[2048 * (i + 1)];
            File.WriteAllBytes(Path.Combine(dir, $"file-{i}.tmp"), bytes);
            total += bytes.Length;
        }

        var manager = new CleanupManager();
        var cat = new CleanupCategory("temp-user", "ملفات اختبار", "وصف", dir, total);

        var result = manager.Clean(cat);

        Assert.True(result.Success);
        Assert.Equal(total, result.FreedBytes);
        Assert.Empty(Directory.EnumerateFiles(dir));
    }

    [Fact]
    public void Clean_MissingDirectory_FailsCleanly()
    {
        var manager = new CleanupManager();
        var cat = new CleanupCategory("temp-user", "غير موجود", "وصف", Path.Combine(_root, "gone"), 0);

        var result = manager.Clean(cat);

        Assert.True(result.Success); // لا ملفات = لا شيء للحذف، وليس خطأ
        Assert.Equal(0, result.FreedBytes);
    }
}
