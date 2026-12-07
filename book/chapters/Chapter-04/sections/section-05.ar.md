<div dir="rtl">

# حقن التبعيات على نطاق واسع — حين يصبح الحقل هو الهيكل المعماري

## الانعكاس الذي يعكس كل شيء

الصدمة الحقيقية لحقن التبعيات - Dependency Injection على نطاق المؤسسات ليست أنه يُفك الاقتران بين الفئات. بل أن **تكوين DI نفسه يصبح artifact النظام الأكثر حيوية** — أكثر تأثيراً من منطق الأعمال الذي يُوصّل بينه. خطأ واحد في عمر خدمة داخل حقل DI يتضمن ثلاثمائة تسجيل سيُنتج تلفاً بيانات متقطعاً، وحالة تزامن - Race Conditions تختفي تحت المُصحّح البرمجي، وأداءً يتدهور لا يستطيع أي محلّل أداء إضافته لمسؤول واحد. الحقل ليس أنابيب. إنه المخطط الهيكلي.

هذا الانعكاس في الأهمية يتبع مساراً يمكن التنبؤ به في مشاريع .NET. في بداية حياة النظام، الحقل صغير — بضع تسجيلات في <code dir="ltr">Program.cs</code>، كل واحد منها واضح، كل تبعية يمكن تتبعها بسهولة. يضيف الفريق خدمات كلما بُنيت الميزات، وملف التسجيل ينمو بالإضافة بدلاً من التصميم. عند حدود خمسين تسجيلاً، يظهر أول عدم تطابق: مستودع Scoped محقون في خدمة Singleton، ضار في اختبار المستخدم المفرد، كارثي تحت الحمل المتزامن. عند مئة تسجيل، يصبح الحقل معمارية مخفية — لا مخطط يوثقها، ولا مراجعة تفحصها، ولا اختبار يتحقق منها. الفشل ليس في أي فئة فردية. إنه في الرسم التخطيطي الذي يربطها.

جذر التركيب - Composition Root هو المكان الوحيد الذي يُجمع فيه هذا الرسم، وهو أيضاً المكان الذي يكون فيه النظام في أقصى هشاشته. كل خدمة، وكل قرار عمر، وكل مزخرف، وكل تسجيل بمفتاح يتدفق عبر هذه النقطة الواحدة. معاملته كأنابيب روتينية — كملف يُلحق به بدلاً من معمارية تُصمم — يحوّل أهم artifact في النظام إلى أقلها مراجعة. الأقسام التالية توضح أوضاع الفشل التي ينتجها هذا وهذه الانضباط البنيوي الذي يمنعها.

## الإطار

