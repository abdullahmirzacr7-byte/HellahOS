using System.Net.Http;
using System.Security.Cryptography;

namespace HellahOS.Core.Update;

/// <summary>معلومات إصدار جديد متاح للتنزيل.</summary>
public record UpdateInfo(string Version, string? DownloadUrl, string? Notes, string? Sha256);

/// <summary>
/// محدّث تلقائي: يفحص GitHub Releases (أو أي JSON بخطتي tag_name وassets) عند التشغيل،
/// يعرض إشعارًا عند توفر إصدار أحدث، ويُنزّل الملف التنفيذي ثم يستبدله ويعيد تشغيل التطبيق.
/// أي فشل (لا اتصال، لا مستودع، JSON غير متوقع) يُرجع null بصمت — لا يُعطّل التطبيق أبدًا.
/// </summary>
public static class UpdateChecker
{
    /// <summary>اسم حساب المستودع — يُضبط مرة واحدة عند إنشاء مستودع GitHub عام.</summary>
    public const string Owner = "abdullahmirzacr7-byte";
    /// <summary>اسم المستودع على GitHub.</summary>
    public const string Repo = "HellahOS";

    public static string ApiUrl => $"https://api.github.com/repos/{Owner}/{Repo}/releases/latest";

    /// <summary>الإصدار الحالي من بيانات التجميعة.</summary>
    public static string CurrentVersion =>
        System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.0.0";

    /// <summary>مقارنة إصدارين نصيين: يدعم بادئة v وشرطات لاحقة (1.0.1-beta). أحدث فقط إذا كان الرقم الأساسي أكبر.</summary>
    public static bool IsNewer(string current, string available)
    {
        var a = ParseVersion(current);
        var b = ParseVersion(available);
        if (a is null || b is null) return false;
        return b > a;
    }

    public static Version? ParseVersion(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.Trim().TrimStart('v', 'V');
        var dash = t.IndexOf('-');
        if (dash > 0) t = t[..dash];
        return Version.TryParse(t, out var v) ? v : null;
    }

    /// <summary>فحص التحديثات — يعيد null إذا لا يوجد جديد أو تعذر الفحص.</summary>
    public static async Task<UpdateInfo?> CheckAsync(string currentVersion, HttpClient? client = null)
    {
        try
        {
            client ??= new HttpClient();
            using var c = client;
            using var req = new HttpRequestMessage(HttpMethod.Get, ApiUrl);
            req.Headers.Add("User-Agent", "HellahOS-Updater");
            using var resp = await c.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync();
            var tag = ExtractJsonString(json, "tag_name");
            if (tag is null || !IsNewer(currentVersion, tag)) return null;

            var notes = ExtractJsonString(json, "body");
            // أول أصول إصدار ينتهي بـ .exe
            string? url = null;
            var assetsIndex = json.IndexOf("\"assets\"", StringComparison.Ordinal);
            if (assetsIndex >= 0)
            {
                var region = json[assetsIndex..];
                url = ExtractJsonString(region, "browser_download_url", requireExeSuffix: true);
            }
            if (url is null) return null;

            var sha = ExtractShaFromNotes(notes);
            return new UpdateInfo(tag.TrimStart('v', 'V'), url, notes, sha);
        }
        catch
        {
            return null; // بلا اتصال / JSON غير متوقع — لا شيء يستحق إزعاج المستخدم
        }
    }

    /// <summary>تنزيل الملف التنفيذي الجديد مع تحقق SHA256 اختياري مذكور في ملاحظات الإصدار.</summary>
    public static async Task DownloadAsync(UpdateInfo info, string destPath)
    {
        if (string.IsNullOrWhiteSpace(info.DownloadUrl))
            throw new InvalidOperationException("لا يوجد رابط تنزيل في معلومات التحديث.");

        // الملفات كبيرة (100+ ميجا) والاتصال قد يكون بطيئًا — مهلة أطول ومحاولة إضافية قبل الفشل.
        Exception? lastError = null;
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(20) };
                using var req = new HttpRequestMessage(HttpMethod.Get, info.DownloadUrl);
                req.Headers.Add("User-Agent", "HellahOS-Updater");
                using var resp = await client.SendAsync(req);
                resp.EnsureSuccessStatusCode();
                await using var src = await resp.Content.ReadAsStreamAsync();
                await using var dst = File.Create(destPath);
                await src.CopyToAsync(dst);
                lastError = null;
                break;
            }
            catch (Exception ex)
            {
                lastError = ex;
                try { if (File.Exists(destPath)) File.Delete(destPath); } catch { /* لا يهم */ }
                if (attempt == 2) break;
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        if (lastError is not null) throw lastError;

        if (!string.IsNullOrWhiteSpace(info.Sha256))
        {
            var actual = await HashFileAsync(destPath);
            if (!actual.Equals(info.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(destPath);
                throw new InvalidOperationException("فشل تحقق SHA256 للملف المنزّل — أعد المحاولة.");
            }
        }
    }

    /// <summary>استبدال الملف التنفيذي الجاري بالجديد وإعادة التشغيل — يعمل لأن النظام يسمح بنقل exe قيد التشغيل.</summary>
    public static void ApplyAndRestart(string downloadedExe)
    {
        var current = Environment.ProcessPath
            ?? throw new InvalidOperationException("تعذر تحديد مسار البرنامج الحالي.");
        var backup = current + ".old";
        if (File.Exists(backup)) File.Delete(backup);
        File.Move(current, backup);
        File.Move(downloadedExe, current);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(current) { UseShellExecute = true });
        Environment.Exit(0);
    }

    /// <summary>تنظيف نسخة التحديث السابقة عند الإقلاع — يُستدعى من OnStartup.</summary>
    public static void CleanupOldVersion()
    {
        try
        {
            var old = Environment.ProcessPath + ".old";
            if (File.Exists(old)) File.Delete(old);
        }
        catch { /* الملف قد يكون مشغولًا — يُنظف في الإقلاع التالي */ }
    }

    static async Task<string> HashFileAsync(string path)
    {
        await using var f = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(f);
        return Convert.ToHexString(hash);
    }

    // ===== مستخرجات JSON مصغّرة (بلا تبعية System.Text.Json في مسار فشل الشبكة) =====
    static string? ExtractJsonString(string json, string key, bool requireExeSuffix = false)
    {
        var k = $"\"{key}\"";
        int i = 0;
        while ((i = json.IndexOf(k, i, StringComparison.Ordinal)) >= 0)
        {
            var colon = json.IndexOf(':', i + k.Length);
            if (colon < 0) return null;
            var q1 = json.IndexOf('"', colon);
            if (q1 < 0) return null;
            var q2 = json.IndexOf('"', q1 + 1);
            if (q2 < 0) return null;
            var value = json[(q1 + 1)..q2];
            if (!requireExeSuffix || value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                return value;
            i = q2;
        }
        return null;
    }

    static string? ExtractShaFromNotes(string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes)) return null;
        var m = System.Text.RegularExpressions.Regex.Match(notes,
            "[a-fA-F0-9]{64}", System.Text.RegularExpressions.RegexOptions.None);
        return m.Success ? m.Value : null;
    }
}
