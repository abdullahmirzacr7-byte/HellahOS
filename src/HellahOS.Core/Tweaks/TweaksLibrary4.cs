using HellahOS.Core.Models;
using Microsoft.Win32;

namespace HellahOS.Core.Tweaks;

/// <summary>
/// المكتبة الرابعة — التعديلات الآمنة المقتبسة من حزمة «Aziz Tweak V1.3» بعد مراجعتها
/// (توثيقها الكامل في docs/AZIZ_TWEAK_ANALYSIS.md).
///
/// المرفوض من الحزمة الأصلية (ولا يُضاف أبدًا — القسم 14):
///  - إيقاف Windows Defender وخدمة Windows Update (wuauserv): مساس مباشر بالحماية والأمان.
///  - حذف Microsoft Edge: يكسر WebView2 ومكونات النظام الداخلية (الحزمة نفسها صنفته NOT RECOMMENDED).
///  - bcdedit /set numproc: تثبيت عدد المعالجات قد يسبب BSOD عند تغيّر العتاد.
///  - حذف OneDrive بالقوة: قد يفقد المستخدم ملفات سطح المكتب المرتبطة بالسحابة (تحذير الحزمة نفسها).
///  - Core Parking عبر bcdedit/C-States: تعديلات إقلاع وإدارة طاقة غير قابلة للتراجع عبر المحرك — خطة مستقبلية عبر powercfg فقط.
/// ما أُضيف هنا: قيم Registry أحادية قابلة للتراجع مع metadata كامل، بعد إزالة التكرار
/// (Copilot policy موجود في المكتبة الثانية، وتسريع الماوس/StickyKeys/GameDVR في الأولى والثانية).
/// </summary>
public static class TweaksLibrary4
{
    public static IReadOnlyList<TweakDefinition> All() =>
    [
        // ==================== لوحة المفاتيح (من قسم Mouse & Keyboard في Aziz) ====================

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

        // ==================== Copilot (مكمل لتعطيل السياسة في المكتبة الثانية) ====================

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

        // ==================== GameDVR (سياسة النظام — تكمل تعديل HKCU في المكتبة الأولى) ====================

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

        // ==================== USB (من قسم USB Optimizations في Aziz) ====================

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

        // ==================== التخزين (من قسم PC Optimizations في Aziz) ====================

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

        // ==================== الخصوصية (من قسم Disable Location Tracking في Aziz) ====================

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
