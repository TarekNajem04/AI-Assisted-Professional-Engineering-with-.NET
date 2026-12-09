<div dir="rtl">

# الحدود المعمارية — حيث تُلزَم القواعد وحيث تنثني

## المنطقة الرمادية هي المكان الذي تعيش فيه المعمارية فعلياً

كل قسم سابق في هذا الفصل حجة واحدة متماسكة حول الحدود: المعمارية الطبقية تقسم الأنظمة أفقياً، المعمارية النظيفة والسداسية تعكس التبعيات لحماية المنطق التجاري، فصل الاهتمامات يعزل المسؤوليات، وحقن التبعيات يُركّب تلك المكونات المعزولة في وقت التشغيل. الحجة كانت متسقة عبر الأقسام الخمسة — الحدود عقود هندسية يفرضها المترجم، لا اقتراحات تُوثّق في صفحات الويكي.

لكن كل مهندس طبّق هذه الأنماط في بيئة إنتاجية يصطدم بفئة من القرارات التي لا تحلها الأنماط بوضوح. أين ينتمي دالة مساعدة ثابتة (Static Helper Method) — في مشروع النطاق لأنه يعمل على أنواع نطاقية، أم في نواة مشتركة لأنه مستخدم عبر عدة طبقات؟ أين يجلس اهتمام عابر للقطاعات مثل التسجيل المهيكل أو التتبع الموزع — في طبقة البنية التحتية لأنه يلمس أنظمة خارجية، أم في طبقة التطبيق لأنه مطلوب في كل حالة استخدام؟ ماذا عن DTO يستهلكه كلا طبقة API وطبقة التطبيق — هل ينتمي إلى مشروع التطبيق حيث تُعرّف حالة الاستخدام، أم إلى حزمة عقود مشتركة حيث يحتاجه المستهلكان؟

هذه الأسئلة تُعرّف **المنطقة الرمادية - Gray Zone**: المنطقة التي تُنطبق فيها القواعد المعمارية بشكل غامض، حيث لا يستطيع المترجم فرض قرار واضح، ومن حيث تُقدّم الفرق عادةً بالانحراف الهيكلي البطيء الذي يُنتج في النهاية كرة طين كبرى. المنطقة الرمادية ليست فشلاً في الأنماط المعمارية. إنها خاصية جوهرية لأي نظام حدود يحاول تقسيم واقع مستمر إلى مناطق منفصلة. الاستجابة الهندسية ليست إلغاء المنطقة الرمادية — هذا مستحيل — بل تطوير أطر قرار واضحة للتنقل فيها وتثبيت تلك القرارات حتى لا تُعاد مناقشتها في كل طلب سحب جديد.

## الإطار

```mermaid id="diagram-04-07"
%%{init: {'theme': 'dark', 'themeVariables': { 'primaryColor': '#0a1628', 'primaryTextColor': '#e0e0e0', 'primaryBorderColor': '#1e3a5f', 'lineColor': '#2563eb', 'secondaryColor': '#1e3a5f', 'tertiaryColor': '#0f766e', 'fontSize': '14px' }}}%%
flowchart TB
    subgraph INSIDE ["داخل الحدود"]
        direction TB
        I1["كيانات النطاق<br/>Order, Customer, Product"]
        I2["واجهات النطاق<br/>IOrderRepository, IEventPublisher"]
        I3["حالات الاستخدام<br/>PlaceOrderUseCase"]
        I4["قواعد الأعمال<br/>Pricing, Validation, State"]
    end

    subgraph VIOLATION ["انتهاكات الحدود"]
        direction TB
        V1["النطاق ← EF Core DbContext"]
        V2["حالة الاستخدام ← ILogger<Controller>"]
        V3["الكيان ← JsonSerializer.Serialize()"]
        V4["حالة الاستخدام ← IHttpClientFactory"]
    end

    subgraph GRAY ["المنطقة الرمادية — تتطلب قراراً"]
        direction TB
        G1["طرق مساعدة ثابتة<br/>Money.FromCents()"]
        G2["اهتمامات عابرة للقطاعات<br/>Logging, Metrics, Tracing"]
        G3["DTOs مشتركة<br/>PlaceOrderRequest عبر الطبقات"]
        G4["طرق امتداد<br/>string.ToSnakeCase()"]
        G5["أحداث نطاقية<br/>OrderPlacedEvent payload"]
        G6["سمات التحقق<br/>[Required], [Range] على DTOs"]
    end

    INSIDE -.->|"عقد واضح"| I1
    GRAY -.->|"غامض — يحتاج ADR"| G1
    VIOLATION -.->|"يجب اكتشافه بالاختبارات"| V1

    style INSIDE fill:#0d2818,stroke:#22c55e,color:#e0e0e0
    style VIOLATION fill:#3d0000,stroke:#ef4444,color:#fca5a5
    style GRAY fill:#1a1500,stroke:#f59e0b,color:#fef3c7
```

