# 1. لماذا اخترت هذه التقنية؟
- تم اختيار `C# WinForms + .NET Framework 4.8` لأنّه الأنسب لتوافق `Windows 7 SP1` حتى `Windows 11` مع واجهة EXE حقيقية وخفيفة.
- تم اختيار `Windows Service + OWIN Self-Host Web API 2` للخادم لأنه يوفّر خدمة LAN داخلية مستقرة من دون متصفح أو Electron.
- تم اختيار `SQL Server Express 2014` كقاعدة بيانات مركزية لأنه مناسب لبيئة Windows المحلية ومتعدد المستخدمين ويدعم النسخ الاحتياطي والمعاملات.

# 2. شرح المعمارية العامة للنظام Client/Server
- العميل: `WinForms EXE` عربي RTL على كل جهاز مستخدم.
- الخادم: خدمة Windows على جهاز رئيسي داخل الشبكة.
- قاعدة البيانات: SQL Server Express على نفس الجهاز الرئيسي غالبًا.
- الاتصال: العميل يتصل بالخادم عبر HTTP داخل الشبكة المحلية فقط، والخادم وحده يتصل بقاعدة البيانات.
- منع التعارض: تحديث الكمية يتم داخل `stored procedure` مع `transaction` و`UPDLOCK`.

# 3. هيكلة المشروع كاملة
```text
StockManagerLan/
  StockManagerLan.sln
  src/
    StockManager.Common/
    StockManager.Models/
    StockManager.Data/
    StockManager.Business/
    StockManager.Server.Service/
    StockManager.Client.WinForms/
  database/
    01_create_database.sql
    02_seed_sample_data.sql
  installer/
    client-setup.iss
    build_release.bat
  docs/
    DEPLOYMENT_AR.md
```

# 4. الكود الكامل لكل الملفات
- الكود موجود كاملًا داخل مجلدات الحل أعلاه.
- الملفات الأساسية:
  - `src/StockManager.Server.Service/Program.cs`
  - `src/StockManager.Client.WinForms/MainForm.cs`
  - `src/StockManager.Data/Database.cs`
  - `src/StockManager.Business/Services.cs`

# 5. سكربت قاعدة البيانات كامل
- شغّل الملف `database\01_create_database.sql`.
- بعده شغّل الملف `database\02_seed_sample_data.sql`.

# 6. بيانات تجريبية أولية
- المدير:
  - اسم المستخدم: `admin`
  - كلمة المرور: `Admin@123`
- المستخدم العادي:
  - اسم المستخدم: `user1`
  - كلمة المرور: `User@123`

# 7. ملف الإعدادات
- إعدادات العميل داخل `src\StockManager.Client.WinForms\App.config`.
- إعدادات الخادم داخل `src\StockManager.Server.Service\App.config`.
- عدّل القيم التالية حسب الشبكة:
  - `ListenIp`
  - `ListenPort`
  - `DatabaseServer`
  - `DatabaseName`
  - `DatabaseUser`
  - `DatabasePassword`
  - `BackupFolder`
  - `ServerIp`
  - `ServerPort`
  - `ApiBaseUrl`

# 8. خطوات تشغيل قاعدة البيانات على الجهاز الرئيسي
1. ثبّت `SQL Server Express 2014`.
2. فعّل `TCP/IP` من `SQL Server Configuration Manager`.
3. أنشئ مستخدم SQL باسم `stockapp` أو عدّل بيانات الاتصال في `App.config`.
4. افتح `SQL Server Management Studio`.
5. نفّذ `01_create_database.sql`.
6. نفّذ `02_seed_sample_data.sql`.

# 9. خطوات تشغيل الخادم داخل الشبكة
1. افتح الحل في `Visual Studio 2019 أو 2022`.
2. نفّذ `Restore NuGet Packages`.
3. ابنِ المشروع `Release`.
4. انسخ ناتج `StockManager.Server.Service`.
5. من موجّه أوامر بصلاحية مدير:
   - `StockManager.Server.Service.exe`
   - للتجربة التفاعلية.
6. أو سجّل الخدمة:
   - `sc create StockManagerLanService binPath= "C:\Path\StockManager.Server.Service.exe"`
   - `sc start StockManagerLanService`

# 10. خطوات بناء وتشغيل برنامج العميل EXE
1. افتح الحل.
2. ابنِ `Release`.
3. ملف العميل سيظهر داخل:
   - `src\StockManager.Client.WinForms\bin\Release\net48\`
4. شغّل `StockManager.Client.WinForms.exe`.

# 11. خطوات ربط أجهزة الشبكة المحلية
1. عدّل `App.config` في العميل ليشير إلى IP الجهاز الرئيسي.
2. مثال:
   - `ServerIp=192.168.1.10`
   - `ServerPort=8090`
   - `ApiBaseUrl=http://192.168.1.10:8090/`
3. انسخ مجلد العميل إلى كل جهاز.
4. تأكد من فتح المنفذ `8090` في جدار حماية Windows على الخادم.
5. اختبر من العميل بزر `اختبار الاتصال`.

# 12. خطوات إنشاء النسخة النهائية للتوزيع
1. نفّذ `installer\build_release.bat`.
2. للتوزيع المحمول:
   - انسخ محتويات `src\StockManager.Client.WinForms\bin\Release\net48\`.
3. للتثبيت:
   - افتح `installer\client-setup.iss` ببرنامج Inno Setup.
   - اضغط Compile.

# 13. شرح متطلبات التوافق مع Windows 7 / 8 / 10 / 11
- يتطلب `Windows 7 SP1` على الأقل.
- يجب تثبيت `.NET Framework 4.8`.
- يفضّل تثبيت تحديثات النظام الأساسية لـ Windows 7.
- الخادم والعميل لا يحتاجان إنترنت خارجي أثناء العمل.
- الخدمة تعمل داخل LAN فقط.

# 14. نصائح لتقليل الحجم وتحسين الأداء
- استخدم Build `Release`.
- عطّل أي مضاد فيروس يفحص مجلدات build فقط أثناء البناء إذا كان بطيئًا.
- شغّل SQL Server Express على الجهاز الرئيسي فقط.
- ابقِ ملفات العميل بسيطة من دون مكتبات UI ثقيلة.
- استخدم شبكة LAN سلكية إن أمكن للمؤسسات الصغيرة والمتوسطة.

# 15. قائمة بالمشاكل المحتملة وحلولها
- فشل الاتصال بالخادم:
  - تحقق من `IP/Port` وFirewall.
- فشل تسجيل الدخول:
  - تأكد من تنفيذ `02_seed_sample_data.sql`.
- فشل النسخ الاحتياطي:
  - امنح حساب خدمة SQL أو حساب تشغيل الخادم صلاحية كتابة على `BackupFolder`.
- فشل الاسترجاع:
  - أغلق الاتصالات النشطة وتأكد من أن حساب SQL لديه صلاحية `RESTORE DATABASE`.
- بطء الجداول:
  - تأكد من وجود الفهارس وعدم تشغيل الخادم من جهاز ضعيف جدًا.
- تعارض الكميات:
  - العمليات الحساسة تمر عبر `sp_ProcessStockMovement` فقط، ولا يجب تعديل الكميات يدويًا من SQL أثناء العمل.