```mermaid id="diagram-04-06"
%%{init: {'theme': 'dark', 'themeVariables': { 'primaryColor': '#1a1a2e', 'primaryTextColor': '#e0e0e0', 'primaryBorderColor': '#16213e', 'lineColor': '#0f3460', 'secondaryColor': '#0f3460', 'tertiaryColor': '#533483', 'fontSize': '14px' }}}%%
graph TB
    subgraph DI Container ["حقل DI — حل الأعمار"]
        subgraph Registration ["طبقة التسجيل"]
            R1["خدمات Singleton<br/>IServiceProvider"]
            R2["خدمات Scoped<br/>DbContext, UnitOfWork"]
            R3["خدمات Transient<br/>IEmailSender, IValidator"]
            R4["خدمات معتمدة<br/>على المفاتيح<br/>IStorage['azure']<br/>IStorage['local']"]
        end

        subgraph Decorator Chain ["سلسلة المزخرف"]
            D1["الخدمة الأساسية<br/>OrderService"]
            D2["مزخرف التسجيل<br/>ILoggingDecorator<T>"]
            D3["مزخرف التخزين المؤقت<br/>ICachingDecorator<T>"]
            D4["مزخرف التحقق<br/>IValidationDecorator<T>"]
            D5["الكائن المحلّ النهائي"]
        end

        subgraph Lifetime Rules ["قواعد التوافق"]
            LR1["Singleton ← قد تعتمد على ← Singleton"]
            LR2["Scoped ← قد تعتمد على ← Singleton أو Scoped"]
            LR3["Transient ← قد تعتمد على ← أي عمر"]
            LR4["⚠ Scoped داخل Singleton = نطاق مُلتقط (خطأ)"]
        end
    end

    subgraph Module DI ["التسجيل المعياري لـ DI"]
        M1["وحدة المصادقة<br/>AddAuthServices()"]
        M2["وحدة الطلبات<br/>AddOrderServices()"]
        M3["وحدة المدفوعات<br/>AddPaymentServices()"]
        M4["وحدة البنية التحتية<br/>AddInfrastructureServices()"]
    end

    subgraph Resolution ["مسار الحل"]
        T1["طلب الخدمة"]
        T2["محلل الخدمة"]
        T3["فحص العمر"]
        T4["سلسلة المزخرف"]
        T5["الكائن المُعاد"]
    end

    Registration --> D1
    D1 --> D2 --> D3 --> D4 --> D5
    M1 --> R1
    M2 --> R2
    M3 --> R3
    M4 --> R4
    T1 --> T2 --> T3 --> T4 --> T5

    classDef singleton fill:#1a1a2e,stroke:#e94560,stroke-width:2px,color:#e0e0e0
    classDef scoped fill:#0f3460,stroke:#0f9b8e,stroke-width:2px,color:#e0e0e0
    classDef transient fill:#533483,stroke:#a855f7,stroke-width:2px,color:#e0e0e0
    classDef keyed fill:#2d132c,stroke:#f59e0b,stroke-width:2px,color:#e0e0e0
    classDef warning fill:#3d0000,stroke:#ef4444,stroke-width:3px,color:#fca5a5

    class R1 singleton
    class R2 scoped
    class R3 transient
    class R4 keyed
    class LR4 warning
```

الرسم أعلاه يكشف البنية الواقعية: على نطاق واسع، تسجيل DI ليس خطوة تهيئة — إنه **نظام متعدد الطبقات** يحمل مخططه التبعي وقيود أعماره وأوضاع فشله الخاصة. كل خدمة في الحقل تخضع لقواعد ينتج انتهاكها أخطاء لا تظهر في الاختبارات المعيارية.

ثلاث ملاحظات بنيوية تتبع مباشرة من هذا الرسم وتشكّل كل ما بعده في القسم. أولاً، طبقة التسجيل ومسار الحل اهتمامان منفصلان: التسجيلات تعرّف الرسم بينما الحل يجتازه. الخلط بينهما — الاعتقاد أن التسجيل "مجرد سطر كود" — يقود الفرق إلى تجاهل مسار الحل حتى يفشل في الإنتاج. ثانياً، قواعد العمر ليست اقتراحات. مصفوفة التوافق في الرسم هي المواصفة الدقيقة التي يفرضها الحقل الافتراضي وقت التحقق، وتحذير النطاق المُلتقط هو أغلى فئة أخطاء في الأنظمة الحقيقية. ثالثاً، سلسلة المزخرف هي المكان الذي تُعطى فيه الاهتمامات المستعرضة بنية؛ حقل بلا مزخرف يدفع تلك الاهتمامات إلى داخل منطق الأعمال، وهذا بالضبط الاقتران الذي يبرهن عليه نهج A في القسم.

## كود C#: نهجان

### النهج A — التسجيل الأحادي (نمط مضاد)

<div dir="ltr">

