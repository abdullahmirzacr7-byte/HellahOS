using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>
/// المكتبة الثالثة — مراجعة حزم تحسين Synez (Interrupt Affinity / Fortnite / WarDogs /
/// Phantom Blade Zero / Storage & SSD) بعد فحص أمني لكل ملف reg/cmd/bat.
///
/// ما تم رفضه أثناء المراجعة (ولا يُضاف أبدًا — القسم 14):
///  - EnableLUA=0 في ملفات reg الثلاثة: يعطّل UAC بالكامل (مخفي تحت عنوان غير ذي صلة).
///  - تعطيل BitLocker + PreventDeviceEncryption=1: يزيل تشفير القرص.
///  - سكربت "Import Synez Power.bat": أول سطر فيه يعطّل كل حمايات Exploit Protection
///    (Set-ProcessMitigation -Disable للجميع) قبل تحميل خطة طاقة من الإنترنت.
///  - Timer Fix (bcdedit): تعديلات إقلاع غير قابلة للتراجع عبر المحرك.
///  - سكربتات Interrupt Affinity: تعتمد على عدد الأنوية وتعديل مقاطعات أجهزة بعينها —
///    تُترك كخطة مستقبلية، ولا تُنفذ كـ Registry tweak عام.
///  - تعطيل خدمات WbioSrvc/WerSvc/PcaSvc: تجربة شخصية بعيدة عن الأمان الافتراضي.
/// ما أُضيف هنا: قيم Registry أحادية، قابلة للتراجع، مع metadata كامل (القسم 5)،
/// مع إزالة التكرار بين الحزم الثلاث (ملفاتها متطابقة تقريبًا) وعدم تكرار ما هو
/// موجود أصلًا في BuiltInTweaks/TweaksLibrary2 (Game Mode, SystemResponsiveness,
/// MouseSpeed, StickyKeys, MenuShowDelay, Telemetry, Activity Feed, Widgets...).
/// </summary>
public static class TweaksLibrary3
{
    public static IReadOnlyList<TweakDefinition> All() =>
    [
        // ==================== الأداء البصري (من حزم الألعاب الثلاث) ====================

        new RegistryTweak
        {
            Id = "visual.animation.minmax",
            Name = "تعطيل أنيميشن تصغير/تكبير النوافذ",
            Description = "يوقف حركة النوافذ عند التصغير والتكبير — استجابة فورية وخفة ملحوظة على الأجهزة المتوسطة.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Control Panel\Desktop\WindowMetrics",
            ValueName = "MinAnimate",
            ValueKind = RegistryValueKind.String,
            Recommended = "0", Default = "1"
        },

        new RegistryTweak
        {
            Id = "visual.animation.taskbar",
            Name = "تعطيل أنيميشن شريط المهام",
            Description = "يوقف حركة أيقونات شريط المهام — يقلل من عمل DWM قليلًا ويحسّن وضوح التفاعل.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
            ValueName = "TaskbarAnimations",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        new RegistryTweak
        {
            Id = "visual.aeropeek.disable",
            Name = "تعطيل Aero Peek",
            Description = "يزيل معاينة الشفافية عند المرور على زر «عرض سطح المكتب» — أقل رسمًا على كرت الشاشة.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\DWM",
            ValueName = "EnableAeroPeek",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        // ==================== جدولة المعالج والطاقة ====================

        new RegistryTweak
        {
            Id = "cpu.priority.win32separation",
            Name = "فصل أولوية التطبيقات عن الخلفية (Win32PrioritySeparation)",
            Description = "قيمة 0x26 (38 قصيرة) تمنح التطبيق الأمامي — مثل اللعبة — نصف الأسهم الزمنية للخلفية. من أشهر تعديلات الألعاب في حزم Synez. يحتاج إعادة تشغيل.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Moderate,
            DefaultValue = "2 (متوازن)", RecommendedValue = "0x26 (38)",
            RequiresAdmin = true, RequiresRestart = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Control\PriorityControl",
            ValueName = "Win32PrioritySeparation",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0x26, Default = 2
        },

        new RegistryTweak
        {
            Id = "cpu.powerthrottling.disable",
            Name = "تعطيل Power Throttling",
            Description = "يمنع Windows من خفض ترددات العمليات الخلفية بقوة — يفيد أجهزة الحاسب المكتبي والألعاب التي يُساء تصنيف عملياتها كخلفية. على الأجهزة المحمولة يزيد الاستهلاك قليلًا.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Moderate,
            DefaultValue = "مفعّل", RecommendedValue = "معطّل",
            RequiresAdmin = true, RequiresRestart = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling",
            ValueName = "PowerThrottlingOff",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1
        },

        new RegistryTweak
        {
            Id = "kernel.timerresolution.global",
            Name = "إصلاح دقة المؤقت في Windows 11 (GlobalTimerResolutionRequests)",
            Description = "يسمح لكل عمليات الألعاب أن تحتفظ بطلبها لدقة المؤقت بدل أن يفوز آخر طلب فقط — من إصلاحات Synez لتقطيع الإطارات (Frame Time) في Windows 11.",
            Category = TweakCategory.Gaming, Safety = SafetyLevel.Moderate,
            DefaultValue = "غير مضبوط (0)", RecommendedValue = "مفعّل (1)",
            RequiresAdmin = true, RequiresRestart = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel",
            ValueName = "GlobalTimerResolutionRequests",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1
        },

        new RegistryTweak
        {
            Id = "power.faststartup.disable",
            Name = "تعطيل الإقلاع السريع (Fast Startup)",
            Description = "الإقلاع السريع يجمّد حالة النواة عند الإطفاء، ما يمنع تطبيق تعديلات المشغّلات والمقاطعات ويشوّه نتائج اختبار الاستقرار. تعطيله يجعل «إعادة التشغيل» حقيقية دائمًا.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Moderate,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RequiresAdmin = true, RequiresRestart = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Control\Session Manager\Power",
            ValueName = "HiberbootEnabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        // ==================== الماوس (تكملة تعطيل التسريع الموجود) ====================

        new RegistryTweak
        {
            Id = "mouse.threshold1.zero",
            Name = "عتبة تسريع الماوس الأولى (MouseThreshold1)",
            Description = "مع MouseSpeed=0 في مكتبة التعديلات الأساسية، إصفار العتبة الأولى يكمل منحنى الإدخال 1:1 الخالي من التسريع — دقة ثابتة لحساسية التصويب.",
            Category = TweakCategory.Gaming, Safety = SafetyLevel.Safe,
            DefaultValue = "6", RecommendedValue = "0",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Control Panel\Mouse",
            ValueName = "MouseThreshold1",
            ValueKind = RegistryValueKind.String,
            Recommended = "0", Default = "6"
        },

        new RegistryTweak
        {
            Id = "mouse.threshold2.zero",
            Name = "عتبة تسريع الماوس الثانية (MouseThreshold2)",
            Description = "الجزء الثاني من إصفار عتبات التسريع — مع Threshold1 وMouseSpeed يشكل التعديل الكامل لإدخال 1:1 المستوي من حزمة Synez.",
            Category = TweakCategory.Gaming, Safety = SafetyLevel.Safe,
            DefaultValue = "10", RecommendedValue = "0",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Control Panel\Mouse",
            ValueName = "MouseThreshold2",
            ValueKind = RegistryValueKind.String,
            Recommended = "0", Default = "10"
        },

        // ==================== الخصوصية (من حزم Synez، غير مكررة) ====================

        new RegistryTweak
        {
            Id = "privacy.language.optout",
            Name = "منع المواقع من قراءة قائمة اللغات",
            Description = "HttpAcceptLanguageOptOut: يمنع المواقع من معرفة لغاتك من قائمة اللغة المفضلة — خصوصية تصفح أفضل.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (0)", RecommendedValue = "معطّل (1)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Control Panel\International\User Profile",
            ValueName = "HttpAcceptLanguageOptOut",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1, Default = 0
        },

        new RegistryTweak
        {
            Id = "privacy.launchtracking.disable",
            Name = "تعطيل تتبع تشغيل التطبيقات (MFU Tracking)",
            Description = "يمنع Windows من تسجيل مرات تشغيل كل تطبيق لتحسين نتائج البداية والبحث — سياسة على مستوى الجهاز.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (0)", RecommendedValue = "معطّل (1)",
            RequiresAdmin = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\EdgeUI",
            ValueName = "DisableMFUTracking",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1
        },

        new RegistryTweak
        {
            Id = "privacy.ink.textcollection",
            Name = "تعطيل قاموس الكتابة والكتمة الشخصي (Input Personalization)",
            Description = "RestrictImplicitTextCollection: يمنع Windows من بناء قاموس كتابة شخصي من كل ما تكتبه. معه RestrictImplicitInkCollection لحبر القلم.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (0)", RecommendedValue = "معطّل (1)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Software\Microsoft\InputPersonalization",
            ValueName = "RestrictImplicitTextCollection",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1, Default = 0
        },

        new RegistryTweak
        {
            Id = "privacy.ink.harvestcontacts",
            Name = "منع حصد جهات الاتصال للكتابة الذكية (HarvestContacts)",
            Description = "يمنع مكون الاقتراحات من فحص قائمة جهات الاتصال لبناء اقتراحات نصية.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Software\Microsoft\InputPersonalization\TrainedDataStore",
            ValueName = "HarvestContacts",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        new RegistryTweak
        {
            Id = "privacy.cloudsearch.msa",
            Name = "تعطيل البحث السحابي عبر حساب Microsoft",
            Description = "IsMSACloudSearchEnabled=0: يمنع بحث Windows من إرسال استعلاماتك ومحتوى الجهاز إلى سحابة Microsoft عبر حسابك الشخصي.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "حسب الإعداد", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSettings",
            ValueName = "IsMSACloudSearchEnabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0
        },

        new RegistryTweak
        {
            Id = "privacy.cloudsearch.aad",
            Name = "تعطيل البحث السحابي لحساب العمل/المدرسة",
            Description = "IsAADCloudSearchEnabled=0: نفس تعطيل البحث السحابي لكن لحسابات المؤسسات (Azure AD).",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "حسب الإعداد", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSettings",
            ValueName = "IsAADCloudSearchEnabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0
        },

        new RegistryTweak
        {
            Id = "privacy.feedback.never",
            Name = "تعطيل مطالبات التعليقات (Feedback)",
            Description = "NumberOfSIUFInPeriod=0: يمنع Windows نهائيًا من إظهار نوافذ «ما رأيك؟» وطلب التعليق على تجربة الاستخدام.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "حسب النظام", RecommendedValue = "تعطيل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Siuf\Rules",
            ValueName = "NumberOfSIUFInPeriod",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0
        },

        new RegistryTweak
        {
            Id = "privacy.activityhistory.publish",
            Name = "منع نشر سجل النشاط للسحابة (PublishUserActivities)",
            Description = "يكمل تعديل سجل النشاط الموجود في المكتبة الأساسية: يمنع تحميل بيانات النشاط المجمعة إلى حسابك — تبقى محلية أو لا تُجمع أصلًا.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RequiresAdmin = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\System",
            ValueName = "PublishUserActivities",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        new RegistryTweak
        {
            Id = "privacy.ceip.disable",
            Name = "تعطيل برنامج تحسين تجربة العميل (CEIP)",
            Description = "CEIPEnable=0: يوقف مشاركة بيانات الاستخدام المجهولة مع Microsoft (SQMClient) — منفصل عن Telemetry ومستقل عنه.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "حسب النظام", RecommendedValue = "معطّل (0)",
            RequiresAdmin = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Microsoft\SQMClient\Windows",
            ValueName = "CEIPEnable",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0
        },

        new RegistryTweak
        {
            Id = "privacy.onlinetips.disable",
            Name = "تعطيل النصائح عبر الإنترنت في الإعدادات",
            Description = "AllowOnlineTips=0: يمنع تطبيق الإعدادات من تنزيل نصائح ومحتوى إعلاني من الشبكة — أسرع وأكثر خصوصية.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RequiresAdmin = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer",
            ValueName = "AllowOnlineTips",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        new RegistryTweak
        {
            Id = "privacy.typinginsights.disable",
            Name = "تعطيل إحصاءات الكتابة (Typing Insights)",
            Description = "InsightsEnabled=0: يمنع تتبع عدد التصحيحات والتنبؤات التي نفذتها لوحة المفاتيح — بيانات كتابة لا تُحفظ.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\input\Settings",
            ValueName = "InsightsEnabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        new RegistryTweak
        {
            Id = "privacy.powershell.telemetry",
            Name = "تعطيل تلمتري PowerShell",
            Description = "POWERSHELL_TELEMETRY_OPTOUT=1: متغير بيئة نظامي يمنع PowerShell من إرسال بيانات الاستخدام الأساسية إلى Microsoft.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "غير موجود", RecommendedValue = "1",
            RequiresAdmin = true, RequiresRestart = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment",
            ValueName = "POWERSHELL_TELEMETRY_OPTOUT",
            ValueKind = RegistryValueKind.String,
            Recommended = "1"
        },

        new RegistryTweak
        {
            Id = "security.remoteassistance.disable",
            Name = "تعطيل المساعدة عن بُعد (Remote Assistance)",
            Description = "fAllowToGetHelp=0: يمنع أي شخص من دعوتك للتحكم في جهازك عبر Remote Assistance — إغلاق سطح هجوم قديم. تعديل أمني إيجابي.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "حسب النظام", RecommendedValue = "معطّل (0)",
            RequiresAdmin = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Control\Remote Assistance",
            ValueName = "fAllowToGetHelp",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0
        },

        // ==================== الإشعارات والمحتوى ====================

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
            Id = "privacy.content.suggested338389",
            Name = "تعطيل محتوى «نصائح واقتراحات» الإضافي",
            Description = "SubscribedContent-338389Enabled=0: يوقف نوعًا محددًا من المحتوى الترويجي المقترح (Tips) غير المغطى بتعديل الاقتراحات العام في المكتبة الثانية.",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "مفعّل (1)", RecommendedValue = "معطّل (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager",
            ValueName = "SubscribedContent-338389Enabled",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        // ==================== الخدمات (Telemetry فقط — لا خدمات حماية) ====================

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
