using HellahOS.Core.Backup;
using HellahOS.Core.Logging;
using HellahOS.Core.Models;
using HellahOS.Core.SystemInfo;

namespace HellahOS.Core.Engine;

/// <summary>نتيجة تطبيق جماعي لعدة تعديلات.</summary>
public record BatchResult(int Applied, int SkippedAlready, int Unsupported, int Failed, IReadOnlyList<string> Errors)
{
    public string Summary =>
        $"تم التطبيق: {Applied} · مطبق مسبقًا (تخطي): {SkippedAlready} · غير مدعوم: {Unsupported} · فشل: {Failed}" +
        (Errors.Count > 0 ? "\n\nتفاصيل الأخطاء:\n" + string.Join("\n", Errors.Take(5)) : "");
}

/// <summary>
/// المحرك المركزي (القسم 6): يطبق آلية العمل التسع خطوات على كل تعديل:
/// 1) قراءة الحالة الحالية  2) مقارنة  3) تحديد هل هو مطبق  4) فحص التوافق
/// 5) نسخة احتياطية عند الحاجة  6) تنفيذ  7) التحقق من النجاح  8) تسجيل  9) إتاحة التراجع.
/// لا يكرر تنفيذ تعديل مطبق مسبقًا، ولا يعرض نجاحًا قبل التحقق الفعلي (القسم 13).
/// </summary>
public sealed class TweakEngine
{
    readonly OperationLogger _logger;
    readonly BackupManager _backup;
    readonly SystemEnvironment _env;
    readonly Func<(bool Ok, string Message)> _restorePointCreator;
    bool _restorePointAttempted;

    /// <param name="restorePointCreator">إنشاء نقطة الاستعادة قبل أول تعديل عالي الخطورة في الجلسة (افتراضيًا عبر WMI).</param>
    public TweakEngine(OperationLogger? logger = null, BackupManager? backup = null, SystemEnvironment? env = null,
        Func<(bool Ok, string Message)>? restorePointCreator = null)
    {
        _logger = logger ?? new OperationLogger();
        _backup = backup ?? new BackupManager();
        _env = env ?? SystemEnvironment.Detect();
        _restorePointCreator = restorePointCreator ?? (() => new RestorePointManager().CreateRestorePoint());
    }

    /// <summary>
    /// نقطة استعادة تلقائية قبل التعديلات عالية الخطورة (Advanced). تُنشأ مرة واحدة في الجلسة.
    /// الفشل لا يوقف التعديل (Windows يحدّ نقاط الاستعادة بواحدة كل 24 ساعة)، لكنه يُسجَّل بوضوح.
    /// </summary>
    void EnsureRestorePointFor(TweakDefinition tweak)
    {
        if (tweak.Safety != SafetyLevel.Advanced || _restorePointAttempted) return;
        _restorePointAttempted = true;
        try
        {
            var (ok, message) = _restorePointCreator();
            _logger.Write(tweak.Id, tweak.Name, "RestorePoint", ok ? TweakState.Applied : TweakState.Failed,
                error: ok ? null : message);
        }
        catch (Exception ex)
        {
            _logger.Write(tweak.Id, tweak.Name, "RestorePoint", TweakState.Failed, error: ex.Message);
        }
    }

    public SystemEnvironment Environment => _env;

    /// <summary>خطوة 1-4: فحص حالة تعديل دون تنفيذ. لا يرمي استثناء أبدًا —
    /// أي استثناء غير ملقوط هنا يترك صفحة التعديلات على «جارٍ التحميل…» للأبد (تجمّد ظاهري).</summary>
    public TweakState Inspect(TweakDefinition tweak)
    {
        // IsSupported نفسه قد يقرأ السجل/الأجهزة (مثل GpuMsiModeTweak) — خطؤه يعني «غير مدعوم» لا استثناء.
        bool supported;
        try { supported = tweak.IsSupported(_env); }
        catch (Exception ex)
        {
            _logger.Write(tweak.Id, tweak.Name, "Inspect", TweakState.Unsupported, error: ex.Message);
            return TweakState.Unsupported;
        }
        if (!supported) return TweakState.Unsupported;
        if (tweak.RequiresAdmin && !_env.IsAdmin) return TweakState.Unsupported; // مؤقتًا: يتطلب صلاحيات غير متوفرة
        try { return tweak.GetCurrentState(_env); }
        catch (Exception ex)
        {
            _logger.Write(tweak.Id, tweak.Name, "Verify", TweakState.Failed, error: ex.Message);
            return TweakState.Failed;
        }
    }

