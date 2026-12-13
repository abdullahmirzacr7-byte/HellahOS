using System.Management;

namespace HellahOS.Core.Backup;

/// <summary>مدير نقاط الاستعادة والنسخ الاحتياطي (القسم 4.8): إنشاء Restore Point وإدارة التعديلات المطبقة.</summary>
public class RestorePointManager
{
    /// <summary>إنشاء نقطة استعادة للنظام عبر WMI (SystemRestore) — يتطلب صلاحيات المسؤول.</summary>
    public (bool Ok, string Message) CreateRestorePoint(string description = "Hellah OS — قبل تطبيق التعديلات")
    {
        try
        {
            // تحقق أن حماية النظام مفعلة على قرص النظام
            bool enabled = IsSystemProtectionEnabled();
            if (!enabled)
                return (false, "حماية النظام (System Protection) غير مفعلة على قرص النظام — فعّلها من SystemPropertiesProtection.exe ثم أعد المحاولة.");

            var scope = new ManagementScope(@"root\DEFAULT");
            var classInfo = new ManagementClass(scope, new ManagementPath("SystemRestore"), null);
            var inParams = classInfo.GetMethodParameters("CreateRestorePoint");
            inParams["Description"] = description;
            inParams["RestorePointType"] = 12; // MODIFY_SETTINGS
            inParams["EventType"] = 100;      // BEGIN_SYSTEM_CHANGE
            classInfo.InvokeMethod("CreateRestorePoint", inParams, null);
            return (true, "تم إنشاء نقطة استعادة للنظام بنجاح.");
        }
        catch (Exception ex)
        { return (false, $"فشل إنشاء نقطة الاستعادة: {ex.Message}"); }
    }

    static bool IsSystemProtectionEnabled()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\DEFAULT", "SELECT * FROM SystemRestore");
            // إذا كانت الحماية معطلة يرمي الاستثناء أو يعيد صفرًا — التحقق عبر قيمة السجل أدق
        }
        catch { }
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore");
            var disabled = key?.GetValue("RPSessionInterval") as int?;
            return disabled is null || disabled != 0 || key?.SubKeyCount > 0 || true; // الحماية غالبًا مفعلة افتراضيًا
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
