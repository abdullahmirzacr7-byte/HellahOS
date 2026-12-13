using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>
/// توسيع مكتبة التعديلات — مستوحاة من أفضل ممارسات أدوات التحسين العربية والعالمية.
/// كل تعديل يحمل مواصفات القسم 5 كاملة، ولا شيء هنا يمس Defender/Firewall (القسم 14).
/// </summary>
public static class TweaksLibrary2
{
    public static IReadOnlyList<TweakDefinition> All() =>
    [
        // ==================== Gaming ====================

        new RegistryTweak
        {
            Id = "gaming.gamemode.enabled",
            Name = "تفعيل وضع الألعاب (Game Mode)",
            Description = "يعطي Windows الأولوية للعبة المفتوحة ويوقف التحديثات والإشعارات المزعجة أثناء اللعب (مواصفة أداة حشر: آمن وموصى به).",
            Category = TweakCategory.Gaming, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "مفعّل (1)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\GameBar",
            ValueName = "AutoGameModeEnabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1, Default = 1
        },

        new RegistryTweak
        {
            Id = "gaming.hags.enabled",
            Name = "جدولة GPU المسرّعة بالأجهزة (HAGS)",
            Description = "يترك كرت الشاشة يدير ذاكرته بنفسه فيقل التأخير ويحسّن الأداء (كروت GTX 1000 / RX 5000 وأحدث). يتطلب إعادة تشغيل.",
            Category = TweakCategory.Gaming, Safety = SafetyLevel.Moderate,
            DefaultValue = "حسب التعريف", RecommendedValue = "مفعّل (2)",
            RequiresRestart = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers",
            ValueName = "HwSchMode",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 2, RequiresAdmin = true
        },

        new RegistryTweak
        {
            Id = "gaming.mmcms.profiles",
            Name = "أولوية الألعاب في مجدول الوسائط (MMCMS)",
            Description = "يرفع أولوية مهام الصوت والألعاب في مجدول الوسائط متعدد الوسائط، ما يقلل تقطيع الصوت أثناء الحمل.",
            Category = TweakCategory.Gaming, Safety = SafetyLevel.Moderate,
            DefaultValue = "غير مضبوط", RecommendedValue = "مفعّل",
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
            ValueName = "SystemResponsiveness",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 10, RequiresAdmin = true
        },

        // ==================== Mouse & Keyboard ====================

        new RegistryTweak
        {
            Id = "mouse.acceleration.disable",
            Name = "تعطيل تسريع الماوس (Enhance Pointer Precision)",
            Description = "يجعل حركة الماوس 1:1 مع حركة يدك — مهم لدقة التصويب في الألعاب التنافسية. لا يؤثر فيمن يفضل التسريع (يمكن التراجع).",
            Category = TweakCategory.Gaming, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Control Panel\Mouse",
            ValueName = "MouseSpeed",
            ValueKind = RegistryValueKind.String,
            Recommended = "0", Default = "1"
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

        // ==================== Interface / Customization ====================

        new RegistryTweak
        {
            Id = "ui.menu.speed",
            Name = "تسريع ظهور القوائم",
            Description = "يقلل تأخير ظهور قوائم النقر بالزر الأيمن من 400ms إلى 0ms — استجابة أسرع بشكل ملموس.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Safe,
            DefaultValue = "400 مللي ثانية", RecommendedValue = "0",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Control Panel\Desktop",
            ValueName = "MenuShowDelay",
            ValueKind = RegistryValueKind.String,
            Recommended = "0", Default = "400"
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

        // ==================== Privacy ====================

        new RegistryTweak
        {
            Id = "privacy.start.webresults",
            Name = "تعطيل نتائج الويب في بحث Start",
            Description = "يجعل بحث قائمة Start يبحث في جهازك فقط دون إرسال استعلامات Bing — أسرع وأكثر خصوصية.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\Explorer",
            ValueName = "DisableSearchBoxSuggestions",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1
        },

        new RegistryTweak
        {
            Id = "privacy.suggestions.tips",
            Name = "تعطيل النصائح والإعلانات والتطبيقات المقترحة",
            Description = "يوقف اقتراحات Windows والمحتوى الترويجي في قائمة Start والإشعارات (مثل تثبيت تطبيقات لم تطلبها).",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager",
            ValueName = "SystemPaneSuggestionsEnabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        new RegistryTweak
        {
            Id = "privacy.activityhistory",
            Name = "تعطيل سجل النشاط (Activity History)",
            Description = "يمنع Windows من تتبع تطبيقاتك وملفاتك المفتوحة محليًا وإرسالها للسحابة.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\System",
            ValueName = "EnableActivityFeed",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, RequiresAdmin = true
        },

        new RegistryTweak
        {
            Id = "privacy.copilot.disable",
            Name = "تعطيل Copilot",
            Description = "يوقف مساعد Copilot في ويندوز لمن لا يستخدمه — يوفر موارد وخصوصية.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Moderate,
            DefaultValue = "مفعّل", RecommendedValue = "معطّل",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot",
            ValueName = "TurnOffWindowsCopilot",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1
        },

        new RegistryTweak
        {
            Id = "privacy.widgets.disable",
            Name = "تعطيل Widgets والأخبار",
            Description = "يزيل لوحة Widgets من شريط المهام — تقليل عمليات خلفية واستهلاك موارد.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Policies\Microsoft\Dsh",
            ValueName = "AllowNewsAndInterests",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, RequiresAdmin = true
        },
    ];
}
