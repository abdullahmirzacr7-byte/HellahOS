using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>تعديلات فئة Services: الخدمات الاختيارية في Windows. (1 تعديل)</summary>
public static class ServicesTweaks
{
    public static IReadOnlyList<TweakDefinition> All() =>
    [
        new RegistryTweak
        {
            Id = "services.diagtrack.disable",
            Name = "تعطيل خدمة التلمتري DiagTrack",
            Description = "يجعل خدمة تجميع بيانات التشخيص (Connected User Experiences and Telemetry) معطّلة (Start=4). لا يمس Windows Update ولا Defender ولا أي خدمة حماية (القسم 14).",
            Category = TweakCategory.Services, Safety = SafetyLevel.Moderate,
            DefaultValue = "تلقائي (2)", RecommendedValue = "معطّل (4)",
            RequiresAdmin = true, RequiresRestart = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Services\DiagTrack",
            ValueName = "Start",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 4, Default = 2
        },

    ];
}
