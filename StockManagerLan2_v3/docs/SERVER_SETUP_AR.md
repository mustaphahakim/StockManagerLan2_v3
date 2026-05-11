# دليل إعداد الخادم - StockManager LAN

## 1. الهدف
هذا الدليل مخصص للفني أو مسؤول النظام الذي سيقوم بتجهيز جهاز الخادم داخل الشبكة المحلية.

## 2. محتويات مجلد الخادم
ضع الملفات التالية داخل مجلد مثل:
- `C:\StockManagerLan\Server\App`

الملفات المطلوبة:
- `StockManager.Server.Service.exe`
- `StockManager.Server.Service.exe.config`
- `StockManager.Business.dll`
- `StockManager.Common.dll`
- `StockManager.Data.dll`
- `StockManager.Models.dll`
- `Microsoft.Owin.dll`
- `Microsoft.Owin.Host.HttpListener.dll`
- `Microsoft.Owin.Hosting.dll`
- `Newtonsoft.Json.dll`
- `Owin.dll`
- `System.Configuration.ConfigurationManager.dll`
- `System.Diagnostics.EventLog.dll`
- `System.Net.Http.Formatting.dll`
- `System.Security.Principal.Windows.dll`
- `System.ServiceProcess.ServiceController.dll`
- `System.Web.Http.dll`
- `System.Web.Http.Owin.dll`

لا يلزم توزيع:
- ملفات `pdb`
- ملفات `log`

## 3. تجهيز SQL Server
1. ثبّت `SQL Server Express`.
2. افتح `SQL Server Management Studio`.
3. نفّذ السكربتات التالية بالترتيب:
   - `01_create_database.sql`
   - `02_seed_sample_data.sql`
   - `03_create_stockapp_login.sql`

## 4. إعداد ملف الخادم
عدّل الملف:
- `StockManager.Server.Service.exe.config`

القيم الأساسية:
- `ListenIp`
- `ListenPort`
- `DatabaseServer`
- `DatabaseName`
- `DatabaseUser`
- `DatabasePassword`
- `DatabaseConnectionString`
- `BackupFolder`

مثال:
```xml
<add key="ListenIp" value="192.168.100.128" />
<add key="ListenPort" value="8090" />
<add key="DatabaseServer" value="DESKTOP-9HOEMV3\SQLEXPRESS" />
<add key="DatabaseName" value="StockManagerLanDb" />
<add key="DatabaseUser" value="stockapp" />
<add key="DatabasePassword" value="ChangeMe123!" />
```

## 5. فتح المنفذ داخل Windows
نفّذ كمسؤول:
```powershell
netsh http add urlacl url=http://192.168.100.128:8090/ sddl=D:(A;;GX;;;WD)
netsh advfirewall firewall add rule name="StockManager LAN 8090" dir=in action=allow protocol=TCP localport=8090
```

استبدل `192.168.100.128` بعنوان جهاز الخادم الفعلي.

## 6. تشغيل الخادم
### تشغيل يدوي
شغّل:
- `StockManager.Server.Service.exe`

### تشغيل كخدمة Windows
نفّذ كمسؤول:
```cmd
sc create StockManagerLanService binPath= "C:\StockManagerLan\Server\App\StockManager.Server.Service.exe"
sc start StockManagerLanService
```

## 7. اختبار الخادم
من نفس الجهاز افتح:
- `http://IP-SERVER:8090/api/settings/ping`

## 8. النسخ الاحتياطي والاسترجاع
- النسخ الاحتياطي يعمل بحساب التطبيق الحالي إذا كانت صلاحيات الكتابة متوفرة على `BackupFolder`.
- الاسترجاع قد يفشل إذا لم يملك حساب SQL الحالي صلاحية `RESTORE DATABASE`.
- هذا السلوك طبيعي وليس بالضرورة مشكلة في ملف النسخة الاحتياطية.
