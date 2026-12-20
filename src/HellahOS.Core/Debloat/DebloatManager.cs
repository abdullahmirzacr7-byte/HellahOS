using System.Diagnostics;
using HellahOS.Core.Models;
using HellahOS.Core.Tweaks;

namespace HellahOS.Core.Debloat;

/// <summary>مستويات التنظيف: أساسي (خصوصية فقط) → قياسي (+ حذف تطبيقات دعائية) → كامل (+ ميزات AI وتطبيقات إضافية).</summary>
public enum DebloatPreset { Basic, Standard, Full }

/// <summary>خطة التنظيف: تعديلات Registry موجودة في مكتبتنا + أنماط أسماء حزم التطبيقات المرشحة للحذف.</summary>
public record DebloatPlan(
    DebloatPreset Preset,
    string Title,
    string Description,
    IReadOnlyList<TweakDefinition> Tweaks,
    IReadOnlyList<string> AppPatterns);

public record AppRemovalResult(string App, bool Removed, string Message);

/// <summary>
/// مدير التنظيف (Win11 Debloat بثلاثة مستويات) — مرجع المستويات: دليل ZenTech المبني على Win11Debloat.
/// كل تعديل يمر عبر TweakEngine (نسخ احتياطي + تحقق بعد التطبيق)؛ حذف التطبيقات يقتصر على المثبّت فعليًا،
/// ويعرض المعالج القائمة كاملة قبل التنفيذ ويطلب التأكيد (القسم 14: لا مساس بمكونات النظام).
/// </summary>
public static class DebloatManager
{
    // ===== تعديلات الأساسي: القياس عن بُعد والإعلانات والاقتراحات =====
    static readonly string[] BasicIds =
    [
        "privacy.telemetry.level",
        "privacy.ads.advertising-id",
        "privacy.ceip.disable",
        "privacy.feedback.never",
        "privacy.suggestions.tips",
        "privacy.onlinetips.disable",
        "privacy.content.suggested338389",
        "privacy.start.webresults",        // إيقاف بحث Bing داخل قائمة ابدأ
        "privacy.activityhistory",
        "privacy.activityhistory.publish",
        "privacy.launchtracking.disable",
        "privacy.language.optout",
        "privacy.typinginsights.disable",
        "privacy.ink.textcollection",
        "privacy.ink.harvestcontacts",
        "privacy.powershell.telemetry",
        "services.diagtrack.disable",     // خدمة القياس عن بعد (DiagTrack)
    ];

    // ===== إضافات القياسي: الأدوات والبحث السحابي =====
    static readonly string[] StandardExtraIds =
    [
        "privacy.widgets.disable",        // حذف الأدوات/الأخبار من شريط المهام
        "privacy.cloudsearch.msa",
        "privacy.cloudsearch.aad",
        "ui.taskbar.endtask",             // «إنهاء المهمة» بالزر الأيمن
    ];

    // ===== إضافات الكامل: الذكاء الاصطناعي وتجربة الألعاب =====
    static readonly string[] FullExtraIds =
    [
        "privacy.copilot.disable",
        "privacy.copilot.taskbar.button",
        "privacy.location.deny",
        "power.faststartup.disable",      // إطفاء كامل بدل Fast Startup
        "ui.rightclick.classic",          // قائمة الزر الأيمن الكاملة
        "mouse.acceleration.disable",      // دقة تصويب أعلى
        "keyboard.stickykeys.popup",       // إيقاف اختصار Sticky Keys
        "gaming.gamedvr.policy",           // إيقاف تسجيل Game Bar
        "gaming.gamebar.show-record-only",
        "gaming.gamedvr.background-recording",
        "visual.aeropeek.disable",
    ];

    /// <summary>أنماط أسماء حزم القياسي والكامل (61): تطبيقات مايكروسوفت المتوقفة + الألعاب والتطبيقات الدعائية.</summary>
    public static readonly string[] StandardAppPatterns =
    [
        // تطبيقات مايكروسوفت المتوقفة أو نادرة الاستخدام (29)
        "3DBuilder", "549981C3F5F10", "BingFinance", "BingFoodAndDrink", "BingHealthAndFitness",
        "BingNews", "BingSports", "BingTranslator", "BingTravel", "Microsoft.Translator",
        "Windows.Copilot", "AIHub", "GetStarted", "Microsoft.Messaging", "3DViewer",
        "MicrosoftOfficeHub", "PowerBI", "Solitaire", "MixedReality", "NetworkSpeedTest",
        "Microsoft.News", "Office.Sway", "OneConnect", "Print3D", "PowerAutomate",
        "SkypeApp", "DevHome", "WindowsFeedbackHub", "WindowsMaps", "XboxApp", "MicrosoftTeams",
        // ألعاب وتطبيقات دعائية تجي مثبتة مسبقًا (32)
        "ACGMEDIA", "Actipro", "AdobePhotoshopExpress", "Amazon", "Asphalt8", "SketchBook",
        "Caesars", "CookingFever", "CyberLink", "DisneyMagicKingdoms", "Drawboard", "EclipseManager",
        "FarmVille", "Flipboard", "HiddenCity", "Hulu", "iHeartRadio", "BubbleWitch",
        "CandyCrushSaga", "CandyCrushSoda", "MarchofEmpires", "NYT", "OneCalendar",
        "Pandora", "Phototastic", "PicsArt", "Polarr", "RoyalRevolt", "LiveWallpaper",
        "SlingTV", "TuneIn", "WinZip",
    ];

