# ZaminX.BuildingBlocks.CrossCutting.Messaging.ActiveMQ

## نمای کلی

این پروژه binding مربوط به **ActiveMQ** روی AMQP برای capability `Messaging` است.

مسئولیت‌ها:

- پیاده‌سازی `IMessagePublisher` برای انتشار پیام روی صف
- پیاده‌سازی `IMessageConsumer` برای دریافت پیام همراه با redelivery policy

---

## registration

```csharp
services.AddActiveMqMessaging(options =>
    configuration.GetSection(ActiveMqOptions.SectionName).Bind(options));
```

options در startup validate می‌شود تا پیکربندی نادرست broker زودهنگام خطا بدهد.

---

## Options

* `Uri` — آدرس AMQP؛ پیش‌فرض `amqp://localhost:5672`
* `Username` / `Password`
* `Queue` — پیش‌فرض `zaminx.messaging.events.v1`
* `DeadLetterQueue` — پیش‌فرض `zaminx.messaging.events.v1.dlq`
* `ReceiveTimeout`
* `MaximumRedeliveries`
* `InitialRedeliveryDelayMilliseconds`

---

## رفتارها

- انتشار پیام به‌صورت persistent یا non-persistent بر اساس `OutboundMessage.Persistent`
- دریافت با `IndividualAcknowledge` و شمارش delivery برای تصمیم‌گیری handler
- callbackهای `AcknowledgeAsync` و `RecoverAsync` روی هر پیام دریافتی

---

## نکات طراحی

- فقط به `Abstractions` وابسته است
- typeهای `Apache.NMS` به مصرف‌کننده نشت نمی‌کنند
- hosting برای consumer loop ارائه نمی‌شود؛ اجرای `RunAsync` بر عهده مصرف‌کننده است
