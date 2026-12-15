using HellahOS.Core.Backup;
using HellahOS.Core.Engine;
using HellahOS.Core.Logging;
using HellahOS.Core.Models;
using Microsoft.Win32;
using Xunit;

namespace HellahOS.Core.Tests;

/// <summary>نقطة الاستعادة التلقائية قبل التعديلات عالية الخطورة — بمفتاح وهمي تحت HKCU فقط.</summary>
public class RestorePointTests : IDisposable
{
    const string KeyRoot = @"SOFTWARE\HellahOS\TestsRestorePoint";
    readonly string _tmpDir;

    public RestorePointTests()
    {
        _tmpDir = Path.Combine(Path.GetTempPath(), "hellahos-tests-" + Guid.NewGuid().ToString("N"));
        CleanupKey();
    }

    static void CleanupKey() => Registry.CurrentUser.DeleteSubKeyTree(KeyRoot, throwOnMissingSubKey: false);

    public void Dispose()
    {
        CleanupKey();
        if (Directory.Exists(_tmpDir)) Directory.Delete(_tmpDir, recursive: true);
    }

    static RegistryTweak MakeTweak(SafetyLevel safety, string valueName) => new()
    {
        Id = "test.restorepoint." + valueName,
        Name = "test " + valueName,
        Description = "اختبار نقطة الاستعادة — مفتاح وهمي فقط، لا يلمس أي إعداد حقيقي.",
        Category = TweakCategory.Performance,
        Safety = safety,
        DefaultValue = "0",
        RecommendedValue = "1",
        RootKey = Registry.CurrentUser,
        KeyPath = KeyRoot,
        ValueName = valueName,
        ValueKind = RegistryValueKind.DWord,
        Recommended = 1,
        Default = 0,
        RequiresAdmin = false,
        RequiresRestart = false,
    };

    static TweakEngine MakeEngine(Func<(bool Ok, string Message)> creator, string tmp) =>
        new(new OperationLogger(Path.Combine(tmp, "logs")), new BackupManager(Path.Combine(tmp, "backups")),
            HellahOS.Core.SystemInfo.SystemEnvironment.Detect(), creator);

    [Fact]
    public void AdvancedTweak_CreatesRestorePointOnlyOncePerSession()
    {
        CleanupKey();
        int calls = 0;
        var engine = MakeEngine(() => { calls++; return (true, "ok"); }, _tmpDir);

        engine.Apply(MakeTweak(SafetyLevel.Advanced, "A1"));
        engine.Apply(MakeTweak(SafetyLevel.Advanced, "A2"));

        Assert.Equal(1, calls);
    }

    [Fact]
    public void SafeTweak_DoesNotCreateRestorePoint()
    {
        CleanupKey();
        int calls = 0;
        var engine = MakeEngine(() => { calls++; return (true, "ok"); }, _tmpDir);

        engine.Apply(MakeTweak(SafetyLevel.Safe, "S1"));

        Assert.Equal(0, calls);
    }

    [Fact]
    public void RestorePointFailure_DoesNotBlockTweak()
    {
        CleanupKey();
        var engine = MakeEngine(() => throw new InvalidOperationException("boom"), _tmpDir);
        var tweak = MakeTweak(SafetyLevel.Advanced, "F1");

        var result = engine.Apply(tweak);

        Assert.Equal(TweakState.Applied, result.State);
        Assert.Equal(1, Convert.ToInt32(Registry.CurrentUser.OpenSubKey(KeyRoot)!.GetValue("F1")));
    }
}
