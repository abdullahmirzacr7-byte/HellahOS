using System.Text.Json;
using HellahOS.Core.Models;

namespace HellahOS.Core.Logging;

/// <summary>سجل العمليات (القسم 12): التاريخ والوقت، التعديل، الإعداد قبل/بعد، الحالة، الأخطاء.</summary>
public sealed record LogEntry(
    DateTime Timestamp,
    string TweakId,
    string TweakName,
    string Action,          // Apply / Revert / Verify / Error
    string? PreviousValue,
    string? NewValue,
    string Status,          // نجاح / فشل
    string? ErrorDetails,
    string? RestoredFrom    // مرجع للنسخة الاحتياطية المستخدمة
);

public sealed class OperationLogger
{
    readonly string _logDir;
    static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = false };

    // قفل ثابت مشترك بين كل نسخ السجل: صفحات متعددة تنشئ كل منها محركًا ومسجّلًا خاصًا بها،
    // وكلها تكتب نفس ملف اليوم. القفل لكل نسخة (lock(this)) سمح بكتابة متزامنة لنفس الملف
    // → IOException توقف عملية التطبيق/التراجع بأكملها (سبب أعطال معروف).
    static readonly object FileLock = new();

    public OperationLogger(string? logDir = null)
    {
        _logDir = logDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HellahOS", "logs");
        Directory.CreateDirectory(_logDir);
    }

    string LogFile => Path.Combine(_logDir, $"hellahos-{DateTime.Now:yyyy-MM-dd}.jsonl");

    public void Write(LogEntry entry)
    {
        // فشل التسجيل لا يوقف عملية التطبيق/التراجع أبدًا — السجل إثرائي وليس حرجًا.
        try
        {
            lock (FileLock) File.AppendAllText(LogFile, JsonSerializer.Serialize(entry, JsonOpts) + Environment.NewLine);
        }
        catch { /* تجاهل أخطاء كتابة السجل */ }
    }

    public void Write(string tweakId, string tweakName, string action, TweakState status,
        string? prev = null, string? next = null, string? error = null, string? restoredFrom = null) =>
        Write(new LogEntry(DateTime.Now, tweakId, tweakName, action, prev, next, status.ToString(), error, restoredFrom));

    /// <summary>قراءة السجلات (كلها أو آخر N يومًا) للعرض والبحث والتصدير.</summary>
    public IReadOnlyList<LogEntry> ReadAll(int lastDays = 30)
    {
        var entries = new List<LogEntry>();
        lock (FileLock) // قراءة متزامنة أثناء كتابة محرك آخر كانت ترمي IOException وتفرّغ لوحة التحكم
        {
            foreach (var file in Directory.EnumerateFiles(_logDir, "hellahos-*.jsonl").OrderByDescending(f => f))
            {
                foreach (var line in File.ReadLines(file))
                    if (!string.IsNullOrWhiteSpace(line))
                        try { entries.Add(JsonSerializer.Deserialize<LogEntry>(line, JsonOpts)!); } catch { /* تجاهل الأسطر التالفة */ }
                if ((DateTime.Now - File.GetCreationTime(file)).TotalDays > lastDays) break;
            }
        }
        return entries;
    }

    public string ExportTo(string destinationFile)
    {
        var entries = ReadAll(int.MaxValue);
        File.WriteAllText(destinationFile, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
        return destinationFile;
    }

    public void Clear()
    {
        lock (FileLock)
        {
            foreach (var f in Directory.EnumerateFiles(_logDir, "hellahos-*.jsonl")) File.Delete(f);
        }
    }
}