```csharp id="code-04-07"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 05
// النهج A: ملف Program.cs ضخم واحد — كل الخدمة مسجلة في مكان واحد،
// أعمار خاطئة، لا سلاسل مزخرف، لا معيارية.

using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// --- كل الخدمة مكدّسة في قائمة مسطحة واحدة ---

// DbContext مسجل كـ Singleton (خطأ — EF Core DbContext ليس آمناً للتزامن)
builder.Services.AddSingleton<AppDbContext>(
    _ => new AppDbContext(builder.Configuration.GetConnectionString("Default")!));

// المستودع يعتمد على DbContext — لكن DbContext هو Singleton بينما المستودع Scoped
// هذا يعني أن كل طلب Scoped يحصل على نفس كائن DbContext — تلف بيانات
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

// UnitOfWork خاطئ أيضاً — خلط Singleton و Scoped
builder.Services.AddSingleton<IUnitOfWork, EfUnitOfWork>();

// خدمات يجب أن تكون Singleton هي Transient (هدر أداء)
builder.Services.AddTransient<IConfiguration, ConfigurationManager>();
builder.Services.AddTransient<IEmailService, SmtpEmailService>();

// HttpClient مسجل كـ Transient — لا تجميع اتصالات، خطر نفاد المنافذ
builder.Services.AddTransient<HttpClient>();

// خدمة التسجيل مسجلة كـ Singleton — لكنها تحمل حالة لكل طلب
builder.Services.AddSingleton<ILoggingService, RequestLoggingService>();

// خدمة الدفع — مسجلة كـ Transient لكنها تحمل موارد ثقيلة
builder.Services.AddTransient<IPaymentService, StripePaymentService>();

// لا خدمات معتمدة على المفاتيح — التبديل بين مزودات الدفع يتطلب منطقاً يدوياً
// لا سلاسل مزخرف — الاهتمامات المستعرضة تُعالج داخل منطق الأعمال
// لا فحوصات صحة — لا طريقة للتحقق من توفر التبعيات الخارجية

var app = builder.Build();

app.MapGet("/orders/{id}", async (int id, IOrderRepository repo) =>
{
    // هذا IOrderRepository يحل خدمة Scoped تعتمد على DbContext Singleton.
    // تحت طلبات متزامنة، حالة DbContext تتسرب بين الطلبات.
    var order = await repo.GetByIdAsync(id);
    return order is not null ? Results.Ok(order) : Results.NotFound();
});

app.MapPost("/orders", async (Order order, IOrderRepository repo, IUnitOfWork uow) =>
{
    repo.Add(order);
    await uow.SaveChangesAsync(); // UnitOfWork يشارك نفس DbContext المُتلف
    return Results.Created($"/orders/{order.Id}", order);
});

app.Run();
```

</div>

**ما الذي ينكسر في النهج A:**

1. **Singleton DbContext** — EF Core <code dir="ltr">DbContext</code> ليس آمناً للتزامن. الطلبات المتزامنة التي تشارك كائناً واحداً تُتلف حالة <code dir="ltr">ChangeTracker</code>، تُنتج <code dir="ltr">InvalidOperationException</code>، وتمسّ تعديلات الكيانات بصمت.
2. **Transient HttpClient** — لا تجميع اتصالات. تحت الحمل، يستنفد التطبيق المنافذ المتاحة مُنتجاً أخطاء <code dir="ltr">SocketException</code>.
3. **Singleton ILoggingService** — تحمل حالة <code dir="ltr">CorrelationId</code> لكل طلب. في حمل متزامن، يكتب معرف ارتباط طلب فوق آخر، مُدمّراً مسارات التدقيق.
4. **لا سلاسل مزخرف** — كل خدمة تضيف يدوياً التسجيل والتخزين المؤقت والتحقق داخل منطق أعمالها، مُنتهكةً مبدأ المسؤولية الفردية.
5. **لا فحوصات صحة** — أخطاء Stripe أو قاعدة البيانات تنتقل كأخطاء 500 خام مع نقطة تشخيصية.

### النهج B — التسجيل المعياري بالأعمار الصحيحة

<div dir="ltr">

