# ADR 017: جایگذاری capability مربوط به Messaging در خانواده CrossCutting

## وضعیت

پذیرفته‌شده

---

## تاریخ

2026-09-09

---

## زمینه

قابلیتی برای انتقال رویدادهای دامنه به بیرون از process از یک پروژه دیگر به زمین X منتقل شد.
این قابلیت از چهار بخش تشکیل شده است:

- قرارداد پیام و envelope و قراردادهای publisher و consumer
- الگوی Outbox شامل entity، قرارداد store و کامپوننت polling
- پیاده‌سازی store روی PostgreSQL با EF Core و interceptor مربوط به `SaveChanges`
- یک binding به ActiveMQ روی AMQP

نقشه رسمی ماژول‌ها این اجزا را در سه محل جدا قرار می‌دهد:

- قرارداد پایه messaging در خانواده مستقل `05.Messaging`
- الگوی Outbox در دسته `ApplicationPatterns`
- اتصال به broker در دسته `Integrations`

این تقسیم با اسناد موجود هم‌راستاست، اما در وضعیت فعلی پروژه:

- خانواده `05.Messaging` هنوز هیچ پیاده‌سازی و ساختار solution ندارد
- دسته `Integrations` هنوز در `src` وجود ندارد
- این اجزا از نظر چرخه انتشار و نسخه‌گذاری به یکدیگر وابسته‌اند
- شکستن آن‌ها به سه capability جدا در اولین ورود، هزینه ساختاری و مستندسازی بالایی دارد

هدف این تصمیم انتخاب یک محل واحد، منسجم و کم‌هزینه برای نسخه اول این قابلیت است،
بدون اینکه امکان جابه‌جایی بعدی از بین برود.

---

## تصمیم

capability مربوط به messaging با نام فنی `Messaging` در خانواده `01.CrossCutting` قرار می‌گیرد.

- الگوی Outbox و پیاده‌سازی PostgreSQL و binding مربوط به ActiveMQ به‌عنوان provider همان capability مدل می‌شوند
- naming پروژه‌ها از الگوی `ZaminX.BuildingBlocks.CrossCutting.Messaging.<Provider>` پیروی می‌کند
- خانواده `05.Messaging` در docs به‌عنوان مرجع مفهومی باقی می‌ماند و به این تصمیم ارجاع می‌دهد
- انتقال بعدی این capability به یک خانواده یا دسته مستقل نیازمند ADR جدید است

---

## پیامدها

### پیامدهای مثبت

- نسخه اول با یک solution، یک محل docs و یک ADR ارائه می‌شود
- اجزای هم‌نسخه در کنار هم می‌مانند و چرخه انتشار ساده می‌شود
- الگوی provider خانواده CrossCutting دوباره استفاده می‌شود و ساختار قابل پیش‌بینی می‌ماند

### پیامدها و هزینه‌ها

- این تصمیم با چند جمله در اسناد `01.CrossCutting/index.md`، `05.Messaging/index.md`،
  `04.DataAndPersistence/index.md` و `adr-003` ناهماهنگ است و آن اسناد باید به این ADR ارجاع دهند
- مرز بین capability و pattern و integration در این محل کمتر صریح است
- در صورت افزوده شدن broker یا provider persistence دوم، احتمال بازبینی این تصمیم بالا می‌رود
- دسته `Integrations` همچنان بدون نمونه مرجع باقی می‌ماند
