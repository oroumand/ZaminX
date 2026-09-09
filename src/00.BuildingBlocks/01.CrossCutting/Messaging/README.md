# Messaging

Messaging یکی از capabilityهای خانواده `01.CrossCutting` در زمین X است.

نام فنی این capability `Messaging` است و در وضعیت فعلی نام محصولی جداگانه‌ای ندارد.

Messaging زیرساخت پایه برای انتقال رویدادهای دامنه به بیرون از process را فراهم می‌کند:
قرارداد پیام، الگوی Outbox برای انتشار تراکنشی، و یک binding برای message broker.

مرجع اصلی طراحی و تصمیم‌ها در docs است:

- `docs/03.modules/00.BuildingBlocks/01.CrossCutting/messaging.md`
- `docs/04.decision-records/adr/adr-017-messaging-capability-placement.md`

---

## پروژه‌ها

| پروژه | نقش |
| --- | --- |
| `ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions` | قرارداد مصرفی: envelope پیام، `IMessagePublisher`، `IMessageConsumer`، `IMessageHandler`، `IMessageDomainEvent` |
| `ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox` | الگوی Outbox: entity، قرارداد store، و polling publisher بدون hosting |
| `ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres` | پیاده‌سازی Outbox store روی PostgreSQL با EF Core و interceptor مربوط به `SaveChanges` |
| `ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ` | binding به ActiveMQ روی AMQP برای publish و consume پیام |

---

## registration

```csharp
// broker binding
services.AddActiveMqMessaging(options => configuration.GetSection(ActiveMqOptions.SectionName).Bind(options));

// outbox store روی DbContext مصرف‌کننده
services.AddPostgreSqlOutboxStore<AppDbContext>(options => options.Schema = "messaging");

// polling publisher (اجرای loop بر عهده مصرف‌کننده است)
services.AddMessagingOutbox(publisher => publisher.Destination = "zaminx.messaging.events.v1");
```

`DbContext` مصرف‌کننده باید جدول را map کند و interceptor را اضافه کند:

```csharp
modelBuilder.AddEventOutbox("messaging");
optionsBuilder.AddInterceptors(OutboxSaveChangesInterceptor.Instance);
```

---

## pack

باید از ریشه solution اجرا شود (`src/00.BuildingBlocks/01.CrossCutting/Messaging`):

```bash
dotnet pack Messaging.slnx -c Release -o ./artifacts
```
