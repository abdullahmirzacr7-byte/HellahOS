using HellahOS.Core.Backup;
using HellahOS.Core.Engine;
using HellahOS.Core.Logging;
using HellahOS.Core.Models;
using Xunit;

namespace HellahOS.Core.Tests;

/// <summary>
/// اختبارات جذرية لسبب تجمّد/أعطال التطبيق: التطبيق ينشئ عدة محركات (لكل صفحة واحدًا)،
/// وكلها تشارك ملف سجل اليوم وملف النسخ الاحتياطية نفسه.
/// القفل السابق كان لكل نسخة (lock(this)) → كتابة متزامنة → IOException توقف العملية
/// أو ضياع نسخة أصلية (تعذّر التراجع). هذه الاختبارات تثبّت السلوك الآمن.
/// </summary>
public class ConcurrencyTests : IDisposable
{
    readonly string _logDir;
    readonly string _backupDir;

    public ConcurrencyTests()
    {
        var root = Path.Combine(Path.GetTempPath(), "HellahOSTests", Guid.NewGuid().ToString("N"));
        _logDir = Path.Combine(root, "logs");
        _backupDir = Path.Combine(root, "backups");
        Directory.CreateDirectory(_logDir);
        Directory.CreateDirectory(_backupDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(Path.Combine(Path.GetTempPath(), "HellahOSTests"), recursive: true); }
        catch { /* لا يهم إن فشل تنظيف المؤقت */ }
    }

    [Fact]
    public void Logger_ConcurrentWritesFromMultipleInstances_AllLinesSurvive()
    {
        // 4 مسجّلات مستقلة (كما في التطبيق: لوحة تحكم + صفحات تعديلات + نسخ احتياطي) تكتب نفس ملف اليوم
        const int writers = 4, perWriter = 150;
        var barrier = new System.Threading.Barrier(writers);

        var threads = Enumerable.Range(0, writers).Select(w => new Thread(() =>
        {
            barrier.SignalAndWait(); // أقصى تداخل
            var logger = new OperationLogger(_logDir);
            for (int i = 0; i < perWriter; i++)
                logger.Write(new LogEntry(DateTime.Now, $"id-{w}-{i}", "name", "Apply", null, null,
                    TweakState.Applied.ToString(), null, null));
        })).ToList();

        threads.ForEach(t => t.Start());
        threads.ForEach(t => t.Join());

        var logger = new OperationLogger(_logDir);
        Assert.Equal(writers * perWriter, logger.ReadAll().Count);
    }

    [Fact]
    public void Logger_WriteNeverThrows_EvenWhenFileLocked()
    {
        var logger = new OperationLogger(_logDir);
        logger.Write(new LogEntry(DateTime.Now, "id", "name", "Apply", null, null,
            TweakState.Applied.ToString(), null, null)); // ينشئ الملف

        var file = Path.Combine(_logDir, $"hellahos-{DateTime.Now:yyyy-MM-dd}.jsonl");
        using var held = new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.None); // مقفول خارجيًا

        // فشل التسجيل يجب ألا يوقف عملية التطبيق/التراجع أبدًا
        logger.Write(new LogEntry(DateTime.Now, "id2", "name", "Apply", null, null,
            TweakState.Applied.ToString(), null, null));
    }

    [Fact]
    public void BackupManager_ConcurrentSavesFromTwoInstances_NothingLost()
    {
        var manager1 = new BackupManager(_backupDir);
        var manager2 = new BackupManager(_backupDir);
        const int count = 60;
        var errors = new System.Collections.Concurrent.ConcurrentQueue<Exception>();

        var t1 = new Thread(() =>
        {
            try { for (int i = 0; i < count; i++) manager1.SaveOriginal($"a-{i}", MakeBackup($"a-{i}")); }
            catch (Exception ex) { errors.Enqueue(ex); }
        });
        var t2 = new Thread(() =>
        {
            try { for (int i = 0; i < count; i++) manager2.SaveOriginal($"b-{i}", MakeBackup($"b-{i}")); }
            catch (Exception ex) { errors.Enqueue(ex); }
        });

        t1.Start(); t2.Start(); t1.Join(); t2.Join();

        Assert.Empty(errors);
        var all = manager1.GetAll();
        Assert.Equal(2 * count, all.Count); // أي كتابة ضائعة = فقدان إمكانية التراجع
    }

    [Fact]
    public void BackupManager_FirstSaveWins_SecondDoesNotOverwriteOriginal()
    {
        var manager = new BackupManager(_backupDir);
        var first = MakeBackup("tweak-1", previousValue: "\"original\"");
        var second = MakeBackup("tweak-1", previousValue: "\"evil\"");

        Assert.True(manager.SaveOriginal("tweak-1", first));
        Assert.False(manager.SaveOriginal("tweak-1", second)); // الأصل الأقدم لا يُستبدل أبدًا
        Assert.Equal("\"original\"", manager.GetOriginal("tweak-1")!.PreviousValue);
    }

    [Fact]
    public void Engine_InspectWithThrowingIsSupported_ReturnsUnsupportedNotException()
    {
        // استثناء غير ملقوط من Inspect كان يترك صفحة التعديلات على «جارٍ التحميل…» للأبد
        var engine = new TweakEngine(
            logger: new OperationLogger(_logDir),
            backup: new BackupManager(_backupDir));
        var hostile = new ThrowingIsSupportedTweak();

        var state = engine.Inspect(hostile);

        Assert.Equal(TweakState.Unsupported, state);
    }

    static TweakBackup MakeBackup(string id, string? previousValue = "1") =>
        new(id, DateTime.Now, "Registry", @"HKCU\SOFTWARE\HellahOS\Tests", "TestValue", previousValue, "Int32");

    sealed class ThrowingIsSupportedTweak : TweakDefinition
    {
        public override bool IsSupported(SystemInfo.SystemEnvironment env) => throw new IOException("محاكاة مفتاح سجل غير متاح");
        public override TweakState GetCurrentState(SystemInfo.SystemEnvironment env) => TweakState.NotApplied;
        public override TweakResult Apply(SystemInfo.SystemEnvironment env) => new(TweakState.Failed, "لا يُطبق");
        public override TweakResult Revert(SystemInfo.SystemEnvironment env, object? savedPreviousValue = null) => new(TweakState.Failed, "لا يُتراجع");
    }
}
