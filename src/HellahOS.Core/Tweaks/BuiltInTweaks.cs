using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>
/// المكتبة المدمجة للتعديلات — كل تعديل يحمل المواصفات الكاملة من القسم 5.
/// ملاحظة أمنية: لا يوجد هنا أي تعديل يمس Defender أو Firewall أو خدمات الحماية (القسم 14).
/// </summary>
public static class BuiltInTweaks
{
    /// <summary>المكتبة الكاملة: النواة الأصلية + المكتبة الثانية + تعديلات الأجهزة المتقدمة.</summary>
    public static IReadOnlyList<TweakDefinition> Everything() =>
    [
        .. All(),
        .. TweaksLibrary2.All(),
        .. TweaksLibrary3.All(),
        .. TweaksLibrary4.All(),
        new GpuMsiModeTweak(),
    ];

    public static IReadOnlyList<TweakDefinition> All() =>
    [
        // ==================== تحسين الألعاب (4.3) ====================

        new RegistryTweak
        {
            Id = "gaming.gamedvr.background-recording",
            Name = "تعطيل تسجيل الخلفية (Game DVR Background Recording)",
            Description = "يمنع Windows من تسجيل اللعب في الخلفية باستمرار، ما يقلل استهلاك المعالج والقرص أثناء اللعب. لا يؤثر في أداء اللعبة نفسها ولا في captures اليدوية.",
            Category = TweakCategory.Gaming,
            Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)",
            RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR",
            ValueName = "AppCaptureEnabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0,
            Default = 1
        },

        new RegistryTweak
        {
            Id = "gaming.gamebar.show-record-only",
            Name = "تعطيل فتح Xbox Game Bar تلقائيًا",
            Description = "يمنع فتح Game Bar عند الضغط على زر Xbox أو ملء الشاشة في الألعاب. يمكنك فتحها يدويًا إن احتجتها.",
            Category = TweakCategory.Gaming,
            Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)",
            RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\GameBar",
            ValueName = "ShowStartupPanel",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0,
            Default = 1
        },

        // ==================== الخصوصية (4.4) ====================

        new RegistryTweak
        {
            Id = "privacy.telemetry.level",
            Name = "تعيين بيانات التشخيص إلى المستوى المطلوب",
            Description = "يحدد كمية بيانات التشخيص (Telemetry) المرسلة إلى Microsoft. المستوى 0 = أساسي (Required فقط). لا يعطّل خدمات الحماية ولا Windows Update.",
            Category = TweakCategory.Privacy,
            Safety = SafetyLevel.Moderate,
            DefaultValue = "1 (Basic) أو أعلى",
            RecommendedValue = "0 (Required)",
            RequiresAdmin = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection",
            ValueName = "AllowTelemetry",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0
        },

        new RegistryTweak
        {
            Id = "privacy.ads.advertising-id",
            Name = "تعطيل معرّف الإعلانات (Advertising ID)",
            Description = "يمنع التطبيقات من استخدام معرّف إعلاني فريد لاستهداف الإعلانات. لا يؤثر في عمل أي تطبيق.",
            Category = TweakCategory.Privacy,
            Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)",
            RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\AdvertisingInfo",
            ValueName = "Enabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0,
            Default = 1
        },

        // ==================== تخصيص Windows (4.9) ====================

        new RegistryTweak
        {
            Id = "customization.visual.transparency",
            Name = "تعطيل تأثيرات الشفافية",
            Description = "يزيل خلفيات Acrylic/الشفافية من النوافذ وقائمة Start، ما يقلل استخدام GPU قليلًا ويحسن وضوح الرؤية على بعض الشاشات.",
            Category = TweakCategory.Customization,
            Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)",
            RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            ValueName = "EnableTransparency",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0,
            Default = 1
        },
    ];
}
