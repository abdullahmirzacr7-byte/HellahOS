namespace HellahOS.Core.Services;

/// <summary>معلومات خدمة للعرض (القسم 4.5): الاسم، الوصف، الحالة، نوع بدء التشغيل، التصنيف، التوصية.</summary>
public record ServiceInfo(
    string Name,
    string DisplayName,
    string Description,
    string Status,
    string StartType,
    string Category,
    string Recommendation,
    bool SafeToDisable);

/// <summary>
/// مدير خدمات Windows — يقرأ الحالة الحقيقية من ServiceController مع تصنيف وتوصيات.
/// لا يعطّل شيئًا تلقائيًا: كل تعديل بطلب صريح مع إمكانية الاستعادة (القسم 4.5 و14).
/// </summary>
public class ServicesManager
{
    /// <map قاعدة توصيات مبسطة وقابلة للتوسعة — الخدمات الأساسية لا تُلم أبدًا.</map>
    static readonly Dictionary<string, (string Category, string Recommendation, bool SafeToDisable)> Known = new()
    {
        ["DiagTrack"] = ("الأداء والتشخيص", "التعطيل الآمن إذا لم تستخدم بيانات التشخيص", true),
        ["dmwappushservice"] = ("الخصوصية", "خدمة تتبع قديمة — التعطيل آمن", true),
        ["WSearch"] = ("البحث", "فهرسة البحث — التعطيل يحسّن الأداء لكن يعطّل البحث السريع", false),
        ["SysMain"] = ("الأداء", "Prefetch/Superfetch — على SSD قد يوصى بتعطيله؛ على HDD أبقه", false),
        ["MapsBroker"] = ("خدمات Microsoft", "خرائط وضع عدم الاتصال — نادر الاستخدام", true),
        ["RemoteRegistry"] = ("الأمان", "تعديل السجل عن بُعد — يوصى بتعطيله", true),
        ["Fax"] = ("خدمات Microsoft", "الفاكس — نادر الاستخدام اليوم", true),
        ["WbioSrvc"] = ("الأمان والخصوصية", "بصمة Windows Hello — عطّلها فقط إن لم تستخدم البصمة", false),
        ["XblAuthManager"] = ("Xbox", "مطلوب لألعاب Xbox/Game Pass — أبقها إن كنت تستخدمها", false),
        ["XblGameSave"] = ("Xbox", "مزامنة حفظ ألعاب Xbox", false),
        ["Spooler"] = ("الطباعة", "خدمة الطباعة — عطّلها فقط إن لم تستخدم طابعة", false),
        ["bthserv"] = ("Bluetooth", "خدمة Bluetooth — عطّلها إن كان جهازك بلا Bluetooth", true),
        ["lfsvc"] = ("الخصوصية", "الموقع الجغرافي — عطّلها إن لم تستخدم تحديد الموقع", true),
        ["PhoneSvc"] = ("خدمات Microsoft", "إدارة الهاتف — نادر الاستخدام", true),
        ["RetailDemo"] = ("خدمات Microsoft", "وضع عرض المتاجر — غير مفيد للمستخدم النهائي", true),
        ["WMPNetworkSvc"] = ("خدمات Microsoft", "مشاركة وسائط Windows Media Player — نادر الاستخدام", true),
    };

    /// <summary>الخدمات الأساسية التي لا يجوز عرضها كقابلة للتعطيل إطلاقًا (القسم 14).</summary>
    static readonly HashSet<string> ProtectedServices = new(StringComparer.OrdinalIgnoreCase)
    { "WinDefend", "wscsvc", "mpssvc", "wuauserv", "BITS", "RpcSs", "DcomLaunch", "LSM", "SamSs", "Schedule", "EventLog", "Winmgmt", "ProfSvc" };

    public List<ServiceInfo> GetAll()
    {
        // استعلام WMI واحد لكل الخدمات — استعلام لكل خدمة يعلّق الواجهة (درس من اختبار حقيقي)
        var list = new List<ServiceInfo>();
        var wmi = new Dictionary<string, (string Desc, string State, string StartMode)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher(
                "root\\CIMV2", "SELECT Name, Description, State, StartMode FROM Win32_Service");
            foreach (var mo in searcher.Get())
            {
                var name = mo["Name"]?.ToString();
                if (name is null) continue;
                wmi[name] = (mo["Description"]?.ToString() ?? "",
                             mo["State"]?.ToString() ?? "",
                             mo["StartMode"]?.ToString() ?? "");
            }
        }
        catch { }