المخطط يُصنّف كل عنصر في مشروع .NET إلى واحد من ثلاث مناطق. المنطقة الخضراء تحتوي على عناصر ذات وضع واضح: كيانات النطاق تنتمي إلى مشروع Domain، وحالات الاستخدام تنتمي إلى مشروع Application، ومحولات البنية التحتية تنتمي إلى مشروع Infrastructure. المترجم والاختبارات المعمارية تفرض هذه التصنيفات. المنطقة الحمراء تحتوي على انتهاكات — تبعيات تعبر الحدود بالاتجاه الخاطئ، مثل كيان Domain يشير إلى نوع EF Core. تُلتقط هذه الانتهاكات قواعد NetArchTest ويجب التعامل معها كأخطاء بناء. المنطقة الذهبية هي المنطقة الرمادية: عناصر يعتمد وضعها الصحيح على السياق واتفاقيات الفريق وقرارات صريحة تتجاوز ما يفرضه أي نمط معماري. هذا القسم يتناول التنقل في المنطقة الذهبية.

## كود C# — نهجان

### النهج أ — حدود غامضة (الانحراف التدريجي)

<div dir="ltr">

```csharp id="code-04-09"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 06
// النهج أ: OrderService مع التسجيل والتخزين المؤقت و Persistence ونشر الأحداث
// — كل المسؤوليات مختلطة في فئة واحدة بدون عقود حدود واضحة.
// الاهتمامات العابرة للقطاعات تتسلل إلى المنطق التجاري.

using System.Text.Json;
using Microsoft.Extensions.Logging;

// --- أين تنتمي هذه الفئة؟ تشير إلى ILogger (البنية التحتية)،
// IDistributedCache (البنية التحتية)، AppDbContext (البنية التحتية)،
// و IEventPublisher (التطبيق). لا تقع في أي طبقة واضحة. ---

public class OrderService
{
    private readonly AppDbContext _dbContext;
    private readonly IDistributedCache _cache;
    private readonly ILogger<OrderService> _logger;
    private readonly IEventPublisher _eventPublisher;

    public OrderService(
        AppDbContext dbContext,
        IDistributedCache cache,
        ILogger<OrderService> logger,
        IEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _cache = cache;
        _logger = logger;
        _eventPublisher = eventPublisher;
    }

    public async Task<Order?> GetOrderAsync(int orderId)
    {
        // التسجيل: اهتمام عابر مدمج في المنطق التجاري
        _logger.LogInformation("Fetching order {OrderId}", orderId);

        // التخزين المؤقت: اهتمام بنية تحتية مدمج في المنطق التجاري
        var cacheKey = $"order:{orderId}";
        var cached = await _cache.GetStringAsync(cacheKey);
        if (cached is not null)
        {
            _logger.LogInformation("Cache hit for order {OrderId}", orderId);
            return JsonSerializer.Deserialize<Order>(cached);
        }

        // Persistence: تبعية مباشرة لـ EF Core
        var order = await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is not null)
        {
            // التسلسل: اهتمام بنية تحتية مختلط بالنطاق
            await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(order));
        }

        return order;
    }

    public async Task<Order> PlaceOrderAsync(PlaceOrderRequest request)
    {
        _logger.LogInformation("Placing order for customer {CustomerId}",
            request.CustomerId);

        // قاعدة أعمال: التحقق مدمج بجانب البنية التحتية
        if (request.Items.Count == 0)
            throw new InvalidOperationException("Order must have at least one item");

        // قاعدة أعمال: منطق التسعير متداخل مع Persistence
        var total = request.Items.Sum(i => i.UnitPrice * i.Quantity);
        if (total > 10_000m)
        {
            _logger.LogWarning("Large order total: {Total}", total);
        }

        // قاعدة أعمال: انتقالات الحالة مختلطة بتتبع EF Core
        var order = new Order
        {
            CustomerId = request.CustomerId,
            Items = request.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            TotalAmount = total,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();

        // نشر الأحداث: اهتمام عابر آخر في المنطق التجاري
        var @event = new OrderPlacedEvent(order.Id, order.CustomerId, total);
        await _eventPublisher.PublishAsync(@event);

        // إبطال التخزين المؤقت: اهتمام بنية تحتية في المنطق التجاري
        await _cache.RemoveAsync("orders:list");

        _logger.LogInformation("Order {OrderId} placed successfully", order.Id);
        return order;
    }
}

// --- DTO: أين ينتمي PlaceOrderRequest؟ يستهلكه controller API
// وحالة الاستخدام. حالياً يعيش هنا، داخل نفس ملف المنطق التجاري —
// لا حدود طبقة. ---

public record PlaceOrderRequest(
    int CustomerId,
    List<OrderItemDto> Items);

public record OrderItemDto(
    int ProductId,
    int Quantity,
    decimal UnitPrice);
```

