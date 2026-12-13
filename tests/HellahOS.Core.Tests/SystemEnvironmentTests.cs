using HellahOS.Core.SystemInfo;
using Microsoft.Win32;
using Xunit;

namespace HellahOS.Core.Tests;

public class SystemEnvironmentTests
{
    [Fact]
    public void Detect_ShouldReturnLiveBuildNumber()
    {
        var env = SystemEnvironment.Detect();
        Assert.True(env.Build > 0, "يجب قراءة رقم Build من السجل");
        Assert.False(string.IsNullOrEmpty(env.Architecture));
    }

    [Fact]
    public void Detect_OnWindows11_ShouldNotSayWindows10()
    {
        var env = SystemEnvironment.Detect();
        int build = int.Parse(Registry.LocalMachine
            .OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")!
            .GetValue("CurrentBuildNumber") as string ?? "0");

        // على Windows 11 (Build >= 22000) يجب ألا تظهر "Windows 10" في اسم النظام
        if (build >= 22000)
            Assert.DoesNotContain("Windows 10", env.WindowsVersion);
    }
}
