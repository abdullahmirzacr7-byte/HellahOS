using HellahOS.Core.Backup;
using HellahOS.Core.Engine;
using HellahOS.Core.Logging;
using HellahOS.Core.Models;
using HellahOS.Core.Tweaks;
using Microsoft.Win32;
using Xunit;

namespace HellahOS.Core.Tests;

/// <summary>
/// اختبارات مكتبة التعديلات — تتحقق من الـ metadata (القسم 5) والقواعد الأمنية (القسم 14)
/// ودورة تطبيق/تراجع كاملة على مفتاح وهمي تحت HKCU\SOFTWARE\HellahOS\Tests فقط.
/// </summary>
public class LibraryTests : IDisposable
{
    // شجرة مستقلة عن EngineTests حتى لا تتضارب الاختبارات المتوازية على نفس المفاتيح
    const string DummyRoot = @"SOFTWARE\HellahOS\TestsLibrary";
    const string DummyPath = DummyRoot + @"\SynezCycle";

    readonly string _tmpDir;
    readonly OperationLogger _logger;
    readonly BackupManager _backup;
    readonly TweakEngine _engine;

    public LibraryTests()
    {
        _tmpDir = Path.Combine(Path.GetTempPath(), "hellahos-tests-" + Guid.NewGuid().ToString("N"));
        _logger = new OperationLogger(Path.Combine(_tmpDir, "logs"));
        _backup = new BackupManager(Path.Combine(_tmpDir, "backups"));
        _engine = new TweakEngine(_logger, _backup, HellahOS.Core.SystemInfo.SystemEnvironment.Detect());
        CleanupKey();
    }

    static void CleanupKey() =>
        Registry.CurrentUser.DeleteSubKeyTree(DummyRoot, throwOnMissingSubKey: false);

    public void Dispose()
    {
        CleanupKey();
        if (Directory.Exists(_tmpDir)) Directory.Delete(_tmpDir, recursive: true);
    }

    [Fact]
    public void CuratedLibraries_ArePartOfEverything()
    {
        var all = BuiltInTweaks.Everything();
        // Synez (المكتبة 3)
        Assert.Contains(all, t => t.Id == "cpu.priority.win32separation");
        Assert.Contains(all, t => t.Id == "services.diagtrack.disable");
        Assert.Contains(all, t => t.Id == "kernel.timerresolution.global");
        // Aziz (المكتبة 4)
        Assert.Contains(all, t => t.Id == "keyboard.delay.zero");
        Assert.Contains(all, t => t.Id == "usb.selectivesuspend.disable");
        Assert.Contains(all, t => t.Id == "privacy.location.deny");

        var expected =
            BuiltInTweaks.All().Count + TweaksLibrary2.All().Count +
            TweaksLibrary3.All().Count + TweaksLibrary4.All().Count + 1; // +GpuMsiModeTweak
        Assert.Equal(expected, all.Count);
    }