</div>

**ما الذي يخطئ في النهج أ:**

1. **لا عقود حدود.** <code dir="ltr">OrderService</code> تعتمد مباشرة على أنواع ملموسة: <code dir="ltr">AppDbContext</code>، <code dir="ltr">IDistributedCache</code>، <code dir="ltr">ILogger<OrderService></code>، <code dir="ltr">IEventPublisher</code>. كل تبعية تمثل طبقة معمارية مختلفة (Persistence، التخزين المؤقت، المراقبة)، لكن جميعها موصولة في فئة واحدة بدون واجهة حدود تفصلها.

2. **الاهتمامات العابرة للقطاعات تصيب المنطق التجاري.** التسجيل والتخزين المؤقت ونشر الأحداث مُنسوجة في كل method. تغيير استراتيجية التخزين المؤقت يتطلب تعديل المنطق التجاري. تغيير مستوى التسجيل يتطلب إعادة ترجمة خدمة النطاق. هذه اهتمامات منفصلة تتشارك مسار تنفيذ واحداً بالصدفة.

3. **وضع DTO غامض.** <code dir="ltr">PlaceOrderRequest</code> يستهلكه طبقة API (controller الذي يستقبل جسم HTTP) وطبقة التطبيق (حالة الاستخدام التي تعالج الطلب). بدون قرار صريح حول أين يعيش DTOs، تتراكم في أي ملف عُدّل حديثاً، متجهة نحو التنفيذ بدلاً من العقد.

4. **الاختبار يتطلب كل التبعيات.** لاختبار <code dir="ltr">PlaceOrderAsync</code> وحدةً، تحتاج <code dir="ltr">AppDbContext</code> حقيقياً أو محاكىاً، و <code dir="ltr">IDistributedCache</code> حقيقياً أو محاكىاً، و <code dir="ltr">ILogger</code> حقيقياً أو محاكىاً، و <code dir="ltr">IEventPublisher</code> حقيقياً أو محاكىاً. سطح الاختبار هو حزمة البنية التحتية الكاملة، لا القاعدة التجارية المختبرة وحدها.

5. **الخدمة غير قابلة للاستبدال.** استبدال EF Core بـ API HTTP يتطلب تعديل <code dir="ltr">OrderService</code> مباشرة. استبدال Redis بذاكرة مؤقتة في الذاكرة يتطلب تعديل الفئة نفسها. كل تغيير في البنية التحتية يلمس المنطق التجاري.

### النهج ب — حدود واضحة مع عقود صريحة