```csharp id="code-04-08"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 05
// النهج B: DI على مستوى الوحدة بأعمار صحيحة، سلاسل مزخرف،
// خدمات معتمدة على المفاتيح، نمط المصنع، مسح Scrutor، فحوصات صحة.

using Microsoft.EntityFrameworkCore;
using Scrutor;

// ============================================================
// الوحدة: البنية التحتية
// ============================================================
public static class InfrastructureModule
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext بشكل صحيح Scoped — كائن واحد لكل طلب HTTP
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Default")));

        // HttpClient عبر المصنع — تجميع اتصالات، مرونة، أسماء مُعاملات
        services.AddHttpClient("ExternalApi", client =>
        {
            client.BaseAddress = new Uri(configuration["ApiBaseUrl"]!);
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());

        // مسح Scrutor التلقائي — فحص المجموعة لكل implements لـ IDisposable, IScoped, ISingleton
        services.Scan(scan => scan
            .FromAssemblyOf<InfrastructureModule>()
            .AddClasses(classes => classes.WithAttribute<RegisterScopedAttribute>())
            .AsImplementedInterfaces()
            .WithScopedLifetime()
            .AddClasses(classes => classes.WithAttribute<RegisterSingletonAttribute>())
            .AsImplementedInterfaces()
            .WithSingletonLifetime()
        );

        return services;
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
}

// ============================================================
// الوحدة: الطلبات
// ============================================================
public static class OrdersModule
{
    public static IServiceCollection AddOrders(this IServiceCollection services)
    {
        // الخدمة الأساسية — Scoped، تعيش لطلب واحد
        services.AddScoped<IOrderService, OrderService>();

        // المستودع — Scoped، يشارك عمر DbContext (صحيح)
        services.AddScoped<IOrderRepository, OrderRepository>();

        // سلسلة المزخرف — تلف IOrderService باهتمامات مستعرضة
        // الترتيب: التحقق ← التسجيل ← التخزين المؤقت ← OrderService الأساسي
        services.Decorate<IOrderService, ValidationOrderDecorator>();
        services.Decorate<IOrderService, LoggingOrderDecorator>();
        services.Decorate<IOrderService, CachingOrderDecorator>();

        return services;
    }
}

// ============================================================
// الوحدة: المدفوعات — خدمات معتمدة على المفاتيح (.NET 8+)
// ============================================================
public static class PaymentsModule
{
    public static IServiceCollection AddPayments(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // خدمة معتمدة على المفاتيح — حل بالمفتاح عند التشغيل
        services.AddKeyedScoped<IPaymentProvider, StripePaymentProvider>(
            "stripe",
            (_, _) => new StripePaymentProvider(configuration["Stripe:ApiKey"]!));

        services.AddKeyedScoped<IPaymentProvider, PaypalPaymentProvider>(
            "paypal",
            (_, _) => new PaypalPaymentProvider(configuration["Paypal:ClientId"]!));

        // نمط المصنع — حل مفتاحي مع منطق احتياطي
        services.AddScoped<IPaymentService, PaymentService>();

        return services;
    }
}

// ============================================================
// الوحدة: المصادقة
// ============================================================
public static class AuthModule
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClaimsProvider, JwtClaimsProvider>();
        return services;
    }
}

// ============================================================
// تنفيذ سلسلة المزخرف
// ============================================================
public class CachingOrderDecorator : IOrderService
{
    private readonly IOrderService _inner;
    private readonly IDistributedCache _cache;

    public CachingOrderDecorator(IOrderService inner, IDistributedCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        var cached = await _cache.GetStringAsync($"order:{id}");
        if (cached is not null)
            return JsonSerializer.Deserialize<Order>(cached);

        var order = await _inner.GetByIdAsync(id);
        if (order is not null)
            await _cache.SetStringAsync($"order:{id}", JsonSerializer.Serialize(order));

        return order;
    }

    public async Task<Order> CreateAsync(Order order)
    {
        var created = await _inner.CreateAsync(order);
        await _cache.RemoveAsync($"orders:list");
        return created;
    }
}

public class LoggingOrderDecorator : IOrderService
{
    private readonly IOrderService _inner;
    private readonly ILogger<LoggingOrderDecorator> _logger;

    public LoggingOrderDecorator(IOrderService inner, ILogger<LoggingOrderDecorator> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        _logger.LogInformation("OrderService.GetById استُدعى للطلب OrderId={OrderId}", id);
        var sw = Stopwatch.StartNew();
        var result = await _inner.GetByIdAsync(id);
        sw.Stop();
        _logger.LogInformation("OrderService.GetById اكتمل في {Elapsed}ms", sw.ElapsedMilliseconds);
        return result;
    }

    public async Task<Order> CreateAsync(Order order)
    {
        _logger.LogInformation("OrderService.Create استُدعى للعميل CustomerId={CustomerId}", order.CustomerId);
        return await _inner.CreateAsync(order);
    }
}

public class ValidationOrderDecorator : IOrderService
{
    private readonly IOrderService _inner;
    private readonly IValidator<Order> _validator;

    public ValidationOrderDecorator(IOrderService inner, IValidator<Order> validator)
    {
        _inner = inner;
        _validator = validator;
    }

    public async Task<Order?> GetByIdAsync(int id)
        => await _inner.GetByIdAsync(id);

    public async Task<Order> CreateAsync(Order order)
    {
        var result = await _validator.ValidateAsync(order);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);
        return await _inner.CreateAsync(order);
    }
}

// ============================================================
// استخدام الخدمة المعتمدة على المفاتيح بنمط المصنع
// ============================================================
public class PaymentService : IPaymentService
{
    private readonly IServiceProvider _provider;

    public PaymentService(IServiceProvider provider) => _provider = provider;

    public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
    {
        // حل الخدمة المعتمدة على المفاتيح عند التشغيل بناءً على بيانات الطلب
        var provider = request.ProviderKey switch
        {
            "stripe" => _provider.GetKeyedService<IPaymentProvider>("stripe"),
            "paypal" => _provider.GetKeyedService<IPaymentProvider>("paypal"),
            _ => throw new NotSupportedException($"مزود الدفع '{request.ProviderKey}' غير مدعوم")
        };

        return await provider.ChargeAsync(request.Amount, request.Currency);
    }
}

// ============================================================
// Program.cs — وحدات مركّبة
// ============================================================
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOrders();
builder.Services.AddPayments(builder.Configuration);
builder.Services.AddAuthModule();

// فحوصات صحة — التحقق من توفر التبعيات الخارجية
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database")
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!, "redis")
    .AddCheck<StripePaymentHealthCheck>("stripe");

builder.Services.AddControllers();

var app = builder.Build();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapControllers();
app.Run();
```

