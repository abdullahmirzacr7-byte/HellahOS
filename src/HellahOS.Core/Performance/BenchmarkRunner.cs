using System.Diagnostics;
using System.Management;

namespace HellahOS.Core.Performance;

/// <summary>لقطة قياس: حمل المعالج، الذاكرة المتاحة، وزمن استجابة القرص.</summary>
public record BenchmarkResult(double CpuLoadPct, double RamAvailableMb, double DiskMs, DateTime TakenAt);

/// <summary>سطر مقارنة قبل/بعد مع نسبة التحسن (قيمة موجبة = تحسن).</summary>
public record BenchmarkRow(string Label, string Before, string After, double? ImprovementPct, string Note);

/// <summary>
/// قياس أداء حقيقي قبل وبعد التعديلات: ثلاث قياسات فعلية (معالج/ذاكرة/قرص) بلا أي محاكاة.
/// القياسات لحظية وتتأثر بحمل الجهاز الحالي — تُعرض دائمًا مع وقت أخذها.
/// </summary>
public static class BenchmarkRunner
{
    /// <summary>قياس كامل — يستغرق ثوانٍ قليلة ويجب استدعاؤه خارج خيط الواجهة.</summary>
    public static BenchmarkResult Run()
    {
        var cpu = SampleCpuLoad();
        var ram = ReadRamAvailableMb();
        var disk = MeasureDiskResponseMs();
        return new BenchmarkResult(cpu, ram, disk, DateTime.Now);
    }

    /// <summary>متوسط حمل المعالج من 3 قراءات متباعدة — أدق من قراءة واحدة.</summary>
    static double SampleCpuLoad()
    {
        var samples = new List<double>();
        for (int i = 0; i < 3; i++)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT LoadPercentage FROM Win32_Processor");
                foreach (var o in searcher.Get())
                {
                    if (o["LoadPercentage"] is int v) { samples.Add(v); break; }
                }
            }
            catch { }
            if (i < 2) Thread.Sleep(400);
        }
        return samples.Count > 0 ? samples.Average() : 0;
    }

    static double ReadRamAvailableMb()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT FreePhysicalMemory FROM Win32_OperatingSystem");
            foreach (var o in searcher.Get())
            {
                if (o["FreePhysicalMemory"] is ulong kb) return kb / 1024.0;
            }
        }
        catch { }
        return 0;
    }

    /// <summary>زمن كتابة وقراءة ملف 8MB في مجلد المستخدم المؤقت — مقياس استجابة حقيقي للقرص.</summary>
    static double MeasureDiskResponseMs()
    {
        var path = Path.Combine(Path.GetTempPath(), "HellahOS-bench.tmp");
        const int size = 8 * 1024 * 1024;
        var buffer = new byte[size];
        Array.Fill(buffer, (byte)0xA5);
        try
        {
            var sw = Stopwatch.StartNew();
            File.WriteAllBytes(path, buffer);
            using var f = File.OpenRead(path);
            var readBack = new byte[size];
            f.ReadExactly(readBack);
            sw.Stop();
            return Math.Round(sw.Elapsed.TotalMilliseconds, 1);
        }
        catch
        {
            return -1; // تعذر القياس (قرص مشغول/محجوز) — يظهر «—» في المقارنة
        }
        finally
        {
            try { File.Delete(path); } catch { }
        }
    }
}

/// <summary>مقارنة قبل/بعد: لكل مقياس اتجاه الأفضل ونسبة التحسن.</summary>
public static class BenchmarkCompare
{
    public static List<BenchmarkRow> Rows(BenchmarkResult? before, BenchmarkResult after)
    {
        var rows = new List<BenchmarkRow>();
        if (before is null)
        {
            rows.Add(new BenchmarkRow("حمل المعالج", "—", $"{after.CpuLoadPct:N0}%", null, "لا يوجد قياس «قبل» للمقارنة"));
            rows.Add(new BenchmarkRow("الذاكرة المتاحة", "—", $"{after.RamAvailableMb / 1024:N1} GB", null, ""));
            rows.Add(new BenchmarkRow("استجابة القرص", "—", after.DiskMs < 0 ? "—" : $"{after.DiskMs:N0} ms", null, ""));
            return rows;
        }

        rows.Add(new BenchmarkRow("حمل المعالج",
            $"{before.CpuLoadPct:N0}%", $"{after.CpuLoadPct:N0}%",
            Pct(before.CpuLoadPct, after.CpuLoadPct, higherBetter: false),
            "أقل = أفضل (قياس لحظي يتأثر بحمل الجهاز)"));
        rows.Add(new BenchmarkRow("الذاكرة المتاحة",
            $"{before.RamAvailableMb / 1024:N1} GB", $"{after.RamAvailableMb / 1024:N1} GB",
            Pct(before.RamAvailableMb, after.RamAvailableMb, higherBetter: true),
            "أكثر = أفضل"));
        rows.Add(new BenchmarkRow("استجابة القرص",
            before.DiskMs < 0 ? "—" : $"{before.DiskMs:N0} ms",
            after.DiskMs < 0 ? "—" : $"{after.DiskMs:N0} ms",
            before.DiskMs < 0 || after.DiskMs < 0 ? null : Pct(before.DiskMs, after.DiskMs, higherBetter: false),
            "أقل = أفضل (كتابة وقراءة 8MB)"));
        return rows;
    }

    /// <summary>نسبة التحسن: موجبة = تحسن. للقسم الصفري تُعاد null بدل قسمة على صفر.</summary>
    public static double? Pct(double before, double after, bool higherBetter)
    {
        if (before <= 0) return null;
        var change = (after - before) / before * 100.0;
        return Math.Round(higherBetter ? change : -change, 1);
    }
}