<div dir="ltr">

```csharp id="code-04-10"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 06
// النهج ب: PlaceOrderUseCase يعتمد فقط على واجهات النطاق والتطبيق.
// كل اهتمام عابر للقطاعات خلف واجهة، يملكها طبقة منفصلة،
// وقابل للاستبدال بشكل مستقل.

// --- طبقة النطاق: الواجهات التي يُعرّفها جوهر التطبيق ---
// هذه الواجهات تعيش في ArchitecturePatternsToolkit.Domain أو
// ArchitecturePatternsToolkit.Application — لا في Infrastructure.

public interface IPersistenceService
{
    Task<Order?> GetByIdAsync(int orderId);
    Task SaveAsync(Order order);
    Task InvalidateListCacheAsync();
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null);
    Task RemoveAsync(string key);
}

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent domainEvent);
}

public interface IOrderLoggingService
{
    void LogOrderFetch(int orderId);
    void LogOrderPlaced(int orderId, int customerId, decimal total);
    void LogLargeOrder(decimal total);
    void LogCacheHit(int orderId);
}

// --- طبقة التطبيق: PlaceOrderRequest DTO يعيش هنا، يملكه حالة
// الاستخدام التي تُعرّف العقد. طبقة API وطبقة التطبيق
// تُشيران إلى هذا النوع عبر مشروع مشترك. ---

public record PlaceOrderRequest(
    int CustomerId,
    List<OrderItemDto> Items);

public record OrderItemDto(
    int ProductId,
    int Quantity,
    decimal UnitPrice);

// --- طبقة التطبيق: حالة الاستخدام تعتمد على الواجهات فقط ---
// لا أنواع ملموسة من البنية التحتية. لا إطار تسجيل.
// لا مكتبة تخزين مؤقت. لا ORM. منطق تجاري نقي مُعبَّر عبر عقود.

public class PlaceOrderUseCase
{
    private readonly IPersistenceService _persistence;
    private readonly ICacheService _cache;
    private readonly IEventPublisher _events;
    private readonly IOrderLoggingService _logging;

    public PlaceOrderUseCase(
        IPersistenceService persistence,
        ICacheService cache,
        IEventPublisher events,
        IOrderLoggingService logging)
    {
        _persistence = persistence;
        _cache = cache;
        _events = events;
        _logging = logging;
    }

    public async Task<Order> ExecuteAsync(PlaceOrderRequest request)
    {
        if (request.Items.Count == 0)
            throw new InvalidOperationException("Order must have at least one item");

        var total = request.Items.Sum(i => i.UnitPrice * i.Quantity);
        if (total > 10_000m)
            _logging.LogLargeOrder(total);

        var order = new Order
        {
            CustomerId = request.CustomerId,
            Items = request.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            TotalAmount = total,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _persistence.SaveAsync(order);
        await _events.PublishAsync(new OrderPlacedEvent(
            order.Id, order.CustomerId, total));
        await _cache.RemoveAsync("orders:list");

        _logging.LogOrderPlaced(order.Id, order.CustomerId, total);
        return order;
    }
}

// --- طبقة البنية التحتية: التنفيذات الملموسة ---
// كل محوّل يعيش في Infrastructure، يُنفّذ واجهة واحدة، ويعالج
// اهتماماً واحداً. استبدال Redis بذاكرة مؤقتة في الذاكرة يتطلب
// استبدال CacheService فقط — لا يُلمس أي منطق تجاري.

public class EfPersistenceService : IPersistenceService
{
    private readonly AppDbContext _dbContext;

    public EfPersistenceService(AppDbContext dbContext)
        => _dbContext = dbContext;

    public async Task<Order?> GetByIdAsync(int orderId)
        => await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);

    public async Task SaveAsync(Order order)
    {
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
    }

    public async Task InvalidateListCacheAsync()
        => await Task.CompletedTask;
}

public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;

    public RedisCacheService(IDistributedCache cache)
        => _cache = cache;

    public async Task<T?> GetAsync<T>(string key)
    {
        var raw = await _cache.GetStringAsync(key);
        return raw is null ? default : JsonSerializer.Deserialize<T>(raw);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
        => await _cache.SetStringAsync(key, JsonSerializer.Serialize(value));

    public async Task RemoveAsync(string key)
        => await _cache.RemoveAsync(key);
}

public class StructuredLoggingService : IOrderLoggingService
{
    private readonly ILogger<StructuredLoggingService> _logger;

    public StructuredLoggingService(ILogger<StructuredLoggingService> logger)
        => _logger = logger;

    public void LogOrderFetch(int orderId)
        => _logger.LogInformation("Fetching order {OrderId}", orderId);

    public void LogOrderPlaced(int orderId, int customerId, decimal total)
        => _logger.LogInformation(
            "Order {OrderId} placed for customer {CustomerId}, total {Total}",
            orderId, customerId, total);

    public void LogLargeOrder(decimal total)
        => _logger.LogWarning("Large order total: {Total}", total);

    public void LogCacheHit(int orderId)
        => _logger.LogInformation("Cache hit for order {OrderId}", orderId);
}
```

