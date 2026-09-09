# Messaging

Messaging یکی از capabilityهای خانواده `01.CrossCutting` در زمین X است.

نام فنی این capability `Messaging` است و در وضعیت فعلی نام محصولی جداگانه‌ای ندارد.

---

## هدف

هدف Messaging:

- فراهم کردن قرارداد پایه برای پیام و envelope
- انتقال رویدادهای دامنه به بیرون از process به‌صورت decoupled
- تضمین انتشار تراکنشی رویدادها با الگوی Outbox
- فراهم کردن یک binding مشخص به message broker

---

## مسئله‌ای که حل می‌کند

بدون این capability:

- هر ماژول باید مستقیماً با client یک broker کار کند
- انتشار رویداد و تغییر state در دو تراکنش جدا انجام می‌شود و امکان از دست رفتن پیام وجود دارد
- شکل پیام روی wire در هر نقطه از سیستم متفاوت می‌شود
- منطق retry و backoff در هر مصرف‌کننده تکرار می‌شود

Messaging این نگرانی‌ها را در یک مرز جمع می‌کند.

---

## جایگاه در زمین X

- دسته: BuildingBlocks
- خانواده: `01.CrossCutting`
- نوع: capability

نقشه رسمی ماژول‌ها یک خانواده مستقل `05.Messaging` هم تعریف کرده است. در زمین X تصمیم گرفته شد
که این capability فعلاً داخل خانواده CrossCutting بماند و اجزای Outbox و ActiveMQ به‌صورت
provider همان capability مدل شوند، نه در ApplicationPatterns و Integrations جدا.
جزئیات این تصمیم در `adr-017-messaging-capability-placement.md` ثبت شده است.

---

## چرا در زمین X وجود دارد

- ابزار آماده broker، مرز capability و شکل پیام را استاندارد نمی‌کند
- الگوی Outbox یک نیاز تکرارشونده در سیستم‌های event-driven است
- مصرف‌کننده باید فقط با یک API پایدار داخلی کار کند، نه با API کتابخانه broker
- تغییر broker یا provider persistence نباید به مصرف‌کننده نشت کند

---

## مفاهیم کلیدی

- **MessageEnvelope**: شکل transport-neutral هر پیم integration؛ شامل شناسه، نوع، نسخه، زمان و payload
- **IMessageDomainEvent**: رویداد دامنه‌ای که قرار است به‌عنوان پیام از process خارج شود
- **Outbox**: جدولی که پیام را در همان تراکنشِ تغییر state ثبت می‌کند
- **OutboxPollingPublisher**: کامپوننتی که رکوردهای Outbox را claim، publish و settle می‌کند
- **Provider**: پیاده‌سازی مشخص store یا broker (`Postgres`، `ActiveMQ`)

---

## مدل طراحی

Messaging از الگوی **replacement-based provider capability** استفاده می‌کند.

- یک قرارداد مصرفی کوچک در `Abstractions` تعریف می‌شود
- providerها همان قرارداد را پیاده‌سازی می‌کنند (`ActiveMQ` قرارداد publisher و consumer، `Postgres` قرارداد store)
- registration در خود provider انجام می‌شود
- core runtime مستقل و orchestration پیچیده وجود ندارد

الگوی Outbox یک هماهنگ‌کننده سبک است، نه یک core به معنای core-orchestrated؛
loop انتشار hosted service ندارد و اجرای آن بر عهده مصرف‌کننده است.

---

## ساختار capability

### قرارداد مصرفی

```
IMessagePublisher
IMessageConsumer
IMessageHandler
IMessageDomainEvent
MessageEnvelope
```

### پروژه‌ها

| پروژه | نقش |
| --- | --- |
| `Messaging.Abstractions` | قرارداد مصرفی، envelope، exception سطح capability |
| `Messaging.Outbox` | entity Outbox، قرارداد `IOutboxStore`، `OutboxPollingPublisher`، options و backoff |
| `Messaging.Postgres` | پیاده‌سازی `IOutboxStore` روی PostgreSQL با EF Core و `OutboxSaveChangesInterceptor` |
| `Messaging.ActiveMQ` | پیاده‌سازی `IMessagePublisher` و `IMessageConsumer` روی ActiveMQ / AMQP |

---

