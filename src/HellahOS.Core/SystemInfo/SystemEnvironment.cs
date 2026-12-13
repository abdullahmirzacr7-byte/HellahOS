using System.Security.Principal;
using Microsoft.Win32;

namespace HellahOS.Core.SystemInfo;

/// <summary>معلومات بيئة النظام المطلوبة لفحص التوافق (القسم 7 من الوثيقة).</summary>
public sealed class SystemEnvironment
{
    public string WindowsVersion { get; init; } = "";
    public int Build { get; init; }
    public string Architecture { get; init; } = "";
    public bool IsAdmin { get; init; }
    public long TotalRamMb { get; init; }
    public string PowerPlan { get; init; } = "";

    public static SystemEnvironment Detect()
    {
        string ver = "", arch = "";
        int build = 0;
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (key != null)
            {
                ver = key.GetValue("ProductName") as string ?? Environment.OSVersion.VersionString;
                arch = key.GetValue("DISPLAYVERSION") as string ?? key.GetValue("ReleaseId") as string ?? "";
                int.TryParse(key.GetValue("CurrentBuildNumber") as string, out build);
            }
        }
        catch { ver = Environment.OSVersion.VersionString; }

        return new SystemEnvironment
        {
            WindowsVersion = ver,
            Build = build,
            Architecture = Environment.Is64BitOperatingSystem ? "x64" : "x86",
            IsAdmin = IsAdministrator(),
            TotalRamMb = GetTotalRamMb(),
        };
    }

    static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    static long GetTotalRamMb() =>
        Microsoft.VisualBasic.Devices.ComputerInfoFallback.TotalPhysicalMemoryMb();
}