</div>

**ما الذي يحققه النهج ب:**

1. **كل تبعية لها مالك واضح.** <code dir="ltr">IPersistenceService</code> تُنفّذها البنية التحتية وتستهلكها التطبيق. الواجهة هي عقد الحدود — تعيش في طبقة التطبيق والتنفيذ الملموس يعيش في البنية التحتية. سهم التبعية يشير للداخل.

2. **الاهتمامات العابرة للقطاعات معزولة خلف واجهات.** التسجيل والتخزين المؤقت ونشر الأحداث فئات منفصلة تُنفّذ واجهات منفصلة. استبدال إطار التسجيل أو استبدال Redis بذاكرة مؤقتة في الذاكرة أو تغيير وسيلة نقل الأحداث يتطلب تعديل محوّل واحد فقط، لا المنطق التجاري.

3. **ملكية DTO صريحة.** <code dir="ltr">PlaceOrderRequest</code> يعيش في مشروع Application. طبقة API تُشير إلى مشروع Application للوصول إلى DTO. الطبقتان تتشاركان النوع نفسه عبر مرجع مشروع في وقت الترجمة، لا عبر تكرار أو حزمة مشتركة ملكيتها غير واضحة.

4. **الاختبار يستهدف المنطق التجاري مباشرة.** اختبارات الوحدة لـ <code dir="ltr">PlaceOrderUseCase</code> تحقن تنفيذات محاكاة لأربع واجهات مركزة. لا <code dir="ltr">AppDbContext</code> لـ EF Core. لا اتصال Redis. لا إطار تسجيل. سطح الاختبار هو القاعدة التجارية، لا حزمة البنية التحتية.

5. **البنية التحتية قابلة للاستبدال.** استبدال EF Core بـ API HTTP يعني كتابة تنفيذ جديد لـ <code dir="ltr">IPersistenceService</code> وتغيير تسجيل DI واحد. حالة الاستخدام لا تُعاد ترجمتها.

## التداعيات العملية

### فخاخ المنطقة الرمادية

الفخ الأكثر شيوعاً في المنطقة الرمادية هو **الحالة المشتركة الضمنية** — فئة ثابتة مثل <code dir="ltr">CurrentUser</code> أو <code dir="ltr">DateTimeProvider</code> تصلها عدة طبقات عبر تبعية صريحة. هذه المساعدات الثابتة تتجاوز حقل DI بالكامل، مما يجعلها غير مرئية لنظام الحدود المعمارية. المترجم لا يلتقطها لأن الوصول الثابت لا يُنتج مرجع مشروع. الاختبارات المعمارية لا تلتقطها لأن الإطار يتحقق من اتجاه التبعية لا من الاقتران الثابت. الدفاع الوحيد هو الاتفاقية: المساعدات الثابتة التي تتصل بحالة عابرة للقطاعات يجب تغليفها خلف واجهات وتسجيلها عبر DI، حتى حين يبدو الاختصار غير ضار.