## الگوی اجرا

### در startup

- provider broker با `AddActiveMqMessaging(...)` register و options آن validate می‌شود
- store با `AddPostgreSqlOutboxStore<TContext>(...)` register می‌شود
- `AddMessagingOutbox(...)` قرارداد publisher و `OutboxPollingPublisher` را register می‌کند

### در runtime نوشتن

- aggregate رویداد `IMessageDomainEvent` تولید می‌کند
- `OutboxSaveChangesInterceptor` در همان `SaveChanges` رکورد Outbox را می‌سازد

### در runtime انتشار

- مصرف‌کننده `OutboxPollingPublisher` را از یک worker خودش صدا می‌زند
- publisher رکوردها را claim، publish و در صورت خطا با backoff نمایی retry می‌کند

---

## قواعد مرزی

- options provider فقط در registration استفاده می‌شوند و وارد قرارداد مصرفی نمی‌شوند
- typeهای ActiveMQ و EF Core به مصرف‌کننده نشت نمی‌کنند
- خطاهای contract و argument در Outbox terminal در نظر گرفته می‌شوند و retry نمی‌شوند
- schema جدول Outbox قابل پیکربندی است و مقدار پیش‌فرض آن `messaging` است
- نام صف پیش‌فرض ActiveMQ `zaminx.messaging.events.v1` است

---

## نحوه استفاده

```csharp
services.AddActiveMqMessaging(options =>
    configuration.GetSection(ActiveMqOptions.SectionName).Bind(options));

services.AddPostgreSqlOutboxStore<AppDbContext>(options => options.Schema = "messaging");

services.AddMessagingOutbox(publisher => publisher.Destination = "zaminx.messaging.events.v1");
```

در `DbContext` مصرف‌کننده:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
    => modelBuilder.AddEventOutbox("messaging");

protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    => optionsBuilder.AddInterceptors(OutboxSaveChangesInterceptor.Instance);
```

---

## سناریوهای استفاده

- انتشار رویدادهای دامنه یک ماژول به سایر ماژول‌ها یا سرویس‌ها
- integration بین modular monolith و سرویس‌های بیرونی روی ActiveMQ
- تضمین at-least-once delivery برای رویدادهای مهم

---

## نسبت با سایر ماژول‌ها

- به `ZaminX.BuildingBlocks.Domain` برای `Entity`، `AggregateRoot` و `IDomainEvent` وابسته است
- در کنار Axiom برای persistence مصرف‌کننده استفاده می‌شود
- مکمل `Relay` است؛ Relay dispatch درون‌process را انجام می‌دهد و Messaging انتقال برون‌process را

---

## تست

هر پروژه یک test project واحد در `tests/` دارد (xUnit):

- `Abstractions.Tests` — ساخت و serialize و deserialize envelope و کدهای exception
- `Outbox.Tests` — state machine مربوط به `EventOutbox`، backoff و رفتار `OutboxPollingPublisher` با fake
- `Postgres.Tests` — متادیتای مدل EF و رفتار `OutboxSaveChangesInterceptor` روی EF InMemory
- `ActiveMQ.Tests` — validation مربوط به `ActiveMqOptions`

integration test روی PostgreSQL و broker واقعی (مثلاً با Testcontainers) هنوز اضافه نشده است.

---

## محدودیت‌ها

- الگوی Inbox و idempotency سمت دریافت در این نسخه پوشش داده نشده است
- hosting برای polling publisher و consumer ارائه نمی‌شود
- فقط یک provider persistence (PostgreSQL) و یک broker (ActiveMQ) پیاده‌سازی شده است
- شناسه Outbox فعلاً `long` است و قابل پیکربندی نیست

---

## تصمیم‌های باز

- تبدیل خانواده مستقل `05.Messaging` به محل رسمی این capability
- اضافه شدن نام محصولی
- افزودن hosting رسمی و الگوی Inbox
- provider persistence دوم (SQL Server)

---

## ارجاع‌ها

- `docs/04.decision-records/adr/adr-017-messaging-capability-placement.md`
- `docs/06.guidelines/crosscutting-design.md`
- `docs/03.modules/00.BuildingBlocks/05.Messaging/index.md`
- `docs/03.modules/00.BuildingBlocks/01.CrossCutting/index.md`