        foreach (var sc in System.ServiceProcess.ServiceController.GetServices())
        {
            var desc = wmi.TryGetValue(sc.ServiceName, out var w) ? w.Desc : "";

            var (category, rec, safeToDisable) = Known.TryGetValue(sc.ServiceName, out var k)
                ? k
                : ("خدمات Windows", "مراجعة يدوية", false);

            if (ProtectedServices.Contains(sc.ServiceName))
            {
                category = "أساسية — محمية";
                rec = "لا تُعدَّل: خدمة أساسية للحماية أو النظام";
                safeToDisable = false;
            }

            string startType = "";
            try { startType = sc.StartType.ToString(); } catch { }

            list.Add(new ServiceInfo(sc.ServiceName, sc.DisplayName, desc,
                sc.Status.ToString(), startType, category, rec, safeToDisable));
        }
        return list;
    }

    /// <summary>تغيير نوع بدء التشغيل لخدمة — يرفض الخدمات المحمية. WMI قد يتوقف دقائق
    /// على خدمات قيد الانتقال، لذا مهلة قصوى 60 ثانية بدل تعليق لا نهائي.</summary>
    public (bool Ok, string Message) SetStartType(string serviceName, System.ServiceProcess.ServiceStartMode mode)
    {
        if (ProtectedServices.Contains(serviceName))
            return (false, "هذه الخدمة محمية ولا يمكن تعديلها من Hellah OS (قاعدة الأمان).");
        try
        {
            string target = mode switch
            {
                System.ServiceProcess.ServiceStartMode.Automatic => "Automatic",
                System.ServiceProcess.ServiceStartMode.Manual => "Manual",
                System.ServiceProcess.ServiceStartMode.Disabled => "Disabled",
                _ => "Manual"
            };

            // مهلة 60 ثانية: ChangeStartMode المعلّق كان يترك الزر «ميتًا» بلا أي مؤشر — تعليق ظاهري
            var (ok, message) = HellahOS.Core.Backup.RestorePointManager.RunWithTimeout(
                () => ChangeStartModeCore(serviceName, target),
                TimeSpan.FromSeconds(60),
                "انتهت مهلة تغيير بدء التشغيل (60 ثانية) — قد تكون إدارة الخدمات مشغولة. أعد المحاولة.");

            if (!ok) return (false, message);

            // القسم 13: لا نجاح بلا تحقق — نقرأ نوع بدء التشغيل الفعلي بعد التغيير
            var actual = ReadStartMode(serviceName);
            return string.Equals(actual, target, StringComparison.OrdinalIgnoreCase)
                ? (true, $"تم تغيير بدء تشغيل {serviceName} إلى {StartModeAr(target)}.")
                : (false, $"التغيير لم يثبت فعليًا — النوع الحالي المقروء: {actual ?? "غير معروف"}.");
        }
        catch (Exception ex) { return (false, ex.Message); }
    }

    static (bool Ok, string Message) ChangeStartModeCore(string serviceName, string target)
    {
        using var searcher = new System.Management.ManagementObjectSearcher(
            $"SELECT * FROM Win32_Service WHERE Name='{serviceName.Replace("'", "''")}'");
        foreach (System.Management.ManagementObject mo in searcher.Get())
        {
            var inParams = mo.GetMethodParameters("ChangeStartMode");
            inParams["StartMode"] = target;
            var outParams = mo.InvokeMethod("ChangeStartMode", inParams, null);
            var ret = Convert.ToInt32(outParams?["ReturnValue"] ?? -1);
            return ret == 0
                ? (true, "")
                : (false, $"فشل التغيير (رمز {ret}) — قد تحتاج صلاحيات المسؤول.");
        }
        return (false, "لم يُعثر على الخدمة.");
    }

    /// <summary>قراءة نوع بدء التشغيل الفعلي من SCM — للتحقق بعد أي تغيير.</summary>
    static string? ReadStartMode(string serviceName)
    {
        try
        {
            using var sc = new System.ServiceProcess.ServiceController(serviceName);
            return sc.StartType.ToString();
        }
        catch { return null; }
    }

    static string StartModeAr(string mode) => mode switch
    {
        "Automatic" => "تلقائي",
        "Manual" => "يدوي",
        "Disabled" => "معطّل",
        _ => mode,
    };

    /// <summary>جلب وصف خدمة من WMI (لم يعد مستخدمًا في GetAll — بقي للأدوات الفردية).</summary>
    static string GetServiceDescription(string serviceName)
    {
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher(
                $"SELECT Description FROM Win32_Service WHERE Name='{serviceName.Replace("'", "''")}'");
            foreach (var mo in searcher.Get())
                return mo["Description"] as string ?? "";
        }
        catch { }
        return "";
    }
}
