# البنية الجديدة للمشروع - Version 2

## 1. الهدف من الفصل
تم فصل مشروع التطوير الجديد `StockManager LAN` عن البنية القديمة المختلطة حتى يصبح:
- أوضح تنظيميًا
- أسهل في الصيانة
- جاهزًا لتطوير `Version 2`
- مستقلًا عن ملفات المشروع القديم غير المستخدمة

## 2. البنية الجديدة
```text
StockManagerLan/
├── src/
│   ├── StockManager.Client.WinForms/
│   ├── StockManager.Server.Service/
│   ├── StockManager.Business/
│   ├── StockManager.Data/
│   ├── StockManager.Common/
│   └── StockManager.Models/
├── database/
├── docs/
├── installer/
├── releases/
├── .build-dotnet/
├── NuGet.Config
└── StockManagerLan.sln
```

## 3. شرح المجلدات
### src
يحتوي على جميع مشاريع الكود المصدرية الخاصة بـ `StockManager LAN`.

### database
يحتوي على سكربتات قاعدة البيانات:
- إنشاء القاعدة
- بيانات البداية
- إنشاء حساب `stockapp`

### docs
يحتوي على جميع الوثائق العربية:
- التشغيل
- إعداد الخادم
- إعداد العميل
- هيكل التسليم
- هذا الملف

### installer
يحتوي على سكربتات وأدوات إعداد التوزيع:
- `client-setup.iss`
- `build_release.bat`
- `build_distribution.bat`

### releases
يحتوي على النسخ المرجعية المستقرة المحفوظة.

### .build-dotnet
مجلد داخلي خاص ببيئة البناء الحالية لتسهيل البناء المحلي في هذا المشروع بعد الفصل.

## 4. لماذا هذا أفضل من البنية القديمة
- لم يعد المشروع الجديد مختلطًا مع:
  - `app`
  - `backend`
  - `dist`
  - `node_modules`
  - سكربتات وملفات تخص المشروع القديم
- أصبح كل ما يخص `Version 2` داخل جذر واضح ومستقل.

## 5. أين يبدأ المطور العمل
في `Version 2` يبدأ المطور من:
- `StockManagerLan.sln`
- ثم المشاريع داخل `src`

## 6. الخطوة التالية بعد هذا الفصل
بعد التأكد من البناء والتشغيل:
- نبدأ فقط بتحسين `Dashboard`
- بدون المساس بالنسخة المرجعية المستقرة
