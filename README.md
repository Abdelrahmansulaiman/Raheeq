# رحيق

نظام عربي محلي لإدارة مبيعات العسل والأرباح والمخزون، مبني على .NET 10.

## تشغيل Windows

```powershell
dotnet run --project src/Raheeq.Desktop/Raheeq.Desktop.csproj
```

تُنشأ قاعدة SQLite تلقائياً تحت `%LOCALAPPDATA%\Raheeq\Data\raheeq.db` ولا تُخزّن بيانات العمل داخل مجلد المصدر.

## تشغيل PWA

```powershell
dotnet run --project src/Raheeq.Mobile/Raheeq.Mobile.csproj
```

افتح رابط `https://localhost:...` الذي تعرضه الطرفية؛ فتح `wwwroot/index.html` كملف مباشر لا يشغّل Blazor. للنشر:

```powershell
dotnet publish src/Raheeq.Mobile/Raheeq.Mobile.csproj -c Release
```

## التحقق

```powershell
dotnet build Raheeq.slnx
dotnet test tests/Raheeq.Tests/Raheeq.Tests.csproj
```

راجع ملفات `docs` لإعداد iPhone وMeta والمزامنة والقواعد المالية.