    /// <summary>تطبيق تعديل — قد يرفض التنفيذ (Unsupported) دون أي تغيير في النظام.</summary>
    public TweakResult Apply(TweakDefinition tweak)
    {
        // خطوة 4: التوافق
        if (!tweak.IsSupported(_env))
            return LogAndReturn(tweak, "Apply", new TweakResult(TweakState.Unsupported, "التعديل غير مدعوم على هذا النظام."));

        if (tweak.RequiresAdmin && !_env.IsAdmin)
            return LogAndReturn(tweak, "Apply", new TweakResult(TweakState.Unsupported, "هذا التعديل يتطلب صلاحيات المسؤول."));

        // خطوات 1-3: الحالة الحالية — تجنب التكرار
        var state = Inspect(tweak);
        if (state is TweakState.Applied)
            return LogAndReturn(tweak, "Apply", new TweakResult(TweakState.Applied, "التعديل مطبق بالفعل — لم يُنفّذ شيء."));

        // خطوة 4.5: نقطة استعادة للتعديلات عالية الخطورة قبل أي تغيير
        if (state == TweakState.NotApplied)
            EnsureRestorePointFor(tweak);

        // خطوة 5: نسخة احتياطية (فقط للتعديلات القابلة للتراجع)
        if (tweak.IsRevertible && state == TweakState.NotApplied)
            CreateBackup(tweak);

        // خطوة 6: تنفيذ
        TweakResult result;
        try { result = tweak.Apply(_env); }
        catch (Exception ex) { result = new TweakResult(TweakState.Failed, ex.Message); }

        // خطوة 7: التحقق الفعلي — لا نجاح بلا تحقق
        if (result.State is TweakState.Applied or TweakState.RequiresRestart)
        {
            var verified = tweak.GetCurrentState(_env);
            if (verified != TweakState.Applied && verified != TweakState.RequiresRestart)
                result = result with { State = TweakState.PartiallyApplied,
                    Message = "فشل التحقق بعد التنفيذ — قد يكون التعديل مطبقًا جزئيًا." };
        }

        // خطوة 8: التسجيل
        _logger.Write(tweak.Id, tweak.Name, "Apply", result.State,
            prev: result.PreviousValue?.ToString(), next: result.NewValue?.ToString(),
            error: result.State is TweakState.Failed or TweakState.PartiallyApplied ? result.Message : null);

        return result;
    }

    /// <summary>التراجع عن تعديل باستخدام القيمة الأصلية المحفوظة إن وجدت.</summary>
    public TweakResult Revert(TweakDefinition tweak)
    {
        if (!tweak.IsRevertible)
            return LogAndReturn(tweak, "Revert", new TweakResult(TweakState.Failed, "هذا التعديل غير قابل للتراجع."));

        var saved = _backup.GetOriginal(tweak.Id);
        object? previous = null;
        if (saved?.PreviousValue is not null)
            previous = FromJson(saved.PreviousValue);

        TweakResult result;
        try { result = tweak.Revert(_env, previous); }
        catch (Exception ex) { result = new TweakResult(TweakState.Failed, ex.Message); }

        if (result.Success && saved is not null) _backup.RemoveOriginal(tweak.Id);

        _logger.Write(tweak.Id, tweak.Name, "Revert", result.State,
            prev: null, next: previous?.ToString(),
            error: result.State is TweakState.Failed ? result.Message : null,
            restoredFrom: saved?.CreatedAt.ToString("O"));

        return result;
    }

