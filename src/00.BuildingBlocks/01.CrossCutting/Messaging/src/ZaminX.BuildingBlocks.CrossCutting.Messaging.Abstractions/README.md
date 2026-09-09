# ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions

## نمای کلی

این پروژه قرارداد مصرفی capability فنی `Messaging` در زمین X را نگه می‌دارد.

هدف این پروژه:

- تعریف شکل transport-neutral پیام
- تعریف قراردادهای publish، consume و handle پیام
- مشخص کردن قرارداد رویداد دامنه‌ای که به‌عنوان پیام از process خارج می‌شود

این پروژه فاقد پیاده‌سازی اجرایی است و به provider خاصی وابسته نیست.

---

## ساختار

- `Contracts`
- `Models`
- `Exceptions`

---

## قراردادهای اصلی

### IMessagePublisher

ارسال یک پیام serialize‌شده به مقصد broker.

### IMessageConsumer

اجرای receive loop روی یک مقصد و تحویل هر پیام به یک delegate.

### IMessageHandler

پردازش یک `MessageEnvelope` دریافتی.

### IMessageDomainEvent

رویداد دامنه‌ای که قرار است به‌عنوان پیام integration منتشر شود.

---

## مدل‌ها

### MessageEnvelope

شکل transport-neutral هر پیام؛ شامل شناسه، نوع، نسخه، زمان، correlation و payload.

### OutboundMessage / InboundMessage

نماینده پیام آماده ارسال و پیام دریافتی به‌همراه callbackهای ack و recover.

---

## نکات طراحی

- این پروژه فقط قرارداد را نگه می‌دارد و نباید منطق اجرایی داشته باشد
- typeهای broker یا ORM نباید وارد این پروژه شوند
- باید پایدار و کم‌تغییر باقی بماند