</div>

**ما الذي يحله النهج B:**

1. **DbContext Scoped صحيح** — كائن واحد لكل طلب، لا انتهاكات أمان التزامن.
2. **HttpClient عبر المصنع** — تجميع اتصالات، سياسات إعادة المحاولة، دوائر قطع. لا نفاد منافذ.
3. **مسح Scrutor** — تسجيل تلقائي بالسمات يُزيل انزلاق التسجيل اليدوي.
4. **سلسلة المزخرف** — الاهتمامات المستعرضة (التسجيل، التخزين المؤقت، التحقق) مفصولة عن منطق الأعمال. كل مزخرف يُختبر باستقلالية.
5. **خدمات معتمدة على المفاتيح** — اختيار مزود عند التشغيل دون منطق شرطي مدفون في كود الأعمال.
6. **فحوصات صحة** — نقطة نهاية <code dir="ltr">/health</code> تكشف توفر قاعدة البيانات و Redis و Stripe لمسؤولي التشغيل.

## الآثار التشغيلية

### ترتيب المزخرف ليس تجميلياً

<code dir="ltr">Decorate</code> و<code dir="ltr">DecorateAll</code> من Scrutor تحل المزيّنات بترتيب التسجيل. تسجيل التخزين المؤقت قبل التسجيل يعني أن نجاحات التخزين المؤقت لا تُنتج أبداً سجلات. تسجيل التحقق بعد التخزين المؤقت يعني أن بياناتاً غير صالحة تدخل التخزين المؤقت. الترتيب يجب أن يتطابق مع تدفق التنفيذ المرغوب: **تحقق ← تفويض ← تسجيل ← تخزين مؤقت ← الخدمة الأساسية**. هذا أنبوب، والحصول عليه خاطئاً يُنتج أخطاء سلوكية صامتة.

### عدم توافق العمر هو الخطأ الأخطر

خدمة Scoped محقونة داخل Singleton تلتقط <code dir="ltr">IServiceScope</code> الخاص بأول طلب. كل الطلبات اللاحقة تشارك النطاق المُلتقط — <code dir="ltr">DbContext</code> الخاص به، و<code dir="ltr">HttpContext</code> الخاص به، وحالته المُخزنة مؤقتاً. هذا يُنتج تلف بيانات متقطعاً يختفي حين تُضيف تسجيلاً (الذي يُغيّر التوقيت) ويظهر مجدداً تحت الحمل الإنتاجي. الدفاع الوحيد الموثوق هو **معماري**: خدمات Singleton يجب ألا تعتمد أبداً على خدمات Scoped. حين يكون ذلك لا مفر منه، استخدم <code dir="ltr">IServiceScopeFactory</code> لإنشاء نطاقات صراحةً.

### نمط المصنع مع DI

