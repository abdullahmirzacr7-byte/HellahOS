using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>تعديلات فئة Gaming: تحسين الألعاب والمقاطعات والكروت. (10 تعديل)</summary>
public static class GamingTweaks
{
    public static IReadOnlyList<TweakDefinition> All() =>
    [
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

        new RegistryTweak
        {
            Id = "gaming.gamedvr.policy",
            Name = "منع تسجيل اللعب على مستوى النظام (GameDVR Policy)",
            Description = "AllowGameDVR=0: سياسة على مستوى الجهاز تمنع GameDVR نهائيًا حتى لو أعاد تطبيق ما تفعيله — تكمل تعطيل التسجيل الخلفي في المكتبة الأولى. من حزمة Aziz.",
            Category = TweakCategory.Gaming, Safety = SafetyLevel.Moderate,
            DefaultValue = "مسموح (1)", RecommendedValue = "ممنوع (0)",
            RequiresAdmin = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\GameDVR",
            ValueName = "AllowGameDVR",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 0, Default = 1
        },

    ];
}