فخ ثانٍ هو **طرق الامتداد على أنواع الأُطر**. طريقة امتداد مثل <code dir="ltr">string.ToSnakeCase()</code> أو <code dir="ltr">IQueryable<T>.Paginate()</code> تبدو وكأنها تنتمي إلى النوع الذي تُمديده لا إلى أي طبقة معمارية. عملياً تتراكم طرق الامتداد في مشروع Shared أو Common تُشير إليه كل طبقة، مما يُنشئ محور تبعية غير مرئي. انتهاك الحدود خفي: كل طبقة تعتمد على مشروع Shared لكن لا طبقة تعتمد على طبقة أخرى من خلاله — المحور يعيش خارج رسم التبعيات الذي تتحقق منه الاختبارات المعمارية. الحل هو تحديد نطاق طرق الامتداد للطبقة التي تستخدمها، أو قبول مشروع Shared كاستثناء موثق وصريح لقواعد التبعيات.

### متى تنثني القواعد ومتى تبقى ملزمة

الحدود المعمارية أدوات هندسية، لا قوانين دينية. قاعدة تمنع التدهور الهيكلي يجب أن تبقى ملزمة مطلقاً: النطاق يجب ألا يُشير أبداً إلى البنية التحتية، وحالات الاستخدام يجب ألا تعتمد أبداً على تنفيذات ملموسة، والكيانات يجب ألا تُسلّل نفسها أبداً. هذه القواعد يفرضها مراجع المشاريع والاختبارات المعمارية لأن الانتهاك يُدخل اقتراناً يتراكم مع التغييرات المستقبلية.

تنثني القواعد لل **اهتمامات عابرة للقطاعات تعمل فعلياً عبر كل الطبقات**. التسجيل المهيكل والتتبع الموزع وانتشار معرّف الارتباط — بنية تحتية يحتاجها كل طبقة. إجبار كل طبقة على تعريف واجهة تسجيل خاصة بها وتسجيل محول خاص بها يُنتج تكراراً بدون أمان. القرار العملي هو تعريف مُجرّد تسجيل واحد في عقد مشتركة، وقبول أن هذا العقد استثناء موثق لرسم التبعيات، والتحقق من الاستثناء عبر مراجعة الكود لا الاختبارات المعمارية.

**اختبار ما إذا كان ينبغي أن تنثني القاعدة: إذا أدى انثناء القاعدة إلى اقتران سيتراكم مع التغييرات المستقبلية، يجب أن تبقى القاعدة ملزمة. إذا أدى الانثناء إلى استثناء واحد ومستقر وموثق لا ينمو مع الوقت، فإن الانثناء مقبول.**

### مواءمة الفريق والتوثيق كإنفاذ للحدود

في فرق تزيد عن ثلاثة مهندسين، تتدهور الحدود المعمارية ليس لأن القواعد خاطئة بل لأنها غير مفهومة بشكل متسق. مطور يتعامل مع DTO كأنه ينتمي إلى طبقة API، وآخر يتعامل معه كأنه ينتمي إلى طبقة التطبيق. كلاهما معقول. كلاهما يُنتج رسم تبعيات مختلفاً. كلاهما صحيح ضمن نموذجه الذهني. النتيجة قاعدة كود يكون فيها المفهوم نفسه له وضع مختلف حسب من عدّله أخيراً.

الحل الهندسي هو **سجلات القرارات المعمارية - Architectural Decision Records (ADRs)**. سجل قرار معماري هو وثيقة قصيرة تُسجّل قراراً معمارياً واحداً، والسياق الذي أنتجه، والبدائل المُعتبرة، وعواقب الخيار. السجلات لا تُغني عن الكود أو الاختبارات — تُغني عن الافتراضات غير المكتوبة التي تُنتج عدم التساقي عبر المطورين.

للمنطقة الرمادية، يُجيب السجل عن أسئلة مثل: "أين تعيش DTOs المشتركة؟" الجواب يُسجّل مرة واحدة — مثلاً، "DTOs المستهلكة بعدة طبقات تعيش في مشروع Application، تُشير إليها طبقة API عبر مرجع مشروع مباشر" — ويتابع كل مطور لاحق القرار المُسجّل دون إعادة مناقشته.

