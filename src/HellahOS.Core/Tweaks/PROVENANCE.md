# مصادر مكتبات التعديلات

وثائق المكتبات الأصلية قبل إعادة التنظيم حسب الفئة. التعديلات نفسها صارت في مجلدات الفئات.

## BuiltInTweaks.cs


المكتبة المدمجة للتعديلات — كل تعديل يحمل المواصفات الكاملة من القسم 5.
ملاحظة أمنية: لا يوجد هنا أي تعديل يمس Defender أو Firewall أو خدمات الحماية (القسم 14).


## TweaksLibrary2.cs


توسيع مكتبة التعديلات — مستوحاة من أفضل ممارسات أدوات التحسين العربية والعالمية.
كل تعديل يحمل مواصفات القسم 5 كاملة، ولا شيء هنا يمس Defender/Firewall (القسم 14).


## TweaksLibrary3.cs


المكتبة الثالثة — مراجعة حزم تحسين Synez (Interrupt Affinity / Fortnite / WarDogs /
Phantom Blade Zero / Storage & SSD) بعد فحص أمني لكل ملف reg/cmd/bat.

ما تم رفضه أثناء المراجعة (ولا يُضاف أبدًا — القسم 14):
- EnableLUA=0 في ملفات reg الثلاثة: يعطّل UAC بالكامل (مخفي تحت عنوان غير ذي صلة).
- تعطيل BitLocker + PreventDeviceEncryption=1: يزيل تشفير القرص.
- سكربت "Import Synez Power.bat": أول سطر فيه يعطّل كل حمايات Exploit Protection
(Set-ProcessMitigation -Disable للجميع) قبل تحميل خطة طاقة من الإنترنت.
- Timer Fix (bcdedit): تعديلات إقلاع غير قابلة للتراجع عبر المحرك.
- سكربتات Interrupt Affinity: تعتمد على عدد الأنوية وتعديل مقاطعات أجهزة بعينها —
تُترك كخطة مستقبلية، ولا تُنفذ كـ Registry tweak عام.
- تعطيل خدمات WbioSrvc/WerSvc/PcaSvc: تجربة شخصية بعيدة عن الأمان الافتراضي.
ما أُضيف هنا: قيم Registry أحادية، قابلة للتراجع، مع metadata كامل (القسم 5)،
مع إزالة التكرار بين الحزم الثلاث (ملفاتها متطابقة تقريبًا) وعدم تكرار ما هو
موجود أصلًا في BuiltInTweaks/TweaksLibrary2 (Game Mode, SystemResponsiveness,
MouseSpeed, StickyKeys, MenuShowDelay, Telemetry, Activity Feed, Widgets...).


## TweaksLibrary4.cs


المكتبة الرابعة — التعديلات الآمنة المقتبسة من حزمة «Aziz Tweak V1.3» بعد مراجعتها
(توثيقها الكامل في docs/AZIZ_TWEAK_ANALYSIS.md).

المرفوض من الحزمة الأصلية (ولا يُضاف أبدًا — القسم 14):
- إيقاف Windows Defender وخدمة Windows Update (wuauserv): مساس مباشر بالحماية والأمان.
- حذف Microsoft Edge: يكسر WebView2 ومكونات النظام الداخلية (الحزمة نفسها صنفته NOT RECOMMENDED).
- bcdedit /set numproc: تثبيت عدد المعالجات قد يسبب BSOD عند تغيّر العتاد.
- حذف OneDrive بالقوة: قد يفقد المستخدم ملفات سطح المكتب المرتبطة بالسحابة (تحذير الحزمة نفسها).
- Core Parking عبر bcdedit/C-States: تعديلات إقلاع وإدارة طاقة غير قابلة للتراجع عبر المحرك — خطة مستقبلية عبر powercfg فقط.
ما أُضيف هنا: قيم Registry أحادية قابلة للتراجع مع metadata كامل، بعد إزالة التكرار
(Copilot policy موجود في المكتبة الثانية، وتسريع الماوس/StickyKeys/GameDVR في الأولى والثانية).


