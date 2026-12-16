using HellahOS.Core.Performance;
using HellahOS.Core.Update;
using Xunit;

namespace HellahOS.Core.Tests;

/// <summary>اختبارات القياس والمقارنة ومقارنة الإصدارات — بلا شبكة وبلا WMI.</summary>
public class BenchmarkAndUpdateTests
{
    // ===== BenchmarkCompare =====

    [Fact]
    public void Pct_LowerIsBetter_PositiveWhenDecreased()
    {
        Assert.Equal(50.0, BenchmarkCompare.Pct(20, 10, higherBetter: false));
        Assert.Equal(-100.0, BenchmarkCompare.Pct(10, 20, higherBetter: false)); // 10 إلى 20 = تدهور 100%
        Assert.Null(BenchmarkCompare.Pct(0, 10, higherBetter: false));
    }

    [Fact]
    public void Pct_HigherIsBetter_PositiveWhenIncreased()
    {
        Assert.Equal(100.0, BenchmarkCompare.Pct(4096, 8192, higherBetter: true));
        Assert.Equal(-50.0, BenchmarkCompare.Pct(8192, 4096, higherBetter: true));
    }

    [Fact]
    public void Rows_WithBefore_ShowsThreeRowsWithPercentages()
    {
        var before = new BenchmarkResult(20, 4096, 100, DateTime.Now.AddMinutes(-5));
        var after = new BenchmarkResult(10, 6144, 60, DateTime.Now);
        var rows = BenchmarkCompare.Rows(before, after);

        Assert.Equal(3, rows.Count);
        Assert.Contains(rows, r => r.Label.Contains("المعالج") && r.ImprovementPct == 50.0);
        Assert.Contains(rows, r => r.Label.Contains("الذاكرة") && r.ImprovementPct == 50.0);
        Assert.Contains(rows, r => r.Label.Contains("القرص") && r.ImprovementPct == 40.0);
    }

    [Fact]
    public void Rows_WithoutBefore_MarksAllAsNoBaseline()
    {
        var rows = BenchmarkCompare.Rows(null, new BenchmarkResult(5, 2048, 50, DateTime.Now));
        Assert.Equal(3, rows.Count);
        Assert.All(rows, r => Assert.Null(r.ImprovementPct));
    }

    [Fact]
    public void Rows_InvalidDiskMeasurement_ShowsDashWithoutPercent()
    {
        var before = new BenchmarkResult(5, 2048, 50, DateTime.Now);
        var after = new BenchmarkResult(5, 2048, -1, DateTime.Now);
        var disk = BenchmarkCompare.Rows(before, after).Single(r => r.Label.Contains("القرص"));
        Assert.Null(disk.ImprovementPct);
    }

    // ===== UpdateChecker.IsNewer =====

    [Theory]
    [InlineData("1.0.0", "v1.0.1", true)]
    [InlineData("1.0.0", "1.1.0", true)]
    [InlineData("1.0.0", "2.0.0", true)]
    [InlineData("1.0.0", "v1.0.0", false)]       // نفس الإصدار
    [InlineData("1.0.1", "1.0.0", false)]        // أقدم
    [InlineData("1.0.0", "1.0.0-beta", false)]   // لاحقة لا تجعله أحدث
    [InlineData("1.0.0", "ليس-رقمًا", false)]    // غير قابل للتحليل
    public void IsNewer_Cases(string current, string available, bool expected) =>
        Assert.Equal(expected, UpdateChecker.IsNewer(current, available));

    [Fact]
    public void CurrentVersion_IsParsableThreePart()
    {
        var v = UpdateChecker.ParseVersion(UpdateChecker.CurrentVersion);
        Assert.NotNull(v);
        Assert.Equal(3, v!.Revision == -1 ? 3 : 4); // شكل رئيسي.فرعي.بناء على الأقل
    }
}
