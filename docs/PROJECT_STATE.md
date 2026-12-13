# Hellah OS — حالة المشروع (ملف إحالة للجلوس القادم)

**المشروع:** Hellah Control Center — أداة Windows 10/11 (C# / WPF / .NET 8)
**الموقع:** `C:/Users/Abdullah/Projects/HellahOS`
**الفرع:** master (base) — أي تعديلات خاصة بيده على فرع `personal`

> هذا الملف يحكي لأي "نيوة" في المحادثة: شو حال المشروع، كيف تشغّله، وشو قواعد العمل. الملفات والكود نفسها هي المصدر الأساسي؛ هذا الملف خريطة.

## 1. البنية
```
src/HellahOS.App        ← WPF UI (أقسام التطبيق)
src/HellahOS.Core/      ← المنطق: Engine, Tweaks, Backup, Cleanup, Repair, Services, Logging, SystemInfo
tests/HellahOS.Core.Tests  ← xunit (مطلوب 8/8 خضراء قبل أي commit)
docs/writing-block.md  ← وثيقة المشروع (المصدر الرسمي للأوامر والقواعد)
```

## 2. أوامر (في bash على هذا المضيف)
```bash
export PATH="$PATH:/c/Program Files/dotnet"
cd C:/Users/Abdullah/Projects/HellahOS
dotnet build          # 0 أخطاء
dotnet test           # 8/8
dotnet run --project src/HellahOS.App    # تشغيل
```
**تنبيه:** أوقف التطبيق قبل البناء (`taskkill /IM HellahOS.App.exe /F`) وإلا يفشل البناء بجدق ملفات DLL (MSB3027). والأخير أُصلح.

## 3. ما صار (حالة v0.2)
- Thème: تدرج بنفسجي + Glow، لون بطاقات `#272136`، أناقة + `#9666D8` أساسي.
- 11 قسم: لوحة (بأوضاع تطبيق مجمع: بسيط/متوسط/احترافي) · الأداء/الألعاب/الخصوصية/التخصيص (تعديلات + بحث + تطبيق مجمع) · خدمات (مجموعات + أزرار آمنة) · تنظيف (فئات + تنظيف شامل) · إصلاح (SFC/DISM/شبكة) · نسخ احتياطي (نقاط استعادة + تراجع التعديلات + تصدير) · تخصيص · حول.
- مكتبة التعديلات: ~30 تعديل (5 أصلية + 13 جديدة + MSI Mode متقدم).
- صلاحيات المسؤول إلزامية (app.manifest) — UAC عند أول تشغيل.
- اختصار على سطح المكتب: «Hellah OS» → يشغّل Debug build الحالي.

## 4. معرفة مفيدة (تحوّلت لدروس)
- `HKLM ...\CurrentVersion\ProductName` يقول «Windows 10» على Windows 11 — اكتشف بـ Build ≥ 22000.
- ملف تحميل مستخدم (7asher) فُحص/شُغّل للتعريف فقط، ثم سُكر — ما يُطبّق.
- الوثيقة الرسمية: `docs/writing-block.md` — القسم 14 (أمان) قاعدة غير قابلة للتفاوض: لا Defender/Firewall/خدمات أساسية.

## 5. الخطة القادمة (لكل من بكرة)
1. قسم **الإعدادات** (مفقود/placeholder): لغة، خيارات السجل، Profiles (موازن/ألعاب/أداء/خصوصية).
2. Publish نسخة نهائية (ملف exe واحد) + وثيقة إصدار.
3. أي طلب جديد للمستخدم — يُنفذ على القاعدة master ثم يُنقل للفرع الخاص عند الطلب.
