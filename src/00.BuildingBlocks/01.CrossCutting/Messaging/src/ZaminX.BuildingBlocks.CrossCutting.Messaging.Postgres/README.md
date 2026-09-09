# ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres

## نمای کلی

این پروژه provider مربوط به **PostgreSQL** برای الگوی Outbox در capability `Messaging` است.

مسئولیت‌ها:

- پیاده‌سازی `IOutboxStore` روی PostgreSQL با EF Core
- claim رکوردها با `FOR UPDATE SKIP LOCKED` برای اجرای چند worker
- ثبت خودکار پیام از رویدادهای دامنه در زمان `SaveChanges`

---

## registration

```csharp
services.AddPostgreSqlOutboxStore<AppDbContext>(options => options.Schema = "messaging");
```

در `DbContext` مصرف‌کننده:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
    => modelBuilder.AddEventOutbox("messaging");

protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    => optionsBuilder.AddInterceptors(OutboxSaveChangesInterceptor.Instance);
```

---

## Options

* `Schema` — schema جدول `event_outbox`؛ مقدار پیش‌فرض `messaging` و باید یک identifier ساده باشد

---

## رفتارها

### Capture

`OutboxSaveChangesInterceptor` رویدادهای `IMessageDomainEvent` مربوط به aggregateهای tracked را
در همان `SaveChanges` به رکورد Outbox تبدیل می‌کند و سپس لیست رویدادهای aggregate را پاک می‌کند.

### Claim

یک batch از رکوردهای قابل انتشار با قفل ردیفی و رد کردن ردیف‌های قفل‌شده claim می‌شود.

### Settle

هر رکورد پس از انتشار موفق `Published` و در صورت خطا با زمان تلاش بعدی علامت‌گذاری می‌شود.

---

## نکات طراحی

- فقط به `Abstractions`، `Outbox` و `ZaminX.BuildingBlocks.Domain` وابسته است
- برای ارتباط با PostgreSQL از `Npgsql.EntityFrameworkCore.PostgreSQL` استفاده می‌شود
- شناسه رکورد Outbox فعلاً `long` است