    [Fact]
    public void AllTweaks_HaveUniqueIds()
    {
        var ids = BuiltInTweaks.Everything().Select(t => t.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void AllTweaks_HaveCompleteSection5Metadata()
    {
        foreach (var t in BuiltInTweaks.Everything())
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Id), $"Id ناقص في {t.Name}");
            Assert.False(string.IsNullOrWhiteSpace(t.Name), $"Name ناقص في {t.Id}");
            Assert.True(t.Description.Length >= 20, $"Description قصيرة جدًا في {t.Id}");
            Assert.False(string.IsNullOrWhiteSpace(t.DefaultValue), $"DefaultValue ناقص في {t.Id}");
            Assert.False(string.IsNullOrWhiteSpace(t.RecommendedValue), $"RecommendedValue ناقص في {t.Id}");
        }
    }

    /// <summary>القسم 14: لا يُقبل أي تعديل يمس Defender أو Firewall أو UAC أو BitLocker.</summary>
    [Fact]
    public void AllTweaks_NeverTouchForbiddenTargets()
    {
        string[] forbidden =
        [
            "Windows Defender", "SecurityHealthService", "WinDefend", "WdNisSvc",
            "MpsSvc", // Windows Firewall
            "Policies\\System", // EnableLUA / UAC
            "BitLocker", "DeviceEncryption",
        ];
        foreach (var t in BuiltInTweaks.Everything().OfType<RegistryTweak>())
        {
            Assert.NotNull(t.KeyPath);
            foreach (var f in forbidden)
                Assert.False(t.KeyPath!.Contains(f, StringComparison.OrdinalIgnoreCase),
                    $"{t.Id} يلمس هدفًا محظورًا: {f} ({t.KeyPath})");
        }
    }

    /// <summary>ضمانة سلبية: حزم Synez الأصلية كانت تحتوي هذه القيم الخطيرة — يجب ألا تظهر في مكتبتنا.</summary>
    [Fact]
    public void SynezLibrary_RejectsDangerousValuesByDesign()
    {
        foreach (var t in TweaksLibrary3.All().Concat(TweaksLibrary4.All()).OfType<RegistryTweak>())
        {
            Assert.NotEqual("EnableLUA", t.ValueName);                 // تعطيل UAC — مرفوض
            Assert.NotEqual("PreventDeviceEncryption", t.ValueName);  // تعطيل BitLocker — مرفوض
            Assert.NotEqual("MSISupported", t.ValueName);             // يقابلها تعديل GpuMsiModeTweak المتقدم
        }
    }

    [Fact]
    public void CuratedTweaks_AreAllRevertible()
    {
        foreach (var t in TweaksLibrary3.All().Concat(TweaksLibrary4.All()))
            Assert.True(t.IsRevertible, $"{t.Id} غير قابل للتراجع");
    }

    /// <summary>دورة تطبيق + تحقق + تراجع كاملة لكل تعديلات المكتبات المنسّقة — على مفتاح وهمي فقط.</summary>
    [Fact]
    public void CuratedTweaks_FullCycleOnDummyKey()
    {
        CleanupKey();
        foreach (var t in TweaksLibrary3.All().Concat(TweaksLibrary4.All()).OfType<RegistryTweak>())
        {
            // تحويل النسخة إلى مفتاح الاختبار الوهمي — نفس النوع والقيم، بدون لمس أي إعداد حقيقي.
            // القيمة الأصلية تُصنع دائمًا مختلفة عن المقترحة، وإلا اعتبر المحرك التعديل
            // «مطبقًا مسبقًا» فلا ينشئ نسخة احتياطية ويصبح اختبار التراجع بلا معنى.
            var originalValue = MakeOriginalDifferentFrom(t.Recommended, t.ValueKind!.Value);
            using (var k = Registry.CurrentUser.CreateSubKey(DummyPath))
                k.SetValue(t.ValueName!, originalValue, t.ValueKind!.Value);

            t.RootKey = Registry.CurrentUser;
            t.KeyPath = DummyPath;
            t.RequiresAdmin = false;   // الاختبار لا يعمل كمسؤول
            t.RequiresRestart = false; // حتى تُرجع Apply حالة Applied لا RequiresRestart

            var apply = _engine.Apply(t);
            Assert.True(apply.Success, $"{t.Id}: فشل التطبيق على المفتاح الوهمي — {apply.Message}");

            using (var k = Registry.CurrentUser.OpenSubKey(DummyPath))
            {
                var actual = k?.GetValue(t.ValueName);
                Assert.True(EqualValues(actual, t.Recommended),
                    $"{t.Id}: القيمة في السجل ({actual}) لا تساوي المقترحة ({t.Recommended})");
            }

            var revert = _engine.Revert(t);
            Assert.True(revert.Success, $"{t.Id}: فشل التراجع — {revert.Message} (prev={revert.NewValue}({revert.NewValue?.GetType().Name}))");

            using (var k = Registry.CurrentUser.OpenSubKey(DummyPath))
            {
                var after = k?.GetValue(t.ValueName);
                Assert.True(EqualValues(after, originalValue),
                    $"{t.Id}: التراجع لم يستعد القيمة الأصلية ({after}) بدل ({originalValue})");
            }
        }
    }

    /// <summary>قيمة أصلية مضمونة الاختلاف عن المقترحة — لتغطية مسار التطبيق الفعلي وليس «مطبق مسبقًا».</summary>
    static object MakeOriginalDifferentFrom(object? recommended, RegistryValueKind kind)
    {
        if (kind == RegistryValueKind.String)
        {
            var s = (string?)recommended;
            return s == "0" ? "1" : s == "1" ? "0" : (s ?? "") + "_orig";
        }
        var n = Convert.ToInt64(recommended ?? 0);
        return (int)(n == 0 ? 1 : n + 1);
    }

    static bool EqualValues(object? a, object? b) =>
        (a, b) switch
        {
            (null, null) => true,
            (int ia, int ib) => ia == ib,
            (string sa, string sb) => sa == sb,
            (null, _) or (_, null) => false,
            _ => Convert.ToInt64(a) == Convert.ToInt64(b)
        };
}
