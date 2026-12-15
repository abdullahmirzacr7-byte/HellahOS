using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>تعديلات فئة Privacy: الخصوصية وتقليل التتبع والتجميع. (23 تعديل)</summary>
public static class PrivacyTweaks
{
    public static IReadOnlyList<TweakDefinition> All() =>
    [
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

        new RegistryTweak
        {
            Id = "privacy.copilot.taskbar.button",
            Name = "إخفاء زر Copilot من شريط المهام",
            Description = "يخفي أيقونة Copilot من شريط المهام — يكمل تعديل «تعطيل Copilot» في المكتبة الثانية (ShowCopilotButton=0 من حزمة Aziz).",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "ظاهر (1)", RecommendedValue = "مخفي (0)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
            ValueName = "ShowCopilotButton",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

        new RegistryTweak
        {
            Id = "privacy.location.deny",
            Name = "منع وصول التطبيقات إلى الموقع الجغرافي",
            Description = "Value=Deny على مستوى المستخدم: يمنع التطبيقات من طلب موقعك الجغرافي دون إيقاف خدمة النظام نفسها. من حزمة Aziz (أبسط وأرحم من تعطيل الخدمات).",
            Category = TweakCategory.Privacy, Safety = SafetyLevel.Safe,
            DefaultValue = "Allow", RecommendedValue = "Deny",
            RootKey = Registry.CurrentUser,
            KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location",
            ValueName = "Value",
            ValueKind = RegistryValueKind.String,
            Recommended = "Deny", Default = "Allow"
        },

    ];
}
