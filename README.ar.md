[English](README.md) · **العربية** · [Türkçe](README.tr.md) · [简体中文](README.zh-CN.md)

# PWF Auth · أمثلة VB.NET وC#

ابدأ بواجهة VB.NET لتلاحظ الفرق بين التحقّق من الترخيص وفتح جلسة. يمكنك بعدها تجربة الأوامر نفسها من سطر الأوامر باللغتين.

[v2.2.0](https://github.com/pwfauth/pwfauth-vbnet-examples/releases/tag/v2.2.0) · [PWFAuth 1.11.1](https://www.nuget.org/packages/PWFAuth/1.11.1) · [دليل الترقية](MIGRATION.md) · [بوابة العملاء](https://pwfauth.com/customer) · [شرح بالفيديو](https://youtu.be/9el-Mx-jdGo)

![واجهة ويندوز ببيانات تجريبية](docs/api-explorer.png)

## التشغيل على ويندوز

Windows · .NET 8 SDK · .NET Framework 4.8.1

استخدم تطبيقًا تجريبيًا. أدخل سرّ التطبيق المكوّن من 64 خانة سداسية عشرية في الحقل المخفي، أو عيّن متغيّر البيئة `PWFAUTH_SECRET` للعملية. اختر مفتاحًا أو حسابًا تجريبيًا من التطبيق نفسه. قد يربط تسجيل الدخول الترخيص بهذا الكمبيوتر.

[PwfAuthWinFormsClient](PwfAuthWinFormsClient/) · .NET 8

```powershell
dotnet run --project PwfAuthWinFormsClient/PwfAuthWinFormsClient.vbproj -c Release
```

[PwfAuthConsoleClient](PwfAuthConsoleClient/) · .NET 8

```powershell
dotnet run --project PwfAuthConsoleClient/PwfAuthConsoleClient.vbproj -c Release
```

[PwfAuthCSharpClient](PwfAuthCSharpClient/) · .NET Framework 4.8.1

```powershell
dotnet run --project PwfAuthCSharpClient/PwfAuthCSharpClient.csproj -c Release
```

## جرّب هذه الخطوات

1. في **Activation** اختر **Check key** لفحص المفتاح دون حجز مقعد لجهاز. اختر **Sign in on this PC** لفتح جلسة أو استخدم **Accounts** للدخول باسم المستخدم وكلمة المرور.
2. افحص التحديثات من **App info** وجرّب حفظ قيمة من **Variables**. في **Add-ons / files** حدّث الصلاحيات أو فعّل إضافة أو نزّل ملفًا باسمه.
3. في سطر الأوامر اكتب `help` ثم `key` أو `account`. يزيد الأمر `variables` العدّاد `demo_runs`. اكتب `quit` للخروج. يتطلب بدء التجربة أو نقل الترخيص كتابة `YES` للتأكيد.

![واجهة ويندوز ببيانات تجريبية](docs/files.png)

تتحقّق المكتبة من توقيع الردود بإصدار V2. بعد تسجيل الدخول يبدأ التطبيق بإرسال نبضات دورية، ويغلق عرض الجلسة عند انتهاء صلاحية الوصول. عند التواصل مع الدعم، شارك رقم الدعم المكوّن من ثمانية أرقام إذا ظهر لك. احتفظ بالمفاتيح وكلمات المرور وسرّ التطبيق لنفسك.

نقل الترخيص يفصل **جميع الأجهزة** المرتبطة به. راجع فترة الانتظار قبل تأكيد النقل. يتحقق التطبيق من الملفات قبل حفظها في المكان الذي تختاره، ولا يشغّلها.

## اختبارات محلية دون اتصال بالخدمة

```powershell
.\tests\test.ps1
```

[SDK](https://github.com/pwfauth/pwfauth-dotnet) · [PWF Auth](https://pwfauth.com/) · [YouTube](https://www.youtube.com/@pwfauth) · [MIT](LICENSE)
