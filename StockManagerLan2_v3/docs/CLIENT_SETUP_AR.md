# دليل إعداد العميل - StockManager LAN

## 1. الهدف
هذا الدليل مخصص للمستخدم أو الفني الذي سيشغّل برنامج العميل على أجهزة الشبكة.

## 2. خيارات التوزيع
### الخيار الموصى به
- `Installer` عبر Inno Setup

### خيار إضافي
- نسخة `Portable` بالنسخ المباشر

## 3. ملفات العميل المطلوبة
ضع الملفات التالية داخل مجلد العميل:
- `StockManager.Client.WinForms.exe`
- `StockManager.Client.WinForms.exe.config`
- `StockManager.Common.dll`
- `StockManager.Models.dll`
- `Newtonsoft.Json.dll`
- `System.Configuration.ConfigurationManager.dll`

لا يلزم توزيع:
- ملفات `pdb`
- ملفات `log`

## 4. ضبط عنوان الخادم
افتح الملف:
- `StockManager.Client.WinForms.exe.config`

ثم عدّل:
```xml
<add key="ServerIp" value="192.168.100.128" />
<add key="ServerPort" value="8090" />
<add key="ApiBaseUrl" value="http://192.168.100.128:8090/" />
```

استبدل `192.168.100.128` بعنوان جهاز الخادم الفعلي.

## 5. تشغيل العميل
شغّل:
- `StockManager.Client.WinForms.exe`

## 6. اختبار الاتصال
من شاشة الإعدادات داخل البرنامج:
- اضغط `اختبار الاتصال`

إذا ظهرت رسالة نجاح فهذا يعني أن العميل وصل إلى الخادم.

## 7. ملاحظات الاستخدام
- إذا لم يعمل العميل:
  - تحقق من عنوان الخادم في الملف
  - تحقق من فتح المنفذ `8090` على جهاز الخادم
  - تحقق من أن الخادم يعمل أصلًا

## 8. بيانات الدخول الافتراضية
بحسب بيانات الاختبار الحالية:
- المدير:
  - اسم المستخدم: `admin`
  - كلمة المرور: `ChangeMe123!`
- المستخدم العادي:
  - اسم المستخدم: `user1`
  - كلمة المرور: `User@123`