نمط المصنع يحل التوتر بين التسجيل الثابت لـ DI والأنشئة المُعتمدة على التشغيل. <code dir="ltr">IHttpClientFactory</code> و<code dir="ltr">IDbContextFactory<T></code> والخدمات المعتمدة على المفاتيح تتبع جميعاً هذا النمط. المبدأ الأساسي: المصنع نفسه يُحقن عبر DI، لكن الكائنات التي يُنشئها تُحل بالمنطق الداخلي للمصنع. هذا يُبقي DI كجذر تركيب لكنه يسمح بسلوك ديناميكي.

### الأنواع المفتوحة واستراتيجية التسجيل

الخدمات العامة Generic هي المكان الذي تكشف فيه حدود الحقل الافتراضي بوضوح. تسجيل نوع مفتوح مثل <code dir="ltr">ICommandHandler<TCommand, TResult></code> يتطلب عناية: <code dir="ltr">AddTransient(typeof(IObserver<>), typeof(Observer<>))</code> يعمل، لكن تزيين نوع مفتوح لا يعمل — الحقل الافتراضي لا يملك <code dir="ltr">Decorate</code> للأنواع المفتوحة، والخدمات المفتوحة المعتمدة على المفاتيح وصلت فقط في .NET 8. الفرق التي تواجه هذا المزيج لها مساران واقعيان. الأول هو إغلاق النوع العام وقت التسجيل عبر تعداد أنواع الأوامر المعروفة وتسجيل إغلاق ملموس لكل منها؛ هذا صريح، قابل للمراجعة، ويُبقي الحقل الافتراضي. الثاني هو اعتماد حقل يدعم تزيين الأنواع المفتوحة أصلاً. الاختيار قرار تكلفة وفائدة، ويجب أن يُتخذ بوعي في بداية تنفيذ الشرائح العمودية، لا أن يُرتجل حين يفشل الحقل في حل مكدس مزخرفات.

### التحقق من الحقل عند الإقلاع

الحقل الافتراضي يكشف علمي <code dir="ltr">ValidateOnBuild</code> و<code dir="ltr">ValidateScopes</code>، والأنظمة الإنتاجية يجب أن تُفعّلهما معاً — لكنهما ليسا بديلاً عن المراجعة المعمارية. <code dir="ltr">ValidateOnBuild</code> يلتقط التسجيلات المفقودة والتبعيات غير المُشبعة في المُنشئات وقت الإقلاع، قبل وصول طلب واحد. <code dir="ltr">ValidateScopes</code> يفضح حالات النطاق المُلتقط بإلقاء استثناء حين يحل Singleton خدمة Scoped أثناء إنشاء التطبيق. العلمان ينقلان تكلفة الاكتشاف من حوادث الإنتاج إلى دورة التطوير، حيث الفشل رخيص. إضافة إلى تحقق الحقل، يجب على الفرق إضافة فحص إقلاع صريح يجتاز الرسم ويتحقق من مصفوفة توافق الأعمار لكل زوج مسجل. هذا يجعل قواعد الحقل جزءاً من خط البناء بدلاً من مفاجأة وقت التشغيل. تكلفة هذه الفحوصات ثوانٍ عند الإقلاع؛ تكلفة تخطيها تُقاس بمنبهات عطلات.

### تكوين DI متعدد العملاء

التطبيق متعدد العملاء - Multi-tenant يسجل خدمات لكل مستأجر عبر عزل <code dir="ltr">IServiceProvider</code>. الخيارات تشمل:

- **<code dir="ltr">AddScoped</code> بمفتاح مستأجر** — حل تنفيذات خاصة بالمستأجر من مزود نطاق بمفتاح مستأجر.
- **<code dir="ltr">IServiceCollection</code> متداخلة** — كل مستأجر يحصل على مجموعة تسجيلات خاصة، تُدمج وقت الحل.
- **<code dir="ltr">IOptions<T></code> لكل مستأجر** — تكوين الخيارات عبر <code dir="ltr">IOptionsSnapshot<T></code> لحل المستأجر لكل طلب.

القيمة الجوهرية: هوية المستأجر يجب أن تُنشأ مبكراً في الأنبوب — middleware وليس حل الخدمة — لمنع تسرب بيانات المستأجر الضبابية بين الطلبات.