### الاختبار كإنفاذ للحدود

الاختبارات المعمارية تفرض اتجاه التبعية. اختبارات المنطقة الرمادية تفرض **اتفاقيات الوضع** التي لا يستطيع المترجم التحقق منها. اختبار يُؤكد أن لا فئة DTO تظهر في مشروع Domain. اختبار يتحقق من أن لا طريقة مساعدة ثابتة تتصل بـ <code dir="ltr">IHttpContextAccessor</code> مباشرة. اختبار يُؤكد أن كل اهتمام عابر للقطاعات مُسجّل عبر DI وليس متصلاً عبر استدعاءات ثابتة.

هذه الاختبارات تعمل على مستوى مختلف من قواعد NetArchTest التبعية. تتحقق من اتفاقيات اتفق عليها الفريق، مُرمّزة في سجل قرار معماري، ومُؤتمتة كبوابة تراجع. الاختبار لا يتحقق من قاعدة يفرضها المترجم — يتحقق من قاعدة يفرضها الفريق. الفرق جوهري: القواعد التي يفرضها المترجم لا يمكن تجاوزها دون فشل بناء؛ القواعد التي يفرضها الفريق يمكن تجاوزها لكن الاختبار يلتقط التجاوز فوراً، قبل مراجعة الكود، قبل الدمج، قبل الإنتاج.

### DTOs مشتركة عبر الحدود

وضع DTOs هو أحد أكثر القرارات المعمارية في المنطقة الرمادية نقاشاً. البدائل:

- **DTOs في مشروع Application.** حالة الاستخدام تُعرّف العقد. طبقة API تُشير إلى مشروع Application للوصول إلى DTO. هذا وصفة المعمارية النظيفة: الطبقة الداخلية تُعرّف الواجهة، الطبقة الخارجية تستهلكها.

- **DTOs في حزمة عقود مشتركة.** طبقة Application وطبقة API تُشيران إلى مشروع <code dir="ltr">Contracts</code> يحتوي DTOs مشتركة. هذا يمنع اقتران طبقة API بمشروع Application لكنه يُدخل طرفاً ثالثاً يجب إدارة ملكيته وإصداراته.

- **DTOs في مشروع API.** طبقة API تُعرّف العقد وطبقة Application تُشير إلى مشروع API. هذا يعكس سهم التبعية، وهو انتهاك للمعمارية النظيفة ويُعامل كأنه انتهاك حدود لا منطقة رمادية.

النهج الموصى به لمعظم أنظمة .NET: DTOs تعيش في مشروع Application. طبقة API تُشير إلى مشروع Application. هذا يحافظ على سهم التبعية المُشير للداخل ويمنح حالة الاستخدام ملكية عقدها الخاص. المنطقة الرمادية تُحل باختيار الحفاظ على أهم متغير هيكلي — اتجاه التبعية — على تقليل مراجع المشاريع.

### أحداث النطاق كإشارات حدودية

أحداث النطاق عنصر في المنطقة الرمادية له قاعدة وضع واضحة حين يُفهم النمط. **تعريف** الحدث — الفئة التي تُعلن عن الحدث وحمولته — ينتمي إلى مشروع Domain. إنه مفهوم نطاق: شيء حدث في الأعمال قد تهتم أجزاء أخرى بالنظام به. واجهة **ناشر** الحدث تنتمي إلى مشروع Application: حالة الاستخدام تقرر متى تنشر. واجهة **معالج** الحدث تنتمي إلى مشروع Infrastructure: المحول الذي يُنشئ الحدث في وسيط رسائل أو طابور في الذاكرة أو webhook.

هذا التقسيم الثلاثي — تعريف، واجهة، تنفيذ — هو نفس نمط عكس التبعية الذي يتحكم في المستودعات والخدمات. النطاق يُعرّف ما الذي حدث. التطبيق يقرر متى يُبلّغ. البنية التحتية تقرر كيف يُوصَّل. الحدث يعبر الحدود ليس كانتهاك بل كإشارة مقصودة تُوسطها واجهة بين الطبقات.

## جدول المقارنة

