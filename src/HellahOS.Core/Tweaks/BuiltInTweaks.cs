using HellahOS.Core.Models;

namespace HellahOS.Core.Tweaks;

/// <summary>
/// المكتبة المدمجة للتعديلات — نقطة الدخول الوحيدة للتطبيق والاختبارات.
/// التعديلات مرتبة في مجلدات حسب الفئة (Performance / Gaming / Privacy / Customization / Services).
/// وثائق المكتبات الأصلية (مصادر الحزم) في PROVENANCE.md.
/// ملاحظة أمنية: لا يوجد هنا أي تعديل يمس Defender أو Firewall أو خدمات الحماية (القسم 14).
/// </summary>
public static class BuiltInTweaks
{
    /// <summary>كل التعديلات المتاحة في التطبيق.</summary>
    public static IReadOnlyList<TweakDefinition> Everything() =>
    [
        .. PerformanceTweaks.All(),
        .. GamingTweaks.All(),
        .. PrivacyTweaks.All(),
        .. CustomizationTweaks.All(),
        .. ServicesTweaks.All(),
        new GpuMsiModeTweak(),
    ];
}
