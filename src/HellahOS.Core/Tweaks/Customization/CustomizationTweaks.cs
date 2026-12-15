using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>تعديلات فئة Customization: تخصيص الواجهة وتجربة المستخدم. (6 تعديل)</summary>
public static class CustomizationTweaks
{
    public static IReadOnlyList<TweakDefinition> All() =>
    [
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

        new RegistryTweak
        {
            Id = "keyboard.stickykeys.popup",
            Name = "تعطيل نافذة Sticky Keys المنبثقة",
            Description = "يمنع النافذة المزعجة التي تظهر عند الضغط المتكرر على Shift — خاصة أثناء اللعب أو الكتابة السريعة.",
            Category = TweakCategory.Customization, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل", RecommendedValue = "معطّل",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Control Panel\Accessibility\StickyKeys",
            ValueName = "Flags",
            ValueKind = RegistryValueKind.String,
            Recommended = "506", Default = "510"
        },

        new RegistryTweak
        {
            Id = "ui.rightclick.classic",
            Name = "القائمة الكلاسيكية للنقر بالزر الأيمن",
            Description = "يعيد قائمة Windows 10 المباشرة بدل «Show more options» في Windows 11.",
            Category = TweakCategory.Customization, Safety = SafetyLevel.Moderate,
            DefaultValue = "قائمة Windows 11", RecommendedValue = "كلاسيكية",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\CLASSES\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32",
            ValueName = "",
            ValueKind = RegistryValueKind.String,
            Recommended = "", Default = null,
            RequiresRestart = true
        },

        new RegistryTweak
        {
            Id = "ui.taskbar.endtask",
            Name = "إنهاء المهمة من شريط المهام مباشرة",
            Description = "يضيف خيار «End Task» لقائمة النقر بالزر الأيمن على أي تطبيق في شريط المهام — إغلاق سريع للبرامج المتجمدة بدون إدارة المهام.",
            Category = TweakCategory.Customization, Safety = SafetyLevel.Safe,
            DefaultValue = "غير متاح", RecommendedValue = "مفعّل",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings",
            ValueName = "TaskbarEndTask",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1
        },

        new RegistryTweak
        {
            Id = "notifications.toast.disable",
            Name = "تعطيل إشعارات Toast",
            Description = "ToastEnabled=0: يوقف كل إشعارات النوافذ المنبثقة دفعة واحدة. مفضّل لدى اللاعبين ومن لا يريد مقاطعات — مرِجع عند الحاجة.",
            Category = TweakCategory.Customization, Safety = SafetyLevel.Moderate,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\PushNotifications",
            ValueName = "ToastEnabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        new RegistryTweak
        {
            Id = "storage.sense.disable",
            Name = "تعطيل حس التخزين التلقائي (Storage Sense)",
            Description = "يوقف التنظيف التلقائي للملفات المؤقتة وسلة المحذوفات — يمنع حذف ملفات تريد الاحتفاظ بها، ويبقى التنظيف بيدك من قسم Cleanup في التطبيق. من حزمة Aziz.",
            Category = TweakCategory.Customization, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy",
            ValueName = "01",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

    ];
}