الخطأ الأكثر شيوعاً في تطبيقات متعددة العملاء هو حل هوية المستأجر عند حل الخدمة بدلاً من اعتراضها مبكراً. إذا قرأت كل خدمة هوية المستأجر من <code dir="ltr">IHttpContextAccessor</code> في مُنشئها أو وقت استخدامها، فالمستأجر الضبابي ينتشر عبر كل الطبقات، ويختلط الطلب مع طلب سابق لنفس الخيط. الحل الصحيح هو وسيط - Middleware واحد يقرأ الهوية من الرأس أو الشهادة أو رمز الوصول، ويخزنها في عنصر نطاق واحد قابل للحل مثل <code dir="ltr">ITenantContext</code>، وتستهلكه الخدمات عند الحاجة فقط. بهذا يبقى تعريف المستأجر نقطة واحدة قابلة للاختبار والتدقيق، ولا تتحمل خدمات التطبيق مسؤولية معرفة مصدر الهوية.

### تشخيص النطاقات المُلتقطة

حين يفلت نطاق مُلتقط من <code dir="ltr">ValidateScopes</code> — العلم يحمي فقط النطاقات المنشأة عبر <code dir="ltr">IServiceScopeFactory</code>، وليس تلك الملتقطة بخدمة طويلة العمر — تكون الأعراض متناقضة بجنون. النظام يعمل على جهاز المطوّر، يفشل تحت الحمل، وينتج أخطاء تشير إلى كائنات لم تعد في مكدس استدعاء المتصل. الإجراء التشخيصي الموثوق ثلاث خطوات. أولاً، أعد إنتاج المشكلة مع تفعيل <code dir="ltr">ValidateScopes</code> في بيئة اختبارية تحت حمل متزامن، لأن الخطأ سباق بين أعمار الطلبات. ثانياً، دقق كل مُنشئ Singleton بحثاً عن معاملات Scoped، لأن النطاقات المُلتقطة تدخل عبر المُنشئات، لا عبر الخصائص. ثالثاً، ابحث عن <code dir="ltr">IServiceProvider</code> مخزّن في حقول خدمات Singleton؛ مزود مُلتقط بهذه الطريقة يستطيع حل خدمات Scoped خارج أي سياق طلب، ومخطط إتلافه غير معروف. كل خطوة تضيّق الرسم على الحافة المحددة التي تنتهك مصفوفة العمر، محوّلة خطأ شبحاً إلى إصلاح من سطرين.

الوقاية أرخص من التشخيص دائماً، والقاعدة البنيوية بسيطة: قلّل من أنواع Singleton في النظام كله، وكلما أمكن فضّل نطاقاً مختزلاً قائماً على الطلب. كل خدمة لا تحتاج فعلاً إلى العيش لمدى حياة التطبيق يجب ألا تكون Singleton — فكل Singleton إضافي هو سطح هجوم محتمل لنطاق مُلتقط، وكل تحويل منه إلى Scoped يزيل فئة كاملة من الحوادث الليلية.

### اختيار حقل DI مهم

<code dir="ltr">Microsoft.Extensions.DependencyInjection</code> هو الافتراضي، لكنه يفتقر لحل المزخرف ضمن النطاق، والتزيين المفتوح بالأنواع، والاعتراضات المتقدمة. الحقول جهة ثالثة — **Autofac**، **SimpleInjector**، **Lamar** — توفر هذه الميزات بتكلفة تبعية إضافية ومعرفة فريق. القرار معماري: إذا كان التطبيق يحتاج سلاسل مزخرف أو تسجيل أنواع مفتوحة أو حقن خصائص، الحقل الافتراضي غير كافٍ. اختر بوعي.

### قائمة مراجعة المراجعة