    /// <summary>أنماط إضافية للكامل فقط (30): تطبيقات يومية وتطبيقات مايكروسوفت إضافية.</summary>
    public static readonly string[] FullExtraAppPatterns =
    [
        // تطبيقات يومية يحتفظ بها القياسي (22)
        "Clipchamp", "BingWeather", "MicrosoftPCManager", "Microsoft.Journal", "StickyNotes",
        "OneNote", "To-Do", "Todos", "WindowsAlarms", "SoundRecorder", "ZuneVideo",
        "Family", "QuickAssist", "MSTeams", "PrimeVideo", "DisneyPlus", "Duolingo",
        "Facebook", "Instagram", "LinkedIn", "Netflix", "Spotify", "TikTok",
        // تطبيقات مايكروسوفت إضافية (8)
        "Microsoft365", "MSPaint", "OutlookForWindows", "Microsoft.People", "RemoteDesktop",
        "Whiteboard", "CommunicationsApps", "YourPhone", "WindowsCrossDevice",
    ];

    static readonly Dictionary<DebloatPreset, string> Titles = new()
    {
        [DebloatPreset.Basic] = "أساسي — خصوصية وإعلانات",
        [DebloatPreset.Standard] = "قياسي — تنظيف متوازن",
        [DebloatPreset.Full] = "كامل — أقصى تنظيف",
    };

    static readonly Dictionary<DebloatPreset, string> Descriptions = new()
    {
        [DebloatPreset.Basic] = "يوقف التتبع وجمع البيانات والإعلانات والاقتراحات داخل Windows. لا يحذف أي تطبيق ولا يغيّر شكل النظام.",
        [DebloatPreset.Standard] = "كل ما في الأساسي، مع حذف التطبيقات المزعجة والألعاب الدعائية المثبتة مسبقًا (حتى 61 تطبيقًا). يحتفظ بتطبيقاتك اليومية. معظم المحذوف يرجع من متجر مايكروسوفت.",
        [DebloatPreset.Full] = "كل ما في القياسي، مع إيقاف Copilot/Recall وميزات الألعاب (حتى 91 تطبيقًا بينها Teams وOutlook وPhone Link). للمحترفين — لا تختره إن كنت تستخدم هذه التطبيقات.",
    };

    /// <summary>خطة المستوى: تعديلاتنا (أساسي ⊂ قياسي ⊂ كامل) + أنماط الحزم.</summary>
    public static DebloatPlan Plan(DebloatPreset preset)
    {
        var ids = preset switch
        {
            DebloatPreset.Basic => BasicIds,
            DebloatPreset.Standard => [.. BasicIds, .. StandardExtraIds],
            _ => [.. BasicIds, .. StandardExtraIds, .. FullExtraIds],
        };
        var byId = BuiltInTweaks.Everything().ToDictionary(t => t.Id);
        var tweaks = ids.Select(id => byId.TryGetValue(id, out var t)
            ? t
            : throw new InvalidOperationException($"DebloatPlan: تعديل غير موجود في المكتبة: {id}")).ToList();
        var patterns = preset switch
        {
            DebloatPreset.Basic => [],
            DebloatPreset.Standard => StandardAppPatterns,
            _ => [.. StandardAppPatterns, .. FullExtraAppPatterns],
        };
        return new DebloatPlan(preset, Titles[preset], Descriptions[preset], tweaks, patterns);
    }

    /// <summary>قائمة التطبيقات المثبتة فعلًا المطابقة للأنماط — حذفٌ بلا مثبّت لا معنى له.</summary>
    public static List<(string PackageName, string FullName)> FindInstalledApps(IReadOnlyList<string> patterns)
    {
        var installed = ListAppxPackages();
        var hits = new List<(string, string)>();
        foreach (var (name, fullName) in installed)
        {
            foreach (var pattern in patterns)
            {
                if (name.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    hits.Add((name, fullName));
                    break;
                }
            }
        }
        return hits;
    }

    /// <summary>حذف حزمة AppX للمستخدم الحالي. الحزم المحذوفة ترجع من متجر مايكروسوفت.</summary>
    public static AppRemovalResult RemoveApp(string fullName)
    {
        try
        {
            var (exit, _) = RunPowerShell($"-NoProfile -Command Remove-AppxPackage -Package '{fullName}'");
            return exit == 0
                ? new AppRemovalResult(fullName, true, "حُذف")
                : new AppRemovalResult(fullName, false, "رفضه النظام (قد يكون محميًا)");
        }
        catch (Exception ex)
        {
            return new AppRemovalResult(fullName, false, ex.Message);
        }
    }

    static List<(string Name, string FullName)> ListAppxPackages()
    {
        var (exit, output) = RunPowerShell(
            "-NoProfile -Command Get-AppxPackage | ForEach-Object { \"$($_.Name)|$($_.PackageFullName)\" }");
        if (exit != 0) return [];
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => l.Contains('|'))
            .Select(l =>
            {
                var i = l.IndexOf('|');
                return (l[..i].Trim(), l[(i + 1)..].Trim());
            })
            .ToList();
    }

    static (int ExitCode, string Output) RunPowerShell(string arguments)
    {
        var psi = new ProcessStartInfo(
            Environment.SystemDirectory + @"\WindowsPowerShell\v1.0\powershell.exe", arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using var p = Process.Start(psi);
        if (p is null) return (-1, "");
        // القراءة غير المتزامنة تمنع انسداد أنبوب الإخراج (عملية معلقة تملأ الأنبوب وتتجمد مع WaitForExit اللانهائي)
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        // مهلة قصوى: PowerShell المعلّق لا يوقف المعالج إلى الأبد — يُقتل ويعاد التحكم للواجهة برسالة واضحة.
        if (!p.WaitForExit(180_000))
        {
            try { p.Kill(); } catch { }
            return (-1, "انتهت مهلة تنفيذ الأمر (3 دقائق) — أوقِف الأمر ولم يكتمل.");
        }
        return (p.ExitCode, stdout.Result + stderr.Result);
    }
}
