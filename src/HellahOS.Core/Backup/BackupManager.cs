using System.Text.Json;

namespace HellahOS.Core.Backup;

/// <summary>نسخة احتياطية للقيمة الأصلية قبل التعديل (القسم 8 من الوثيقة: حفظ القيم الأصلية).</summary>
public sealed record TweakBackup(
    string TweakId,
    DateTime CreatedAt,
    string Kind,              // Registry / Service / PowerPlan / Other
    string? KeyPath,          // للمفاتيح: المسار الكامل
    string? ValueName,
    string? PreviousValue,    // JSON-serialized؛ null = القيمة لم تكن موجودة
    string? ValueType
);

/// <summary>
/// مدير النسخ الاحتياطية: يحفظ الحالة الأصلية قبل كل تعديل قبل التنفيذ (خطوة 5 من محرك التعديلات)
/// ويتيح للـ Revert استخدام القيمة المحفوظة بدل الافتراضية العامة.
/// </summary>
public sealed class BackupManager
{
    readonly string _backupDir;
    static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    // قفل ثابت مشترك بين كل النسخ: كل صفحة تنشئ محركها وBackupManager الخاص بها،
    // وكلها تقرأ/تكتب نفس tweaks-backup.json. القفل لكل نسخة (lock(this)) سمح بقراءة-تعديل-كتابة
    // متزامنة → ضياع نسخة أصلية (يعني تعذر التراجع) أو IOException.
    static readonly object FileLock = new();

    public BackupManager(string? backupDir = null)
    {
        _backupDir = backupDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HellahOS", "backups");
        Directory.CreateDirectory(_backupDir);
    }

    string BackupFile => Path.Combine(_backupDir, "tweaks-backup.json");

    Dictionary<string, TweakBackup> Load()
    {
        if (!File.Exists(BackupFile)) return new();
        try { return JsonSerializer.Deserialize<Dictionary<string, TweakBackup>>(File.ReadAllText(BackupFile), JsonOpts) ?? new(); }
        catch { return new(); } // ملف تالف = ابدأ من جديد بدل الانهيار
    }

    void Save(Dictionary<string, TweakBackup> data) =>
        File.WriteAllText(BackupFile, JsonSerializer.Serialize(data, JsonOpts));

    /// <summary>حفظ الحالة الأصلية لتعديل (يُستدعى قبل التطبيق). يعيد false إذا كانت هناك نسخة سابقة بنفس المعرف.</summary>
    public bool SaveOriginal(string tweakId, TweakBackup backup)
    {
        lock (FileLock)
        {
            var data = Load();
            if (data.ContainsKey(tweakId)) return false; // لا تستبدل نسخة احتياطية أصلية أقدم
            data[tweakId] = backup;
            Save(data);
            return true;
        }
    }

    public TweakBackup? GetOriginal(string tweakId)
    {
        lock (FileLock) return Load().TryGetValue(tweakId, out var b) ? b : null;
    }

    /// <summary>حذف النسخة الاحتياطية بعد تراجع ناجح (لا داعي للاحتفاظ بها).</summary>
    public void RemoveOriginal(string tweakId)
    {
        lock (FileLock)
        {
            var data = Load();
            if (data.Remove(tweakId)) Save(data);
        }
    }

    public IReadOnlyDictionary<string, TweakBackup> GetAll()
    {
        lock (FileLock) return Load();
    }

    public string ExportTo(string destinationFile)
    {
        lock (FileLock) File.Copy(BackupFile, destinationFile, overwrite: true);
        return destinationFile;
    }
}
