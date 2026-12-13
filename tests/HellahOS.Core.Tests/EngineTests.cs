using HellahOS.Core.Backup;
using HellahOS.Core.Engine;
using HellahOS.Core.Logging;
using HellahOS.Core.Models;
using Microsoft.Win32;
using Xunit;

namespace HellahOS.Core.Tests;

// تعديل اختباري على مفتاح وهمي تحت HKCU — لا يلمس أي إعداد حقيقي في النظام
public class DummyRegistryTweak : RegistryTweak
{
    public const string TestKeyPath = @"SOFTWARE\HellahOS\Tests\Dummy";
    public DummyRegistryTweak(object? originalValue)
    {
        Id = "test.dummy";
        Name = "تعديل اختباري";
        Description = "لأغراض الاختبار فقط";
        Category = TweakCategory.Performance;
        Safety = SafetyLevel.Safe;
        DefaultValue = originalValue?.ToString() ?? "غير موجودة";
        RecommendedValue = "42";
        RootKey = Registry.CurrentUser;
        KeyPath = TestKeyPath;
        ValueName = "TestValue";
        ValueKind = RegistryValueKind.DWord;
        Recommended = 42;
        Default = originalValue; // القيمة الأصلية لمستخدم هذا الجهاز
    }
}

public class EngineTests : IDisposable
{
    readonly string _tmpDir;
    readonly OperationLogger _logger;
    readonly BackupManager _backup;
    readonly TweakEngine _engine;

    public EngineTests()
    {
        _tmpDir = Path.Combine(Path.GetTempPath(), "hellahos-tests-" + Guid.NewGuid().ToString("N"));
        _logger = new OperationLogger(Path.Combine(_tmpDir, "logs"));
        _backup = new BackupManager(Path.Combine(_tmpDir, "backups"));
        _engine = new TweakEngine(_logger, _backup, HellahOS.Core.SystemInfo.SystemEnvironment.Detect());
        CleanupKey();
        using var k = Registry.CurrentUser.CreateSubKey(DummyRegistryTweak.TestKeyPath);
        k.SetValue("TestValue", 7, RegistryValueKind.DWord); // الحالة الأصلية للمستخدم
    }

    static void CleanupKey() =>
        Registry.CurrentUser.DeleteSubKeyTree(@"SOFTWARE\HellahOS\Tests", throwOnMissingSubKey: false);

    public void Dispose()
    {
        CleanupKey();
        if (Directory.Exists(_tmpDir)) Directory.Delete(_tmpDir, recursive: true);
    }

    static object? CurrentTestValue()
    {
        using var k = Registry.CurrentUser.OpenSubKey(DummyRegistryTweak.TestKeyPath);
        return k?.GetValue("TestValue");
    }

    [Fact]
    public void Inspect_ShouldReportNotApplied()
    {
        var tweak = new DummyRegistryTweak(originalValue: 7);
        Assert.Equal(TweakState.NotApplied, _engine.Inspect(tweak));
    }

    [Fact]
    public void Apply_ShouldSetRecommendedValueAndLog()
    {
        var tweak = new DummyRegistryTweak(originalValue: 7);
        var result = _engine.Apply(tweak);

        Assert.Equal(TweakState.Applied, result.State);
        Assert.Equal(42, CurrentTestValue()); // تحقق فعلي من السجل، لا من رسالة النجاح فقط
        var entries = _logger.ReadAll();
        Assert.Contains(entries, e => e.TweakId == "test.dummy" && e.Action == "Apply" && e.Status == "Applied");
    }

    [Fact]
    public void Apply_Twice_ShouldSkipDuplicate()
    {
        var tweak = new DummyRegistryTweak(originalValue: 7);
        _engine.Apply(tweak);
        var second = _engine.Apply(tweak);
        Assert.Equal(TweakState.Applied, second.State);
        Assert.Contains("مطبق بالفعل", second.Message);
    }

    [Fact]
    public void Backup_ShouldBeCreatedBeforeApply()
    {
        var tweak = new DummyRegistryTweak(originalValue: 7);
        _engine.Apply(tweak);
        var backup = _backup.GetOriginal("test.dummy");
        Assert.NotNull(backup);
        Assert.Equal("Registry", backup!.Kind);
        Assert.Contains("7", backup.PreviousValue);
    }

    [Fact]
    public void Revert_ShouldRestoreOriginalValueNotGenericDefault()
    {
        var tweak = new DummyRegistryTweak(originalValue: 7);
        _engine.Apply(tweak);
        var revert = _engine.Revert(tweak);

        Assert.True(revert.Success);
        Assert.Equal(7, CurrentTestValue()); // استُعيدت القيمة الأصلية 7 (وليس قيمة عامة)
        Assert.Null(_backup.GetOriginal("test.dummy")); // حُذفت النسخة الاحتياطية بعد التراجع
    }

    [Fact]
    public void FullCycle_InspectApplyVerifyRevertVerify()
    {
        var tweak = new DummyRegistryTweak(originalValue: 7);
        Assert.Equal(TweakState.NotApplied, _engine.Inspect(tweak));
        Assert.Equal(TweakState.Applied, _engine.Apply(tweak).State);
        Assert.Equal(TweakState.Applied, _engine.Inspect(tweak));
        Assert.True(_engine.Revert(tweak).Success);
        Assert.Equal(TweakState.NotApplied, _engine.Inspect(tweak));
    }
}