| البُعد | حدود واضحة | حدود غامضة | المنطقة الرمادية |
|---|---|---|---|
| **الإشارة** | التبعية تشير للداخل؛ الواجهة يملكها الطبقة الداخلية | أنواع ملموسة تعبر الطبقات؛ لا واجهة حدودية | العنصر مستهلك بعدة طبقات بدون مالك واضح |
| **مبدأ الإنفاذ** | مراجع المشاريع + اختبارات NetArchTest | لا شيء — يعتمد على وعي المطور فقط | اتفاقيات الفريق + سجلات القرارات المعمارية + اختبارات الوضع |
| **انتهاك شائع** | النطاق يُشير إلى البنية التحتية | حالة الاستخدام تعتمد على نوع EF Core ملموس | مساعدات ثابتة تُستدعى بدون DI؛ DTOs مكررة عبر الطبقات |
| **خطر الخطأ** | منخفض — المترجم يلتقط الانتهاكات | عالٍ — الاقتران يتراكم بصمت | متوسط — عدم تساقط عبر المطورين؛ مطورون مختلفون يتخذون قرارات مختلفة لنفس المفهوم |
| **أين يظهر** | خطأ بناء (فوري، واضح) | تكلفة صيانة إنتاجية (متأخرة، منتشرة) | خلافات مراجعة كود ( متقطعة، تعتمد على البشر) |
| **الحل** | إصلاح مرجع المشروع | استخراج واجهة، تسجيل عبر DI | تثبيت القرار في سجل معماري، أتمتة اختبار الوضع |

الجدول يُميّز بين ثلاث فئات من سلوك الحدود. الحدود الواضحة تُنتج أخطاء بناء يُصلحها المطورون فوراً. الحدود الغامضة تُنتج اقتراناً يتراكم حتى تصبح إعادة الهيكلة جهداً على مستوى المشروع. عناصر المنطقة الرمادية تُنتج عدم تساقي يظهر كاحتكاك في مراجعات الكود وتنفيذات مختلفة للمفهوم نفسه وإرباك لمنضمين جدد. كل فئة تتطلب استراتيجية إنفاذ مختلفة: المترجم للحدود الواضحة، واستخراج الواجهات للحدود الغامضة، وقرارات موثقة مع اختبارات وضع مُؤتمتة لعناصر المنطقة الرمادية.

## ختام الفصل: من المعمارية إلى النطاق

أسس هذا الفصل الهيكل المعماري الكامل لنظام .NET: المعمارية الطبقية للتقسيم الأفقي، المعمارية النظيفة والسداسية لعكس التبعية، فصل الاهتمامات لتحديد المسؤوليات، DI للتركيب في وقت التشغيل، والحدود المفروضة مع التنقل العملي في المنطقة الرمادية. الأقسام الستة شكّلت حجة تراكمية: من الأسباب التاريخية التي جعلت .NET الحديث يعمل كما هو (S01)، عبر الأنماط التي تستغل هذه القدرات لبناء تطبيقات مؤسسات قابلة للصيانة (S02–S05)، إلى قرارات الحدود الواقعية التي تحدد ما إذا كانت تلك الأنماط ستصمد أمام فرق الإنتاج والمتطلبات المتغيرة (S06).

السؤال التالي: ما الذي يوضع داخل طبقة النطاق — الدائرة الداخلية التي تحميها المعمارية النظيفة وتُحجب عنها البنية التحتية في المعمارية السداسية؟ يعالج الفصل 05 التصميم الموجه بالنطاق - Domain-Driven Design: السياقات المحدودة، اللغة الشاملة، تصميم المجموعات، أحداث النطاق، وأنماط النمذجة التي تمنح قواعد الأعمال منزلاً تعبيرياً وقابلاً للخصائص والصيانة. الهيكل المعماري من هذا الفصل يوفر الحاوية وآلية التركيب وآليات الإنفاذ؛ الفصل التالي يملؤه بلغة ومنطق النطاق التجاري، موضحاً كيف تُمكّن الحدود المفروضة هنا أنماط نمذجة النطاق التي تتبع.

</div>
