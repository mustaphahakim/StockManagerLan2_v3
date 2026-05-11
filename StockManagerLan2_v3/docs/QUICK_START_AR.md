# التشغيل السريع - StockManager LAN

## 1. نظرة عامة
يتكون النظام من:
- خادم محلي `Server` يعمل على الجهاز الرئيسي داخل الشبكة المحلية.
- عميل `Client` يعمل على أجهزة المستخدمين.
- قاعدة بيانات `SQL Server Express` على جهاز الخادم.

## 2. المتطلبات
- Windows 7 SP1 أو أحدث.
- .NET Framework 4.8 على جهاز الخادم والعميل.
- SQL Server Express على جهاز الخادم.
- شبكة محلية LAN عاملة بين الأجهزة.

## 3. تجهيز الخادم لأول مرة
1. ثبّت SQL Server Express على جهاز الخادم.
2. نفّذ السكربتات التالية بالترتيب:
   - `database\01_create_database.sql`
   - `database\02_seed_sample_data.sql`
   - `database\03_create_stockapp_login.sql`
3. عدّل ملف:
   - `Server\App\StockManager.Server.Service.exe.config`
4. اضبط القيم التالية:
   - `ListenIp`
   - `ListenPort`
   - `DatabaseServer`
   - `DatabaseName`
   - `DatabaseUser`
   - `DatabasePassword`
   - `DatabaseConnectionString`
   - `BackupFolder`
5. شغّل الخادم.

## 4. تشغيل العميل
1. ثبّت نسخة العميل أو انسخ النسخة المحمولة.
2. عدّل ملف:
   - `Client\Portable\StockManager.Client.WinForms.exe.config`
3. اضبط:
   - `ServerIp`
   - `ServerPort`
   - `ApiBaseUrl`
4. شغّل:
   - `StockManager.Client.WinForms.exe`

## 5. اختبار الاتصال
من جهاز الخادم افتح:
- `http://IP-SERVER:8090/api/settings/ping`

إذا ظهرت رسالة نجاح أو `PONG` فهذا يعني أن الخادم يعمل.

## 6. بيانات الدخول الافتراضية
بحسب بيانات الاختبار الحالية:
- المدير:
  - اسم المستخدم: `admin`
  - كلمة المرور: `ChangeMe123!`
- المستخدم العادي:
  - اسم المستخدم: `user1`
  - كلمة المرور: `User@123`

## 7. ملاحظات مهمة
- النسخ الاحتياطي يعمل من داخل البرنامج.
- الاسترجاع قد يحتاج حساب SQL Server أعلى صلاحية من `stockapp`.
- إذا لم يعمل العميل من جهاز آخر:
  - تأكد من `ListenIp`
  - تأكد من فتح المنفذ `8090`
  - تأكد من `ApiBaseUrl`
