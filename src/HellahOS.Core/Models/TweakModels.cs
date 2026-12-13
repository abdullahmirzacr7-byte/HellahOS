using Microsoft.Win32;

namespace HellahOS.Core.Models;

/// <summary>مستوى أمان التعديل (القسم 5 من الوثيقة).</summary>
public enum SafetyLevel
{
    /// <summary>آمن — منخفض الخطورة، قابل للتراجع بسهولة.</summary>
    Safe,
    /// <summary>متوسط — قد يؤثر في سلوك Windows، يحتاج شرحًا واضحًا.</summary>
    Moderate,
    /// <summary>متقدم — تعديلات Registry/Services، تتطلب نسخًا احتياطيًا وتأكيدًا.</summary>
    Advanced
}

/// <summary>حالة التعديل (القسم 6 من الوثيقة).</summary>
public enum TweakState
{
    NotApplied,
    Applied,
    PartiallyApplied,
    Failed,
    RequiresRestart,
    ModifiedExternally,
    Unsupported
}

/// <summary>تصنيف قائمة التعديلات (القسم الجانبي).</summary>
public enum TweakCategory
{
    Performance,
    Gaming,
    Privacy,
    Customization,
    Services
}

/// <summary>نتيجة تنفيذ عملية على تعديل.</summary>
public record TweakResult(TweakState State, string Message, object? PreviousValue = null, object? NewValue = null)
{
    public bool Success => State is TweakState.Applied or TweakState.RequiresRestart or TweakState.NotApplied; // NotApplied = نجاح عند التراجع
}

/// <summary>
/// التعريف الأساسي لأي تعديل — كل تعديل يحدد بياناته الوصفية (القسم 5)
/// وكيفية التطبيق والتراجع والتحقق (القسم 6).
/// </summary>
public abstract class TweakDefinition
{
    // ===== المعلومات الوصفية المطلوبة لكل Tweak (القسم 5) =====
    public virtual string Id { get; set; } = "Id";
    public virtual string Name { get; set; } = "Name";
    public virtual string Description { get; set; } = "Description";
    public virtual TweakCategory Category { get; set; } = TweakCategory.Performance;
    public virtual SafetyLevel Safety { get; set; } = SafetyLevel.Safe;
    public virtual string DefaultValue { get; set; } = "DefaultValue";      // القيمة الافتراضية (وصف نصي)
    public virtual string RecommendedValue { get; set; } = "RecommendedValue"; // القيمة المقترحة
    public virtual bool RequiresAdmin { get; set; } = false;
    public virtual bool RequiresRestart { get; set; } = false;
    public virtual bool IsRevertible { get; set; } = true;

    /// <summary>أرقام Build المدعومة؛ null = كل الإصدارات المدعومة من التطبيق.</summary>
    public virtual (int Min, int Max)? SupportedBuilds { get; } = null;

    /// <summary>التحقق من توافق التعديل مع النظام (القسم 7).</summary>
    public virtual bool IsSupported(SystemInfo.SystemEnvironment env) =>
        SupportedBuilds is null || (env.Build >= SupportedBuilds.Value.Min && env.Build <= SupportedBuilds.Value.Max);

    /// <summary>قراءة الحالة الحالية: هل التعديل مطبق؟</summary>
    public abstract TweakState GetCurrentState(SystemInfo.SystemEnvironment env);

    /// <summary>تنفيذ التعديل. تعيد القيمة السابقة إن أمكن.</summary>
    public abstract TweakResult Apply(SystemInfo.SystemEnvironment env);

    /// <summary>التراجع عن التعديل واستعادة الحالة الأصلية.</summary>
    public abstract TweakResult Revert(SystemInfo.SystemEnvironment env, object? savedPreviousValue = null);
}

/// <summary>
/// تعديل يعتمد على قيمة Registry واحدة (القسم 8: مسار المفتاح، الاسم، النوع، القيمة قبل/بعد).
/// </summary>
public class RegistryTweak : TweakDefinition
{
    public virtual RegistryKey? RootKey { get; set; }        // HKCU / HKLM
    public virtual string? KeyPath { get; set; }             // مسار المفتاح بدقة
    public virtual string? ValueName { get; set; }            // اسم القيمة
    public virtual RegistryValueKind? ValueKind { get; set; } // نوع القيمة
    public virtual object? Recommended { get; set; }         // القيمة المقترحة
    public virtual object? Default { get; set; }              // القيمة الافتراضية لـ Windows (null = غير موجودة)

    RegistryKey OpenKey(bool writable)
    {
        var root = RootKey!;
        return writable ? root.CreateSubKey(KeyPath) : root.OpenSubKey(KeyPath);
    }

    public override TweakState GetCurrentState(SystemInfo.SystemEnvironment env)
    {
        using var key = RootKey.OpenSubKey(KeyPath);
        if (key is null) return Default is null ? TweakState.Applied : TweakState.NotApplied;
        var current = key.GetValue(ValueName, Default);
        return Equals(current, Recommended) ? TweakState.Applied : TweakState.NotApplied;
    }

    public override TweakResult Apply(SystemInfo.SystemEnvironment env)
    {
        object? previous;
        using (var read = RootKey.OpenSubKey(KeyPath))
            previous = read?.GetValue(ValueName, Default);

        using (var key = OpenKey(writable: true))
        {
            if (key is null) return new TweakResult(TweakState.Failed, $"تعذر فتح مفتاح السجل: {RootKey.Name}\\{KeyPath}");
            key.SetValue(ValueName!, Recommended!, ValueKind!.Value);
        }
        return new TweakResult(RequiresRestart ? TweakState.RequiresRestart : TweakState.Applied,
            "تم تطبيق التعديل بنجاح.", previous, Recommended);
    }

    public override TweakResult Revert(SystemInfo.SystemEnvironment env, object? savedPreviousValue = null)
    {
        var target = savedPreviousValue ?? Default;
        using (var key = OpenKey(writable: true))
        {
            if (key is null) return new TweakResult(TweakState.Failed, "تعذر فتح مفتاح السجل للتراجع.");
            if (target is null) key.DeleteValue(ValueName, throwOnMissingValue: false);
            else key.SetValue(ValueName!, target, ValueKind!.Value);
        }
        return new TweakResult(TweakState.NotApplied, "تم التراجع عن التعديل واستعادة الإعداد السابق.");
    }
}
