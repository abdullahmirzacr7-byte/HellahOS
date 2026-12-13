namespace HellahOS.Core.Models;

/// <summary>
/// مستويات التطبيق المجمع (ثلاث طبقات بحق الملفات/الوثيقة):
/// Safe = تعديلات آمنة فقط، Moderate = آمن+متوسط، Advanced = كل شيء (يتطلب مسؤول للمتقدم).
/// </summary>
public enum TweakLevel
{
    Safe = 1,
    Moderate = 2,
    Advanced = 3
}
