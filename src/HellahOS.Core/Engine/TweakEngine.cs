using HellahOS.Core.Backup;
using HellahOS.Core.Logging;
using HellahOS.Core.Models;
using HellahOS.Core.SystemInfo;

namespace HellahOS.Core.Engine;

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

    public TweakEngine(OperationLogger? logger = null, BackupManager? backup = null, SystemEnvironment? env = null)
    {
        _logger = logger ?? new OperationLogger();
        _backup = backup ?? new BackupManager();
        _env = env ?? SystemEnvironment.Detect();
    }

    public SystemEnvironment Environment => _env;

    /// <summary>خطوة 1-4: فحص حالة تعديل دون تنفيذ.</summary>
    public TweakState Inspect(TweakDefinition tweak)
    {
        if (!tweak.IsSupported(_env)) return TweakState.Unsupported;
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

    TweakResult LogAndReturn(TweakDefinition tweak, string action, TweakResult result)
    {
        _logger.Write(tweak.Id, tweak.Name, action, result.State, error: result.Message);
        return result;
    }
}
