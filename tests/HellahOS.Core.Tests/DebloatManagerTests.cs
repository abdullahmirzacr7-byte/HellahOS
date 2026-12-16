using HellahOS.Core.Debloat;
using Xunit;

namespace HellahOS.Core.Tests;

/// <summary>اختبارات خطة التنظيف: المستويات متراكبة، كل معرف موجود، ولا نمط يطابق حزمة محمية.</summary>
public class DebloatManagerTests
{
    /// <summary>حزم لا يُمسها أي مستوى أبدًا (القسم 14 + قائمة الدليل المرجعي).</summary>
    static readonly string[] ProtectedPackages =
    [
        "Microsoft.WindowsStore", "Microsoft.GamingApp", "Microsoft.Xbox",
        "Microsoft.XboxGamingOverlay", "Microsoft.GamingServices",
        "Microsoft.MicrosoftEdge", "Microsoft.OneDrive", "Microsoft.Windows.Photos",
        "Microsoft.WindowsCalculator", "Microsoft.WindowsNotepad", "Microsoft.Paint",
        "Microsoft.ScreenSketch", "Microsoft.WindowsCamera", "Microsoft.ZuneMusic",
        "Microsoft.WindowsTerminal", "Microsoft.SecHealthUI", "Microsoft.WindowsUpdate",
    ];

    [Fact]
    public void Presets_AreNestedSupersets()
    {
        var basic = DebloatManager.Plan(DebloatPreset.Basic);
        var standard = DebloatManager.Plan(DebloatPreset.Standard);
        var full = DebloatManager.Plan(DebloatPreset.Full);

        var basicIds = basic.Tweaks.Select(t => t.Id).ToHashSet();
        var standardIds = standard.Tweaks.Select(t => t.Id).ToHashSet();
        var fullIds = full.Tweaks.Select(t => t.Id).ToHashSet();

        Assert.True(basicIds.IsSubsetOf(standardIds), "الأساسي جزء من القياسي");
        Assert.True(standardIds.IsSubsetOf(fullIds), "القياسي جزء من الكامل");
        Assert.Equal(0, basic.AppPatterns.Count);
        Assert.True(standard.AppPatterns.Count >= 60, $"قياسي: {standard.AppPatterns.Count} نمط");
        Assert.True(full.AppPatterns.Count >= 90, $"كامل: {full.AppPatterns.Count} نمط");
    }

    [Fact]
    public void Plan_TweaksAllExist_NoDuplicates()
    {
        foreach (var preset in Enum.GetValues<DebloatPreset>())
        {
            var plan = DebloatManager.Plan(preset);
            Assert.All(plan.Tweaks, t => Assert.False(string.IsNullOrWhiteSpace(t.Id)));
            Assert.All(plan.Tweaks, t => Assert.False(string.IsNullOrWhiteSpace(t.Name)));
            var ids = plan.Tweaks.Select(t => t.Id).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
        }
    }

    [Fact]
    public void AppPatterns_NeverMatchProtectedPackages()
    {
        var allPatterns = DebloatManager.StandardAppPatterns
            .Concat(DebloatManager.FullExtraAppPatterns).ToList();
        foreach (var pkg in ProtectedPackages)
            foreach (var pattern in allPatterns)
                Assert.False(pkg.Contains(pattern, StringComparison.OrdinalIgnoreCase),
                    $"النمط «{pattern}» يطابق حزمة محمية: {pkg}");
    }
}
