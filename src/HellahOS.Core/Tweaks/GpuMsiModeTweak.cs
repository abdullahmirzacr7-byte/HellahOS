using Microsoft.Win32;
using HellahOS.Core.Models;

namespace HellahOS.Core.Tweaks;

/// <summary>
/// تعديل MSI Mode (Message Signaled Interrupts) لكرت الشاشة — «أداة MSI Util» الأصلية
/// يعمل على تفعيل مقاطعات MSI لكرت الشاشة بدل مقاطعات الخط القديمة (Line-Based)،
/// ما يقلل تنازع المقاطعات ويحسّن زمن الاستجابة في الألعاب.
/// تصنيفه: متقدم (Advanced) — يتطلب صلاحيات المسؤول (القسم 5 و14 من الوثيقة).
/// </summary>
public class GpuMsiModeTweak : TweakDefinition
{
    public override string Id => "gaming.gpu.msi-mode";
    public override string Name => "تفعيل MSI Mode لكرت الشاشة (Message Signaled Interrupts)";
    public override string Description =>
        "يحوّل مقاطعات كرت الشاشة من الخط القديم (Line-Based) إلى MSI، فيقل تنازع المقاطعات مع باقي الأجهزة " +
        "وينقص زمن الاستجابة (Latency) في الألعاب. يحتاج إعادة تشغيل. " +
        "ملاحظة: معظم كروت NVIDIA حديثة تعمل بـ MSI افتراضيًا؛ هذا التعديل للتأكد أو للكروت التي تعمل بوضع قديم.";
    public override TweakCategory Category => TweakCategory.Gaming;
    public override SafetyLevel Safety => SafetyLevel.Advanced;
    public override string DefaultValue => "حسب التعريف والجهاز";
    public override string RecommendedValue => "مفعّل (MSISupported = 1)";
    public override bool RequiresAdmin => true;
    public override bool RequiresRestart => true;
    public override bool IsRevertible => true;

    /// <summary>العثور على مفاتيح أجهزة العرض (كروت الشاشة) في PCI Enum.</summary>
    static IEnumerable<(string Path, string DeviceDesc)> EnumerateGpuDeviceKeys()
    {
        const string pciEnum = @"SYSTEM\CurrentControlSet\Enum\PCI";
        using var pci = Registry.LocalMachine.OpenSubKey(pciEnum);
        if (pci is null) yield break;

        foreach (var devName in pci.GetSubKeyNames())
        {
            using var dev = pci.OpenSubKey(devName);
            if (dev is null) continue;
            foreach (var inst in dev.GetSubKeyNames())
            {
                using var instance = dev.OpenSubKey(inst);
                if (instance is null) continue;

                // ClassGUID = {4d36e968-e325-11ce-bfc1-08002be10318} = Display adapters
                var classGuid = instance.GetValue("ClassGUID") as string;
                if (classGuid is null ||
                    !classGuid.Contains("4d36e968-e325-11ce-bfc1-08002be10318", StringComparison.OrdinalIgnoreCase))
                    continue;

                var desc = instance.GetValue("DeviceDesc") as string ?? inst;
                yield return ($@"{pciEnum}\{devName}\{inst}", desc);
            }
        }
    }

    public override bool IsSupported(SystemInfo.SystemEnvironment env) => EnumerateGpuDeviceKeys().Any();

    public override TweakState GetCurrentState(SystemInfo.SystemEnvironment env) =>
        EnumerateGpuDeviceKeys().Any(k => ReadMsi(k.Path) == 1)
            ? TweakState.Applied
            : TweakState.NotApplied;

    static int? ReadMsi(string deviceKeyPath)
    {
        using var interrupts = Registry.LocalMachine.OpenSubKey($@"{deviceKeyPath}\Device Parameters\Interrupts");
        return interrupts?.GetValue("MSISupported") as int?;
    }

    public override TweakResult Apply(SystemInfo.SystemEnvironment env)
    {
        var gpus = EnumerateGpuDeviceKeys().ToList();
        if (gpus.Count == 0) return new TweakResult(TweakState.Unsupported, "لم يُعثر على كرت شاشة PCI.");

        int changed = 0;
        foreach (var (path, desc) in gpus)
        {
            using var key = Registry.LocalMachine.CreateSubKey($@"{path}\Device Parameters\Interrupts");
            key?.SetValue("MSISupported", 1, RegistryValueKind.DWord);
            changed++;
        }
        return new TweakResult(TweakState.RequiresRestart,
            $"تم تفعيل MSI Mode لـ {changed} كرت شاشة. أعد تشغيل الجهاز لتفعيل التغيير.", PreviousValue: null, NewValue: 1);
    }

    public override TweakResult Revert(SystemInfo.SystemEnvironment env, object? savedPreviousValue = null)
    {
        // التراجع: نحذف القيمة فتقع القيمة الافتراضية للتعريف
        foreach (var (path, desc) in EnumerateGpuDeviceKeys())
        {
            using var key = Registry.LocalMachine.OpenSubKey($@"{path}\Device Parameters\Interrupts", writable: true);
            key?.DeleteValue("MSISupported", throwOnMissingValue: false);
        }
        return new TweakResult(TweakState.NotApplied, "تم التراجع — سيعود الوضع الافتراضي بعد إعادة التشغيل.");
    }
}
