# ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox

## نمای کلی

این پروژه الگوی Outbox را برای capability فنی `Messaging` نگه می‌دارد.

هدف این پروژه:

- ثبت پیام در همان تراکنشِ تغییر state
- تعریف قرارداد storage برای claim و settle رکوردها
- انتشار رکوردها همراه با retry و backoff نمایی

این پروژه persistence و hosting ندارد؛ store توسط یک provider تأمین می‌شود و اجرای loop
انتشار بر عهده مصرف‌کننده است.

---

## ساختار

- `Models` — `EventOutbox`، `OutboxStatus`، `OutboxLeaseOptions`، `OutboxRetryBackoff`
- `Contracts` — `IOutboxStore`
- `Configurations` — `OutboxPublisherOptions`
- `Services` — `OutboxPollingPublisher`
- `Extensions` — registration

---

## registration

```csharp
services.AddMessagingOutbox(publisher =>
{
    publisher.Destination = "zaminx.messaging.events.v1";
    // WorkerId به‌صورت پیش‌فرض machine name + شناسه process است
});
```

یک provider persistence باید `IOutboxStore` و یک provider broker باید `IMessagePublisher`
را register کند.

---

## اجرا

```csharp
var publisher = serviceProvider.GetRequiredService<OutboxPollingPublisher>();
await publisher.RunAsync(stoppingToken); // از داخل BackgroundService مصرف‌کننده
```

---

## نکات طراحی

- خطاهای contract و argument terminal هستند و retry نمی‌شوند
- backoff نمایی با jitter و سقف زمانی اعمال می‌شود
- claim باید idempotent و مقاوم در برابر چند worker باشد (مسئولیت provider)
- فقط به `Abstractions` و `ZaminX.BuildingBlocks.Domain` وابسته است