    /// <summary>تحويل القيمة المحفوظة من JSON إلى قيمة Registry صالحة (int/string/bytes...) — JsonElement الخام لا يصلح لـ SetValue.</summary>
    static object? FromJson(string json)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var el = doc.RootElement;
            return el.ValueKind switch
            {
                System.Text.Json.JsonValueKind.Number => el.TryGetInt32(out var i) ? i
                    : el.TryGetInt64(out var l) ? l : el.GetDouble(),
                System.Text.Json.JsonValueKind.String => el.GetString()!,
                System.Text.Json.JsonValueKind.True => true,
                System.Text.Json.JsonValueKind.False => false,
                System.Text.Json.JsonValueKind.Null => null,
                _ => null
            };
        }
        catch { return null; }
    }

    /// <summary>
    /// تطبيق مجموعة تعديلات ضمن سقف مستوى أمان محدد (القسم 10 و11):
    /// المستخدم يختار النطاق — الآمنة فقط، أو حتى المتوسطة، أو الكل.
    /// كل تعديل يمر بنفس خطوات المحرك التسع (نسخ احتياطي، تحقق، سجل) ويُتخطى المطبق مسبقًا.
    /// </summary>
    public BatchResult ApplyBatch(IEnumerable<TweakDefinition> tweaks, SafetyLevel maxSafety)
    {
        int applied = 0, skipped = 0, unsupported = 0, failed = 0;
        var errors = new List<string>();

        foreach (var tweak in tweaks.Where(t => t.Safety <= maxSafety))
        {
            var state = Inspect(tweak);
            if (state is TweakState.Applied or TweakState.RequiresRestart) { skipped++; continue; }
            if (state is TweakState.Unsupported) { unsupported++; continue; }

            var result = Apply(tweak);
            if (result.State is TweakState.Applied or TweakState.RequiresRestart) applied++;
            else { failed++; errors.Add($"{tweak.Name}: {result.Message}"); }
        }
        return new BatchResult(applied, skipped, unsupported, failed, errors);
    }

    /// <summary>عدّ التعديلات حسب مستوى الأمان — لعرضه قبل التطبيق (القسم 11: اعرض ما سيتضمنه كل وضع أولًا).</summary>
    public static (int Total, int Safe, int Moderate, int Advanced) CountBySafety(IEnumerable<TweakDefinition> tweaks)
    {
        var list = tweaks.ToList();
        return (list.Count,
            list.Count(t => t.Safety == SafetyLevel.Safe),
            list.Count(t => t.Safety == SafetyLevel.Moderate),
            list.Count(t => t.Safety == SafetyLevel.Advanced));
    }

    void CreateBackup(TweakDefinition tweak)
    {
        try
        {
            if (tweak is RegistryTweak rt)
            {
                using var key = rt.RootKey.OpenSubKey(rt.KeyPath);
                var current = key?.GetValue(rt.ValueName, rt.Default);
                _backup.SaveOriginal(tweak.Id, new TweakBackup(
                    tweak.Id, DateTime.Now, "Registry",
                    $"{rt.RootKey.Name}\\{rt.KeyPath}", rt.ValueName,
                    current is null ? null : System.Text.Json.JsonSerializer.Serialize(current),
                    current?.GetType().Name));
            }
        }
        catch (Exception ex)
        {
            _logger.Write(tweak.Id, tweak.Name, "Backup", TweakState.Failed, error: ex.Message);
        }
    }

    /// <summary>
    /// طبّق مجموعة تعديلات وفق مستوى (Safe/Moderate/Advanced) بضغطة زر.
    /// كل تعديل يمر نفس خطوات المحرك (فحص → نسخة احتياطية → تطبيق → تحقق)،
    /// ما يطبّق متقدمًا ولا يُعدّل Defender/Firewall، والنتائج مجمّعة لكل تعديل.
    /// </summary>
    public ApplyAllResult ApplyAll(IEnumerable<TweakDefinition> tweaks, TweakLevel level)
    {
        var results = new List<(TweakDefinition Tweak, TweakResult Result)>();
        int skipped = 0;
        foreach (var tweak in tweaks)
        {
            if ((int)tweak.Safety > (int)level)
            {
                results.Add((tweak, new TweakResult(TweakState.NotApplied,
                    $"تجاوز مستوى التطبيق ({level}) — لم يُطبّق هذا التعديل.")));
                skipped++;
                continue;
            }
            var result = Apply(tweak);
            results.Add((tweak, result));
        }
        return new ApplyAllResult(results.Count(r => r.Result.State is TweakState.Applied or TweakState.RequiresRestart),
                                skipped, results.Count(r => r.Result.State == TweakState.Failed),
                                results);
    }

    /// <summary>تصفية التعديلات حسب مستوى التطبيق.</summary>
    public static IEnumerable<TweakDefinition> FilterByLevel(IEnumerable<TweakDefinition> tweaks, TweakLevel level) =>
        tweaks.Where(t => (int)t.Safety <= (int)level);

    /// <summary>تطبيق مجمع مع ملخص نصي جاهز للعرض (يستخدمه البودكاست/لوحة التحكم).</summary>
    public BatchApplyResult ApplyBatch(IEnumerable<TweakDefinition> tweaks, TweakLevel level)
    {
        var r = ApplyAll(tweaks, level);
        string summary = $"تم تطبيق {r.Applied} تعديلًا." +
            (r.Skipped > 0 ? $" تجاوز {r.Skipped} تعديلًا حد المستوى المختار." : "") +
            (r.Failed > 0 ? $" فشل {r.Failed} تعديلًا." : "") +
            (r.RequiresRestart > 0 ? " بعض التعديلات تحتاج إعادة تشغيل." : "");
        return new BatchApplyResult(r, summary);
    }

    TweakResult LogAndReturn(TweakDefinition tweak, string action, TweakResult result)
    {
        _logger.Write(tweak.Id, tweak.Name, action, result.State, error: result.Message);
        return result;
    }
}

/// <summary>نتيجة التطبيق المجمع.</summary>
public record ApplyAllResult(int Applied, int Skipped, int Failed, List<(TweakDefinition Tweak, TweakResult Result)> Results)
{
    public int RequiresRestart => Results.Count(r => r.Result.State == TweakState.RequiresRestart);
}

/// <summary>نتيجة التطبيق المجمع مع ملخص نصي.</summary>
public record BatchApplyResult(ApplyAllResult Result, string Summary);
