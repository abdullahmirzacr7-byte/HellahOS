using System.Management;

namespace HellahOS.Core.Backup;

/// <summary>مدير نقاط الاستعادة والنسخ الاحتياطي (القسم 4.8): إنشاء Restore Point وإدارة التعديلات المطبقة.</summary>
public class RestorePointManager
{
    /// <summary>إنشاء نقطة استعادة للنظام عبر WMI (SystemRestore) — يتطلب صلاحيات المسؤول.
    /// مهلة قصوى دقيقتان كي لا يعلّق استدعاء WMI المتوقف الواجهة إلى الأبد (سبب تجمّد معروف).</summary>
    public (bool Ok, string Message) CreateRestorePoint(string description = "Hellah OS — قبل تطبيق التعديلات")
        => RunWithTimeout(() => CreateRestorePointCore(description), TimeSpan.FromMinutes(2),
            "انتهت مهلة إنشاء نقطة الاستعادة (دقيقتان) — تُخطَّت العملية ويُكمل التعديل. يمكنك إنشاء نقطة يدويًا لاحقًا.");

    (bool Ok, string Message) CreateRestorePointCore(string description)
    {
        try
        {
            // تحقق أن حماية النظام مفعلة على قرص النظام — WMI معطلة الحماية بطيء أو يفشل
            if (!IsSystemProtectionEnabled())
                return (false, "حماية النظام (System Protection) غير مفعلة على قرص النظام — فعّلها من SystemPropertiesProtection.exe ثم أعد المحاولة.");

            var scope = new ManagementScope(@"root\DEFAULT");
            var classInfo = new ManagementClass(scope, new ManagementPath("SystemRestore"), null);
            var inParams = classInfo.GetMethodParameters("CreateRestorePoint");
            inParams["Description"] = description;
            inParams["RestorePointType"] = 12; // MODIFY_SETTINGS
            inParams["EventType"] = 100;      // BEGIN_SYSTEM_CHANGE
            // مهلة صريحة على استدعاء WMI نفسه — الافتراضي قد ينتظر دقائق طويلة
            classInfo.InvokeMethod("CreateRestorePoint", inParams,
                new InvokeMethodOptions { Timeout = TimeSpan.FromSeconds(90) });
            return (true, "تم إنشاء نقطة استعادة للنظام بنجاح.");
        }
        catch (Exception ex)
        { return (false, $"فشل إنشاء نقطة الاستعادة: {ex.Message}"); }
    }

    /// <summary>يشغّل عملية على خيط خلفي مع مهلة قصوى — إن انتهت المهلة يُرجع رسالة الفشل دون انتظار دائم.</summary>
    public static (bool Ok, string Message) RunWithTimeout(Func<(bool Ok, string Message)> op, TimeSpan timeout, string timeoutMessage)
    {
        var task = System.Threading.Tasks.Task.Run(op);
        return task.Wait(timeout) ? task.Result : (false, timeoutMessage);
    }

    static bool IsSystemProtectionEnabled()
    {
        try
        {
            // RPSessionInterval = 0 يعني الحماية معطلة صراحة؛ غياب القيمة/المفتاح غالبًا يعني التفعيل
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore");
            if (key is null) return true;
            var interval = key.GetValue("RPSessionInterval") as int?;
            return interval is null || interval > 0;
        }
        catch { return true; }
    }

    /// <summary>عرض نقاط الاستعادة المتوفرة.</summary>
    public List<(DateTime Created, string Description)> ListRestorePoints()
    {
        var points = new List<(DateTime, string)>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"root\DEFAULT", "SELECT SequenceNumber, Description, CreationTime FROM SystemRestore");
            foreach (ManagementObject mo in searcher.Get())
            {
                var created = ManagementDateTimeConverter.ToDateTime(mo["CreationTime"].ToString());
                points.Add((created, mo["Description"]?.ToString() ?? ""));
            }
        }
        catch { }
        return points.OrderByDescending(p => p.Item1).ToList();
    }

    /// <summary>تصدير إعدادات الخدمات الحالية إلى ملف — نسخة احتياطية قبل تعديلات الخدمات (القسم 4.8).</summary>
    public string ExportServicesConfig(string destinationFile)
    {
        var lines = new List<string> { "# Hellah OS — نسخة احتياطية لإعدادات الخدمات", $"# {DateTime.Now:yyyy-MM-dd HH:mm}" };
        foreach (var sc in System.ServiceProcess.ServiceController.GetServices())
        {
            string startType = "";
            try { startType = sc.StartType.ToString(); } catch { }
            lines.Add($"{sc.ServiceName}\t{sc.Status}\t{startType}");
        }
        File.WriteAllLines(destinationFile, lines);
        return destinationFile;
    }
}
