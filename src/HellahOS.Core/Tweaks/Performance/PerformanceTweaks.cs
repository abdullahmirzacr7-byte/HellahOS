using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>تعديلات فئة Performance: أداء النظام والمعالج والذاكرة والقرص. (9 تعديل)</summary>
public static class PerformanceTweaks
{
    public static IReadOnlyList<TweakDefinition> All() =>
    [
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

        new RegistryTweak
        {
            Id = "keyboard.delay.zero",
            Name = "تقليل تأخير تكرار لوحة المفاتيح (KeyboardDelay)",
            Description = "يقلل زمن الانتظار قبل أن يبدأ تكرار الحرف عند الاستمرار بالضغط — استجابة كتابة أسرع. من حزمة Aziz؛ ملاحظة: سرعة التكرار القصوى (KeyboardSpeed=31) هي الافتراضية في Windows أصلًا فلا حاجة لتغييرها.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Safe,
            DefaultValue = "1 (400ms)", RecommendedValue = "0 (بلا تأخير)",
            RootKey = Registry.CurrentUser,
            KeyPath = @"Control Panel\Keyboard",
            ValueName = "KeyboardDelay",
            ValueKind = RegistryValueKind.String,
            Recommended = "0", Default = "1"
        },

        new RegistryTweak
        {
            Id = "usb.selectivesuspend.disable",
            Name = "تعطيل التوقف الانتقائي لمنافذ USB (Selective Suspend)",
            Description = "يمنع Windows من إيقاف أجهزة USB مؤقتًا لتوفير الطاقة — أشهر سبب «تقطيع» الماوس أو تقطيع صوت ميكروفون USB بعد فترة خمول. يحتاج إعادة تشغيل. من حزمة Aziz.",
            Category = TweakCategory.Performance, Safety = SafetyLevel.Moderate,
            DefaultValue = "مفعّل (0)", RecommendedValue = "معطّل (1)",
            RequiresAdmin = true, RequiresRestart = true,
            RootKey = Registry.LocalMachine,
            KeyPath = @"SYSTEM\CurrentControlSet\Services\USB",
            ValueName = "DisableSelectiveSuspend",
            ValueKind = RegistryValueKind.DWord,
            Recommended = 1
        },

    ];
}
