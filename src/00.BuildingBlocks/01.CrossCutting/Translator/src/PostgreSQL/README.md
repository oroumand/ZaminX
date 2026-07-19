# ZaminX.BuildingBlocks.CrossCutting.Translator.PostgreSql

## نمای کلی

این پروژه provider مربوط به **PostgreSQL** برای Parrot را نگه می‌دارد و مسئول خواندن، مقداردهی اولیه و ثبت ترجمه‌ها در PostgreSQL است.

---

## Registration

```csharp
builder.Services.AddParrot(parrot =>
{
    parrot.UsePostgreSql(options =>
    {
        options.ConnectionString = "...";
        options.Schema = "public";
        options.TableName = "ParrotTranslations";
    });
});
```

---

## Options

مهم‌ترین گزینه‌ها:

* `ConnectionString`
* `Schema`
* `TableName`
* `CommandTimeoutSeconds`
* `EnsureTableCreated`
* `ReloadMode`
* `ReloadInterval`
* `RegisterMissingKeys`
* `MissingKeyDefaultValueTemplate`
* `SeedTranslations`

---

## رفتارها

### Load

ترجمه‌ها از PostgreSQL خوانده شده و به مجموعه‌ای از `TranslationEntry` تبدیل می‌شوند.

---

### Create Table

در صورت فعال بودن `EnsureTableCreated`، Schema و جدول مورد نیاز به‌صورت خودکار ایجاد می‌شوند.

---

### Seed

در صورت تعریف `SeedTranslations`، داده‌های اولیه در جدول درج می‌شوند. اگر رکوردی با همان `Key` و `Culture` از قبل وجود داشته باشد، از درج مجدد جلوگیری می‌شود.

---

### Reload

در صورت تنظیم `ReloadMode` روی `Periodic`، ترجمه‌ها در بازه زمانی مشخص‌شده توسط `ReloadInterval` مجدداً از PostgreSQL بارگذاری می‌شوند.

---

### Missing Key

در صورت فعال بودن `RegisterMissingKeys`، کلیدهایی که در زمان ترجمه یافت نشوند، به‌صورت خودکار در جدول PostgreSQL ثبت می‌شوند.

---

## نکات طراحی

* این پروژه فقط Provider مربوط به PostgreSQL است.
* هیچ API عمومی یا Endpoint ارائه نمی‌کند.
* فقط به پروژه `Abstractions` وابسته است.
* برای ارتباط با PostgreSQL از کتابخانه **Npgsql** استفاده می‌کند.
* از قابلیت‌های PostgreSQL مانند `CREATE TABLE IF NOT EXISTS` و `INSERT ... ON CONFLICT DO NOTHING` برای ایجاد جدول و جلوگیری از درج داده‌های تکراری استفاده می‌شود.