لأن الحقل معمارية مخفية، يستحق نفس انضباط مراجعة أي طبقة معمارية أخرى. قبل دمج تغيير يمس التسجيلات، تحقق من أربع خصائص. **الاكتمال**: كل تبعية تكشفها خدمة التطبيق مسجلة، ولا شيء يعتمد على نوع محدد يتجاوز جذر التركيب. **صحة العمر**: كل حافة في الرسم تحقق مصفوفة التوافق، بلا Scoped تحت Singleton. **قابلية النشر**: الحقل يُبنى نظيفاً على جهاز فارغ، أي لا تسجيل يعتمد على حالة ضبابية مثل اتصال قاعدة بيانات أو ملف يوجد في بيئة المطوّر فقط. **المراقبة**: الحقل يكشف بيانات وصفية كافية — خدمات مسجلة، نطاقات محلولة، سلاسل مزخرفة — ليجيب المشغّل عن "ما الذي يعمل هنا فعلاً؟" دون قراءة المصدر. الفريق الذي يشغّل هذه القائمة في مراجعة الكود يلتقط أغلبية عيوب الحقل قبل أن تُترجم.

## جدول المقارنة

| المفهوم | قاعدة عمر التبعية | نتيجة الانتهاك |
|---|---|---|
| **Singleton → Singleton** | آمن | لا شيء — كلاهما يعيش طوال عمر التطبيق |
| **Scoped → Singleton** | آمن | لا شيء — عمر Scoped أقصر |
| **Transient → أي** | آمن | لا شيء — Transient هو أقصر عمر |
| **Scoped → Scoped** | آمن ضمن النطاق نفسه | لا شيء — نفس الطلب يشارك النطاق |
| **Singleton → Scoped** | **غير آمن** | نطاق مُلتقط، تلف بيانات، أخطاء غير حتمية |
| **Singleton → Transient** | **غير آمن** | Transient مُلتقط، حالة قديمة بين الطلبات |

| النمط | المزخرف | الوراثة | Middleware |
|---|---|---|---|
| **الاهتمامات المستعرضة** | ممتاز — كل اهتمام فئة منفصلة | ضعيف — الفئة الأساسية تتراكم فيها المسؤوليات | طبقة HTTP فقط فقط |
| **مُفتوح للتوسيع** | أضف مزخرفاً جديداً دون تعديل الأساسي | يتطلب تعديل الفئة الأساسية أو إنشاء فئة فرعية جديدة | أضف middleware جديد دون تعديل سابقيه |
| **قابلية الاختبار** | كل مزخرف يُختبر باستقلالية | اختبار الفئة الأساسية يتطلب كل السلوك الموروث | يتطلب إعداد أنبوب كامل |
| **قابلية التركيب** | يتراكم ديناميكياً عند التسجيل | ثابت وقت الترجمة | مُرتّب في الأنبوب |
| **تكامل DI** | أصلي عبر <code dir="ltr">Decorate()</code> | يدوي — حقن الفئة الأساسية | أصلي عبر <code dir="ltr">IApplicationBuilder.Use()</code> |
| **الأداء** | تكلفة ضئيلة لكل تزيين | لا تخصيص إضافي | ضئيل — الأنبوب مُترجم مسبقاً |

## انتقال إلى القسم السادس

القسم السادس يعالج طبقة الإعدادات التي تستهلكها حقول DI: نمط الخيارات - Options Pattern، وربط <code dir="ltr">IConfiguration</code>، وتجاوزات خاصة بالبيئة، وإدارة الأسرار — البيانات التي تتدفق عبر الأسلاك التي يوفرها DI.

قبل مغادرة هذا الموضوع، تستحق خلاصة عملية أخيرة. الحقل هو المعمارية عندما يتجاوز عدد الخدمات حد العشرات، والانضباط الذي يبقيها صحية ليس سحراً: أعمار صحيحة كخيار افتراضي، سلاسل مزخرف للاهتمامات المستعرضة، خدمات بمفاتيح للاختيار الديناميكي، وحدات تسجيل لكل مسؤولية، فحوصات تحقق عند الإقلاع، وقائمة مراجعة صريحة تُشغَّل في كل تغيير يمس التسجيلات. ما يجمع هذه الممارسات أنها جميعاً تُخرِج قرارات الحقل من العفوية إلى القرار الصريح. العفوية تولّد بنية لا يدركها أحد حتى تنهار تحت الحمل؛ القرار الصريح ينتج بنية يمكن مراجعتها واختبارها وتشغيلها. الفرق بينهما هو الفرق بين فشل غامض يختفي بإضافة تسجيل، وخطأ واضح يُفسَّر من سطر تسجيل واحد.

</div>
