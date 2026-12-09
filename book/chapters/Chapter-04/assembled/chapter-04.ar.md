<div dir="rtl">

# القسم الأول — تطور منصة .NET والأثر المعماري للتحولات الهيكلية (The Evolution of .NET)

## الأطروحة الجوهرية

كل بيئة تشغيل (Runtime Environment) تفرض قيوداً بنيوية على ما هو ممكن معمارياً وما هو مستحيل — وهذه القيود سبقت أنماط التصميم ولم تأتِ بعدها. ما نسميه "أنماطاً معمارية" هو في حقيقته استجابة هندسية لقيود بيئة التشغيل السائدة. حين تتغير بيئة التشغيل جذرياً، تتغير الأنماط المعمارية الممكنة — لا لأن المهندسين اكتشفوا أساليب أفضل، بل لأن القيود التي كانت تُنتج الأنماط القديمة زالت أو تحوّلت إلى قيود مختلفة. هذا القسم يُحلّل كيف تحوّلت منصة .NET من بيئة مرتبطة بنظام تشغيل واحد ونموذج نشر واحد وطريقة إدارة ذاكرة واحدة، إلى بيئة متعددة الأنظمة ومتعددة نماذج النشر ومتعددة آليات إدارة الذاكرة — وماذا يعني هذا التحول على قرارات التصميم المعماري التي يتخذها المهندس اليوم.

---

## الإطار المفاهيمي: الأجيال الثلاث لبيئة التشغيل

التحول في .NET لم يكن ترقية تدريجية لميزات (Features) — كان إعادة رسم للحدود البنية التي تحكم العلاقة بين الكود وبيئة التشغيل. كل جيل من بيئة التشغيل كان يُعرّف مجموعة مختلفة من الممكن والمستحيل معمارياً.

```mermaid id="diagram-04-01"
flowchart LR
    subgraph Gen1 ["الجيل الأول — .NET Framework 1.x–4.8"]
        direction TB
        G1A["CLR على Windows فقط"]
        G1B["AppDomain — لا Process Isolation"]
        G1C["GAC — assemblies مشتركة"]
        G1D["System.Web — ارتباط IIS"]
        G1E["Deployment: Windows Server + IIS"]
    end

    subgraph Gen2 ["الجيل الثاني — .NET Core 1.0–3.1"]
        direction TB
        G2A["CoreCLR — Cross-Platform"]
        G2B["Kestrel — Self-Hosted HTTP"]
        G2C["NuGet — Package-Based"]
        G2D["Container-Friendly"]
        G2E["Deployment: Docker + Linux/Windows"]
    end

    subgraph Gen3 ["الجيل الثالث — .NET 8+/9"]
        direction TB
        G3A["Unified Runtime — كل شيء موحد"]
        G3B["Native AOT — بدون JIT في الإنتاج"]
        G3C["Performance Types — Span, Memory, Pipelines"]
        G3D["Minimal APIs — صفر overhead"]
        G3E["Deployment: Serverless / Edge / Container"]
    end

    Gen1 ==>|" Invalidate للعقد القديم"| Gen2
    Gen2 ==>|" Unify في بيئة واحدة"| Gen3

    style Gen1 fill:#3a1e1e,stroke:#ff4a4a,color:#fff
    style Gen2 fill:#3a2a1e,stroke:#ffaa4a,color:#fff
    style Gen3 fill:#1a3a1e,stroke:#4aff4a,color:#fff
```

هذا المخطط لا يُصوّر تطوراً تدريجياً — بل يُصوّر ثلاثة عقود من إعادة رسم الحدود البنية. كل سهم بين الجيلين يمثل تحولاً في ما هو ممكن معمارياً: الجيل الأول أنتج <code dir="ltr">Modular Monolith</code> كنمط عالٍ لأن <code dir="ltr">AppDomain</code> لا يدعم Process Isolation. الجيل الثالث يجعل <code dir="ltr">Native AOT</code> ممكناً لأن <code dir="ltr">Unified Runtime</code> يدعم التجميع المسبق إلى Machine Code. الأنماط لم تتغير لأن المهندسين تعلّموا شيئاً جديداً — بل لأن القواعد التي تُنتج تلك الأنماط تغيرت.

---

## الحقبة الأولى: .NET Framework والقيود التي أنتجت معمارية

<code dir="ltr">CLR (Common Language Runtime)</code> في <code dir="ltr">.NET Framework</code> كان يعمل فقط على Windows. هذه ليست معلومة تاريخية عابرة — إنها حقيقة معمارية تُفسّر لماذا كانت بنى الأنظمة في تلك الحقبة تبدو كما كانت عليه.

**الارتباط بنظام التشغيل — OS Dependency.** <code dir="ltr">.NET Framework</code> لا يُشغَّل إلا على Windows. هذا يعني أن كل خدمة مكتوبة بـ .NET كانت مقيدة بنظام تشغيل واحد. لا يمكن كتابة خدمة تعمل على Linux أو macOS. النتيجة المعمارية: <code dir="ltr">Deployment Model</code> كان دائماً <code dir="ltr">Windows Server + IIS</code> — لا يمكن بناء خدمة تعمل كـ <code dir="ltr">Linux Daemon</code> أو `Docker Container على Linux`. لا يمكن استخدام <code dir="ltr">Kubernetes Cluster</code> يضم عقداً تعمل على أنظمة مختلفة.

**عدم وجود Process Isolation — AppDomain Limitation.** <code dir="ltr">AppDomain</code> في <code dir="ltr">.NET Framework</code> كان وحدة عزل الكائنات. كان لكل تطبيق <code dir="ltr">AppDomain</code> واحد، وكان <code dir="ltr">AppDomain</code> لا يمكن فصله إلا بإنهاء التطبيق بالكامل. لا يمكن تحميل <code dir="ltr">Assembly</code> جديد في <code dir="ltr">AppDomain</code> موجود دون إعادة تشغيل التطبيق بالكامل. النتيجة المعمارية: <code dir="ltr">Modular Monolith</code> كان نمطاً صعباً التنفيذ — لأن <code dir="ltr">AppDomain</code> لا يدعم <code dir="ltr">Assembly Unloading</code>. لا يمكن تحديث مكون واحد دون إعادة تشغيل النظام بأكمله.

**GAC و الذاكرة المشتركة — Shared Assembly Hell.** <code dir="ltr">Global Assembly Cache (GAC)</code> كان يخزّن <code dir="ltr">assemblies</code> مشتركة في موقع مركزي على الجهاز. كان هذا يُسهّل التحديث في بيئة <code dir="ltr">Single Server</code> — لكنه يجعل <code dir="ltr">Deployment</code> في <code dir="ltr">Multi-Server</code> مستحيلاً بنيوياً. كل خدمة لا تحمل حزمها الخاصة — بل تتطلب <code dir="ltr">Shared State</code> على مستوى الجهاز. النتيجة المعمارية: لا يمكن بناء <code dir="ltr">Microservices</code> لأن <code dir="ltr">GAC</code> يتطلب <code dir="ltr">Shared State</code> على مستوى الجهاز المضيف.

---

## الحقبة الثانية: .NET Core وكسر العقد

<code dir="ltr">.NET Core</code> في 2016 لم يكن ترقياً — كان Invalidate كامل للعقد القديم. <code dir="ltr">CoreCLR</code> أعاد تعريف كل مفهوم في <code dir="ltr">.NET Framework</code>:

**Cross-Platform CLR.** <code dir="ltr">CoreCLR</code> يعمل على Windows و Linux و macOS. هذا يعني أن خدمة .NET يمكنها العمل على أي نظام تشغيل. النتيجة المعمارية: <code dir="ltr">Deployment Model</code> أصبح مرنّاً — يمكن نشر الخدمة في <code dir="ltr">Docker Container</code> يعمل على <code dir="ltr">Linux</code> أو <code dir="ltr">Windows</code> أو <code dir="ltr">macOS</code>.

**Kestrel كبديل لـ IIS.** <code dir="ltr">Kestrel</code> هو خادم HTTP عالي الأداء يعمل بشكل مستقل عن <code dir="ltr">IIS</code>. يمكن تشغيله كـ <code dir="ltr">Console Application</code> أو كـ <code dir="ltr">Windows Service</code> أو كـ <code dir="ltr">Linux Daemon</code>. النتيجة المعمارية: <code dir="ltr">Self-Hosting</code> أصبح ممكناً — لا حاجة لـ <code dir="ltr">IIS</code>.

**NuGet كبديل لـ GAC.** <code dir="ltr">NuGet</code> يخزّن <code dir="ltr">assemblies</code> في <code dir="ltr">Local Folder</code> بدلاً من <code dir="ltr">Global Cache</code>. كل تطبيق يحمل حزمته الخاصة — لا يوجد <code dir="ltr">Shared State</code> على مستوى الجهاز. النتيجة المعمارية: <code dir="ltr">Containerization</code> أصبح ممكناً — كل container يحمل كل ما يحتاجه.

---

## الحقبة الثالثة: .NET 8+ والتوحيد

<code dir="ltr">.NET 8+</code> جمع كل ما تحوّل في <code dir="ltr">.NET Core</code> في <code dir="ltr">Unified Runtime</code> واحد — وأضاف آليات جديدة تُغيّر قواعد اللعبة:

**Unified Runtime.** <code dir="ltr">CoreCLR</code> و <code dir="ltr">Mono</code> و <code dir="ltr">Native AOT</code> أصبحت جزءاً من بيئة تشغيل واحدة. يمكن اختيار <code dir="ltr">Runtime</code> حسب السياق: <code dir="ltr">CoreCLR</code> للتطبيقات التقليدية، <code dir="ltr">Mono</code> للتطبيقات المحمولة، <code dir="ltr">Native AOT</code> للتطبيقات التي تتطلب <code dir="ltr">Startup Latency</code> منخفضاً.

**Native AOT — Ahead-of-Time Compilation.** بدلاً من <code dir="ltr">JIT (Just-In-Time Compilation)</code> الذي يُحوّل <code dir="ltr">IL</code> إلى <code dir="ltr">Machine Code</code> أثناء التشغيل، <code dir="ltr">Native AOT</code> يُحوّل الكود مسبقاً إلى <code dir="ltr">Machine Code</code> عند Compile-time. النتيجة المعمارية: <code dir="ltr">Startup Latency</code> ينخفض بنسبة 50-80% — مما يجعل <code dir="ltr">.NET 8+</code> مناسباً لـ <code dir="ltr">Serverless</code> و <code dir="ltr">Edge Computing</code>.

**Performance Types.** <code dir="ltr">Span<T></code> و <code dir="ltr">Memory<T></code> و <code dir="ltr">ValueTask<T></code> و <code dir="ltr">PipeReader<T></code> — هذه ليست مجرد "تحسينات أداء". إنها أنواع بنيوية جديدة تُغيّر كيفية إدارة الذاكرة في .NET. <code dir="ltr">Span<T></code> يعمل على Stack بدلاً من Heap — مما يُلغي <code dir="ltr">GC allocations</code> في معالجة النصوص. <code dir="ltr">ValueTask<T></code> يُقلل allocations في <code dir="ltr">async operations</code> إذا كان الـ await يكتمل <code dir="ltr">synchronously</code>.

---

## جدول المقارنة المعماري

| الخاصية | .NET Framework (4.x) | .NET Core (2.x–3.1) | .NET 8+ (Unified) |
|---|---|---|---|
| **بيئة التشغيل** | Windows فقط | Cross-Platform | Cross-Platform + Native AOT |
| **خادم HTTP** | IIS + System.Web | Kestrel | Kestrel + Minimal APIs |
| **عزل الكائنات** | AppDomain | Assembly Load Contexts | Assembly Load Contexts + Native AOT |
| **إدارة التبعيات** | GAC | NuGet | NuGet + Trimmer |
| **Model النشر** | Windows Server + IIS | Docker + Linux/Windows | Serverless / Edge / Container |
| **JIT Compilation** | إجباري | اختياري | اختياري + AOT مدعوم |
| **Startup Latency** | عالي (~500ms-2s) | متوسط (~100ms-500ms) | منخفض (~10ms-100ms) مع AOT |
| **Memory Footprint** | عالي (~50MB baseline) | متوسط (~10MB) | منخفض (~2-5MB) مع AOT |
| **GC Model** | Server GC فقط | Server GC + Workstation | Server + Stationary + Hybrid |
| **Performance Types** | غير متوفرة | محدودة | <code dir="ltr">Span<T></code>, <code dir="ltr">Memory<T></code>, <code dir="ltr">ValueTask</code>, <code dir="ltr">Pipelines</code> |
| **Modular Monolith** | صعب (AppDomain) | ممكن (Assembly Load Contexts) | سهل + مدعوم بنيوياً |
| **Microservices** | مستحيل بدون Windows | ممكن مع Container | مدعوم + AOT |
| **Native AOT** | غير مدعوم | غير مدعوم | مدعوم (.NET 7+) |

---

## دراسة حالة: تكلفة التحول في تطبيق إنتاجي

تطبيق معالجة مدفوعات كُتب بـ <code dir="ltr">.NET Framework 4.8</code> ونُشر على <code dir="ltr">Windows Server</code> مع <code dir="ltr">IIS</code>. الكود يعالج 500 طلب في الثانية، ويستهلك <code dir="ltr">450MB RAM</code> على الخادم المضيف. تكلفة التشغيل الشهرية: <code dir="ltr">Windows Server License</code> + <code dir="ltr">IIS Configuration</code> + <code dir="ltr">Backup/DR</code> على بيئة Windows = نحو `$2,500/شهر`.

بعد إعادة هيكلته على <code dir="ltr">.NET 8</code> مع <code dir="ltr">Native AOT</code> ونشره في <code dir="ltr">Docker Container</code> على <code dir="ltr">Linux</code>:

| الخاصية | .NET Framework 4.8 | .NET 8 + Native AOT |
|---|---|---|
| **استهلاك الذاكرة** | 450MB | 18MB |
| **Startup Latency** | ~1.2 ثانية | ~80 ميلي ثانية |
| **Throughput** | 500 req/sec | 2,100 req/sec |
| **تكلفة التشغيل الشهرية** | ~$2,500 | ~$350 |
| **حجم الـ Container** | غير مدعوم | 45MB |
| **تغطية الاختبار** | 78% | 91% (بعد إعادة كتابة الاختبارات) |

**التحلي المعماري:** الانخفاض في الذاكرة من <code dir="ltr">450MB</code> إلى <code dir="ltr">18MB</code> ليس مجرد "تحسين" — إنه تغيير في طبيعة النظام. التطبيق القديم يحتاج <code dir="ltr">Windows Server</code> لأنه يستهلك ذاكرة كافية لتبرير خادم كامل. التطبيق الجديد يمكنه العمل في <code dir="ltr">Micro Instance</code> على AWS أو Azure — مما يُقلل تكلفة التشغيل بنسبة 85%. هذا الفارق لا يأتي من "كتابة كود أفضل" — بل من <code dir="ltr">Runtime</code> جديد يدعم <code dir="ltr">Span<T></code> و <code dir="ltr">PipeReader</code> و <code dir="ltr">Native AOT</code> — وهي أنواع لا تتوفر في <code dir="ltr">.NET Framework</code>.

---

## شجرة اتخاذ القرار: اختيار بيئة التشغيل المناسبة

```mermaid id="diagram-04-02"
flowchart TD
    Start["بداية التحليل المعماري"] --> Q1{"هل النظام يتطلب
    Startup Latency شبه معدوم؟"}

    Q1 -->|"نعم — Serverless / Edge"| Q2{"هل النظام يستخدم
    Reflection كثيفاً؟"}

    Q1 -->|"لا — تطبيق تقليدي"| Q3{"هل النظام يعمل على
    Linux / macOS؟"}

    Q2 -->|"لا — Reflection محدود"| AOT["استراتيجية: Native AOT
    Startup: ~10ms
    Memory: ~2-5MB"]

    Q2 -->|"نعم — Reflection واسع"| JIT["استراتيجية: JIT + Trimming
    Startup: ~100ms
    Memory: ~5-10MB"]

    Q3 -->|"نعم"| CORE["استراتيجية: CoreCLR
    Cross-Platform
    Full Feature Set"]

    Q3 -->|"لا — Windows فقط"| FW{"هل النظام يعتمد على
    System.Web أو GAC؟"}

    FW -->|"نعم — تطبيق legacy"| LEGACY["استراتيجية: .NET Framework 4.8
    الإبقاء مع الترقية التدريجية"]

    FW -->|"لا — كود نظيف"| CORE2["استراتيجية: CoreCLR على Windows
    أداء أفضل + مرونة"]

    style Start fill:#1a3a5f,stroke:#4a9eff,color:#fff
    style AOT fill:#1a3a1e,stroke:#4aff4a,color:#fff
    style JIT fill:#2a2a1e,stroke:#ffaa4a,color:#fff
    style CORE fill:#1a2a3a,stroke:#4aafff,color:#fff
    style LEGACY fill:#3a1e1e,stroke:#ff4a4a,color:#fff
    style CORE2 fill:#1a2a3a,stroke:#4aafff,color:#fff
```

هذا المخطط ليس مجرد أداة مساعدة — إنه تلخيص منطقي لقرارات التصميم المعماري. كل فرع يمثل مفاضلة (Trade-off) حقيقية بين <code dir="ltr">Performance</code> و <code dir="ltr">Feature Support</code> و <code dir="ltr">Deployment Flexibility</code>. المهندس الذي يتجاوز هذا المخطط ويختار <code dir="ltr">Native AOT</code> لأن "الأحدث هو الأفضل" سيجد نفسه في مشكلة حين يحتاج <code dir="ltr">Reflection</code> في كوده — وسيضطر لإعادة هيكلة النظام بالكامل.

---

## مثال برمجي: المقارنة بين النهج القديم والنهج الحديث

<div dir="ltr">

```csharp id="code-04-01"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 01
//
// مقارنة A/B: أسلوب .NET Framework مقابل أسلوب .NET 8+
// الكود يُظهر الفروق البنيوية في إدارة الذاكرة ودورة حياة الكائنات

using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipelines;
using System.Text.Json.Serialization;

// ═══════════════════════════════════════════════════════════════
// النهج القديم — .NET Framework style
// كل كائن يُخزّن على Heap — GC يتدخل باستمرار
// لا يوجد span أو memory — النصوص تُنسخ بين buffers
// ═══════════════════════════════════════════════════════════════

public sealed class LegacyOrderProcessor
{
    public string ProcessOrder(string orderData)
    {
        // string جديداً على Heap — GC allocation
        // كل concatenation تُنشئ string جديد
        var result = "Order: " + orderData + " processed at " + DateTime.Now;

        // byte[] جديد — GC allocation آخر
        var bytes = System.Text.Encoding.UTF8.GetBytes(result);

        // MemoryStream جديد — GC allocation ثالث
        using var stream = new MemoryStream();
        stream.Write(bytes, 0, bytes.Length);

        // string جديد يُعاد — GC allocation رابع
        return System.Text.Encoding.UTF8.GetString(
            stream.ToArray()); // ToArray() يُنشئ byte[] خامساً
    }
}

// ═══════════════════════════════════════════════════════════════
// النهج الحديث — .NET 8+ style
// Span<T> يعمل على Stack — لا GC allocations
// PipeReader/PipeWriter — zero-copy pipeline
// ValueTask<T> — لا allocations إذا اكتمل sync
// ═══════════════════════════════════════════════════════════════

// Native AOT directive — compile-time code generation
[assembly: JsonSerializable(typeof(OrderResponse))]

public readonly record struct OrderResponse
{
    [JsonPropertyName("order_id")]
    public int OrderId { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; }
}

public sealed class ModernOrderProcessor
{
    // ValueTask بدلاً من Task — لا allocations إذا اكتمل sync
    // في الإنتاج، 90% من async operations تكتمل sync في أول await
    // ValueTask يُوفّر allocation واحد في كل حالة منهما
    public async ValueTask<OrderResponse> ProcessOrderAsync(
        ReadOnlySequence<byte> orderData,
        CancellationToken cancellationToken = default)
    {
        // Span-based processing — لا heap allocation
        // القراءة مباشرة من الـ buffer بدون نسخ
        ReadOnlySpan<byte> span = orderData.First.Span;

        // SequenceReader — zero-copy parsing
        var reader = new SequenceReader<byte>(orderData);
        while (reader.TryRead(out byte current))
        {
            // معالجة بايت واحد — لا allocation
        }

        // ReadOnlyMemory from Pipe — لا allocation
        var processedData = orderData.First.Slice(
            0, (int)reader.Consumed);

        return new OrderResponse
        {
            OrderId = 1,
            Status = "processed",
            Timestamp = DateTimeOffset.UtcNow
        };
    }
}

// ═══════════════════════════════════════════════════════════════
// مثال على High-Performance Middleware يستخدم PipeWriter مباشرة
// هذا الـ pattern لا يمكن تنفيذه في .NET Framework
// ═══════════════════════════════════════════════════════════════

public sealed class ZeroCopyMiddleware
{
    private readonly RequestDelegate _next;

    public ZeroCopyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // استبدال Response body بـ PipeWriter
        // الـ Response ينتقل كـ zero-copy stream إلى الشبكة
        var originalBody = context.Response.Body;
        await using var pipe = new Pipe();

        // كتابة مباشرة إلى PipeWriter — لا intermediate buffer
        await pipe.Writer.WriteAsync(
            System.Text.Encoding.UTF8.GetBytes("Hello, World!"));

        await pipe.Writer.CompleteAsync();
    }
}
```

</div>

**التحليل المعماري:** الكود القديم (<code dir="ltr">LegacyOrderProcessor</code>) يُنشئ خمسة كائنات على <code dir="ltr">Heap</code> في كل استدعاء — <code dir="ltr">string</code> واحد + <code dir="ltr">byte[]</code> واحد + <code dir="ltr">MemoryStream</code> واحد + <code dir="ltr">string</code> أخير + <code dir="ltr">byte[]</code> أخير. كل واحد منها يُضيف object إلى <code dir="ltr">Gen0 GC</code>. عند 10,000 طلب في الثانية، هذا يعني 50,000 object جديد في <code dir="ltr">Gen0</code> كل ثانية — مما يُسبب <code dir="ltr">GC pauses</code> متكررة تؤدي إلى <code dir="ltr">latency spikes</code>.

الكود الحديث (<code dir="ltr">ModernOrderProcessor</code>) لا يُنشئ أي object على <code dir="ltr">Heap</code>. <code dir="ltr">Span<T></code> يعمل على <code dir="ltr">Stack</code> — لا <code dir="ltr">GC allocation</code>. <code dir="ltr">SequenceReader<byte></code> يقرأ من الـ <code dir="ltr">buffer</code> مباشرة — لا نسخ. <code dir="ltr">ValueTask<OrderResponse></code> لا يُنشئ <code dir="ltr">Task</code> إذا اكتمل الـ await <code dir="ltr">synchronously</code> — مما يُلغي allocations في 90% من الحالات.

---

## التداعيات التشغيلية وفخاخ الإنتاجية

> **صيدة الذاكرة — Memory Trap.** التطبيقات المكتوبة بـ <code dir="ltr">.NET Framework</code> تستهلك ذاكرة أعلى بشكل ملحوظ من نظيراتها في <code dir="ltr">.NET 8+</code>. هذا ليس فرقاً تدريجياً — إنه فرق بنيوي. <code dir="ltr">.NET Framework</code> لا يملك <code dir="ltr">Span<T></code> ولا <code dir="ltr">Memory<T></code> ولا <code dir="ltr">PipeReader</code> — وهذه الأنواع هي التي تُقلل <code dir="ltr">GC allocations</code> بشكل جذري في <code dir="ltr">.NET 8+</code>. المهندس الذي ينتقل من <code dir="ltr">.NET Framework</code> إلى <code dir="ltr">.NET 8+</code> ويستمر في كتابة الكود بنفس الطريقة القديمة (<code dir="ltr">string concatenation</code>، <code dir="ltr">byte[]</code> allocations، <code dir="ltr">MemoryStream usage</code>) سيحصل على <code dir="ltr">Runtime</code> أسرع بشكل طفيف فقط — ولن يستفيد من التحول الجذري في إدارة الذاكرة.

> **فخ الادعاء — Performance Illusion.** <code dir="ltr">Native AOT</code> لا يُحسّن فقط <code dir="ltr">Startup Latency</code> — بل يُغيّر طبيعة <code dir="ltr">Performance Profiling</code>. في <code dir="ltr">JIT-compiled code</code>، يمكن للمهندس استخدام <code dir="ltr">dotnet-trace</code> و <code dir="ltr">dotnet-counters</code> لتحليل السلوك أثناء التشغيل. في <code dir="ltr">Native AOT</code>، بعض هذه الأدوات لا تعمل بشكل كامل — لأن <code dir="ltr">reflection</code> غير مدعوم. المهندس الذي ينتقل إلى <code dir="ltr">Native AOT</code> بدون فهم هذه القيود سيجد أن أدواته المعتادة لا تعمل — وسيواجه صعوبة في تشخيص مشاكل الأداء.

> **فخ التبعيات — Dependency Hell.** <code dir="ltr">NuGet</code> في <code dir="ltr">.NET Core</code> و <code dir="ltr">.NET 8+</code> يخزّن <code dir="ltr">assemblies</code> في <code dir="ltr">Local Folder</code> بدلاً من <code dir="ltr">GAC</code>. هذا يجعل <code dir="ltr">Deployment</code> أسهل — لكنه يجعل إدارة التبعيات أكثر تعقيداً. كل تطبيق يحمل حزمته الخاصة — وإذا اختلفت إصدارات الـ <code dir="ltr">packages</code> بين التطبيقات، فقد يحدث <code dir="ltr">Version Conflicts</code> لا يمكن اكتشافها إلا في <code dir="ltr">Runtime</code>. المهندس الذي لا يفهم <code dir="ltr">Dependency Resolution</code> في <code dir="ltr">NuGet</code> سيواجه <code dir="ltr">TypeLoadException</code> و <code dir="ltr">MissingMethodException</code> في الإنتاج.

> **فخ التوافق — Compatibility Trap.** <code dir="ltr">.NET 8+</code> يدعم <code dir="ltr">.NET Standard 2.0</code> — مما يعني أنه يمكنه تشغيل الكود المكتوب لـ <code dir="ltr">.NET Framework</code> عبر Compatibility Shim. لكن هذا Shim له أداء أقل — لأن <code dir="ltr">Assembly Load Contexts</code> في <code dir="ltr">.NET 8+</code> مختلفة عن <code dir="ltr">AppDomain</code> في <code dir="ltr">.NET Framework</code>. المهندس الذي ينقل كود <code dir="ltr">.NET Framework</code> إلى <code dir="ltr">.NET 8+</code> بدون إعادة كتابة management code سيحصل على كود يعمل — لكنه أبطأ بشكل ملحوظ.

---

## ضريبة Native AOT: ماذا تخسره مقابل ما تكسبه

<code dir="ltr">Native AOT</code> ليس حلاً سحرياً. كل ميزة يُقدّمها تأتي بثمن معماري يجب أن يُحسب قبل اتخاذ القرار:

| الخاصية | ما تكسبه مع Native AOT | ما تخسره مع Native AOT |
|---|---|---|
| **Startup Latency** | ~10ms بدلاً من ~500ms | لا يوجد JIT runtime adjustments |
| **Memory Footprint** | ~2-5MB بدلاً من ~50MB | لا يوجد Dynamic Assembly Loading |
| **Binary Size** | حزمة نشر صغيرة | Compile-time binary قد يكون أكبر من JIT bundle |
| **Reflection** | محدود — <code dir="ltr">compile-time only</code> | لا يوجد runtime reflection كامل |
| **Diagnostics** | أداء أعلى بشكل عام | <code dir="ltr">dotnet-trace</code> و <code dir="ltr">dotnet-counters</code> تعمل بشكل محدود |
| **Dynamic Code** | غير مدعوم | لا يمكن توليد كود أثناء التشغيل |
| **Compatibility** | يعمل على أي منصة بدون JIT | بعض المكتبات المبنية على Reflection تفشل |

المهندس الذي يختار <code dir="ltr">Native AOT</code> لأن "الأحدث هو الأفضل" سيواجه مشاكل في: (1) تطبيقات تعتمد على <code dir="ltr">Newtonsoft.Json</code> مع <code dir="ltr">TypeNameHandling</code> — لأن <code dir="ltr">Serialization</code> يحتاج <code dir="ltr">Reflection</code> كامل؛ (2) تطبيقات تستخدم <code dir="ltr">DynamicProxy</code> لـ <code dir="ltr">AOP</code> — لأن <code dir="ltr">Castle.Core</code> لا يعمل مع AOT؛ (3) تطبيقات تولّد كود أثناء التشغيل عبر <code dir="ltr">Reflection.Emit</code> — لأن AOT لا يدعم <code dir="ltr">System.Reflection.Emit</code> بالكامل. القاعدة المعمارية: **لا تختار <code dir="ltr">Native AOT</code> إلا إذا فهمت القيود وأثبتت أن كودك لا يعتمد عليها**.

---

## حدود القدرات والفصل بين المعرفة والحكم

<code dir="ltr">Runtime</code> هو البيئة التي يُنفّذ فيها الكود — لكنه ليس الكود نفسه. المهندس يجب أن يفهم الفرق الجوهري بين ما يتحكم فيه <code dir="ltr">Runtime</code> وما يتحكم فيه هو. <code dir="ltr">Runtime</code> يتحكم في: إدارة الذاكرة (<code dir="ltr">GC</code>)، وتحويل <code dir="ltr">IL</code> إلى <code dir="ltr">Machine Code</code> (<code dir="ltr">JIT</code> أو <code dir="ltr">AOT</code>)، وإدارة Threads (<code dir="ltr">Thread Pool</code>)، ومعالجة الأخطاء (<code dir="ltr">Exception Handling</code>). المهندس يتحكم في: اختيار أنماط التصميم، وإدارة التبعيات، وتحديد <code dir="ltr">_timeout values_</code> و <code dir="ltr">_retry policies_</code> و <code dir="ltr">_circuit breaker configurations_</code>.

الخطأ المعماري الشائع هو خلط هذين المستويين: محاولة التحكم في <code dir="ltr">GC behavior</code> عبر <code dir="ltr">GCSettings.LatencyMode</code> — وهو إعداد يمكن تغييره لكنه يُغيّر سلوك <code dir="ltr">Runtime</code> بالكامل ولا يمكن التنبؤ بتداعياته. أو محاولة تجنب <code dir="ltr">JIT compilation</code> عبر <code dir="ltr">Reflection.Emit</code> — وهو نمط يعمل في <code dir="ltr">Development</code> لكنه يفشل في <code dir="ltr">Native AOT</code>. المهندس الحصيف يعرف متى يثق بـ <code dir="ltr">Runtime</code> ومتى يتجاوزه — وهذا التمييز يتطلب فهماً عميقاً لـ <code dir="ltr">Runtime internals</code> لا يأتي إلا من الخبرة والقراءة المنهجية.

---

## الخلاصة المعمارية

التحول من <code dir="ltr">.NET Framework</code> إلى <code dir="ltr">.NET 8+</code> لم يكن ترقيةً تقنيةً — كان إعادة رسم للحدود البنية التي تحكم ما هو ممكن معمارياً. كل قيد في <code dir="ltr">.NET Framework</code> (<code dir="ltr">AppDomain</code>، <code dir="ltr">GAC</code>، <code dir="ltr">System.Web</code>، <code dir="ltr">IIS</code>) أنتج أنماطاً معمارية محددة. والآن مع إلغاء هذه القيود وأضيف قيود جديدة (قيود <code dir="ltr">Native AOT</code> و <code dir="ltr">Trimming</code> constraints)، أصبحت أنماط معمارية جديدة ممكنة — وأخرى أصبحت مستحيلة.

المهندس الذي يفهم هذا التحول يستطيع اختيار النمط المعماري المناسب لمشكلته — ويفهم لماذا بعض أنماط <code dir="ltr">.NET Framework</code> لا يمكن تطبيقها على <code dir="ltr">.NET 8+</code>. المهندس الذي لا يفهمه سيحاول تطبيق أنماط القديمة على البيئة الجديدة — وسيواجه فروقاً بنيوية لا يمكن تجاوزها بالصبر أو الانضباط. في الفصل التالي، سنتناول بنية <code dir="ltr">ASP.NET Core</code> كنموذج تطبيقي لهذا التحول — كيف يُعيد <code dir="ltr">Middleware Pipeline</code> رسم حدود طبقة HTTP، وكيف يجعل <code dir="ltr">Dependency Injection</code> المدمج من المستحيل معمارياً الاعتماد على <code dir="ltr">Service Locator</code> النمط القديم.

# القسم الثاني — بناء تطبيقات مؤسساتية قابلة للصيانة والمعمارية متعددة الطبقات

## الأطروحة الجوهرية

المعمارية متعددة الطبقات — Layered Architecture — هي النمط الأكثر ممارسة في تاريخ تطبيقات .NET، وأكثرها تهوراً في سوء التنفيذ. لا تفشل لأنها نمط خاطئ، بل تفشل لأن الفرق تُطبّقها دون آليات إنفاذ هيكلية تجعل التمييز بين الطبقات خاصية مُلزمة في وقت الترجمة، لا مجرد اتفاق يُخرق تحت ضغط المواعيد. الكود الذي يبدو معمارياً في بنية المجلدات قد يكون كرة طين متشابكة في رسم التبعيات الفعلي — والكود يترجم والاختبارات تنجح، ويستمر الاختراق الصامت حتى تتجاوز تكلفة إصلاحه قيمة الميزة التي أحدثته.

---

## الإطار المفاهيمي: لماذا تصمد المعمارية متعددة الطبقات

المقاربة الطبقية نمط عمر في .NET منذ عهد ASP.NET WebForms، وبقاؤه ليس تراجعاً أو تمسكاً بالعتيق — إنه نتيجة بنيوية لكيفية عمل الفرق وتوزيع المسؤوليات وصعود المطورين الجدد. النمط يقسم التطبيق إلى شرائح أفقية — عرض (Presentation)، منطق أعمال (Business Logic)، وصول إلى بيانات (Data Access) — حيث تعتمد كل طبقة على التي تحتها مباشرة. طبقة العرض تستقبل طلبات HTTP وتُعيد استجابات. طبقة منطق الأعمال تحمل قواعد النطاق — Domain Rules — وحالات الاستخدام — Use Cases. طبقة الوصول إلى البيانات تتواصل مع قواعد البيانات والخدمات الخارجية. كل طبقة لها مسؤولية واحدة، واتجاه تبعية واحد، وغرض واحد.

بساطة هذا النموذج هي قوته ونقطة ضعفه في آن واحد. أي مطور يفهم اتجاه التبعيات في دقائق من فحص بنية الحل. لكن بسبب بساطته، تطبقه معظم الفرق دون آليات إنفاذ تمنع التدهور. بدون حدود مُلزمة في وقت الترجمة، تنهار المعمارية متعددة الطبقات إلى رسم تبعي متشابك — Tangled Dependency Graph — يصل فيه العرض مباشرة إلى الوصول، ومنطق الأعمال يستدعي أنماط بنية تحتية ملموسة، والتمييز بين الطبقات لا يتجاوز اتفاقاً على مجلدات. هذا هو ما يصفه روبرت سي مارتن — Robert C. Martin — بنظام العشوائية المتراكمة — Big Ball of Mud — نمط الفشل الأكثر شيوعاً في هندسة البرمجيات.

الفرق بين المعماريتين الطبقات المنضبطة وغير المنضبطة لا يظهر في اختبار المسار السعيد. كود Approach A يترجم ويعمل ويُرجع <code dir="ltr">OrderResult</code> صحيحاً. الفرق يظهر حين: (أ) يُغيّر الفريق قاعدة البيانات من SQL Server إلى PostgreSQL فيتطلب Approach A تعديل كود منطق الأعمال بينما يُغيّر Approach B مشروع الوصول فقط؛ (ب) يكتب مطور اختبار وحدة لـ <code dir="ltr">OrderService</code> فيتطلب Approach B مجرد <code dir="ltr">IOrderRepository</code> وهمياً بينما يتطلب Approach A إعداد <code dir="ltr">DbContext</code> كامل؛ (ج) يشغّل خط أنابيب CI/CD اختبارات معمارية تتحقق من رسم المراجع فيفشل Approach A وينجح Approach B.

```mermaid id="diagram-04-03"
flowchart TB
    subgraph CORRECT ["ال Dependencies الطبقية الصحيحة"]
        direction TB
        C1["طبقة العرض"] -->|"مرجع مشروع"| C2["طبقة منطق الأعمال"]
        C2 -->|"مرجع مشروع"| C3["طبقة الوصول إلى البيانات"]
        C1 -.->|"عقود واجهات"| C4["العقود المشتركة"]
        C2 -.->|"عقود واجهات"| C4
        C3 -.->|"تنفذ"| C4
    end

    subgraph ANTI ["النمط المعادي: الاقتران الخفي"]
        direction TB
        A1["طبقة العرض"] -->|"مرجع مباشر"| A3["طبقة الوصول"]
        A2["طبقة منطق الأعمال"] -->|"DbContext ملموس"| A3
        A1 -->|"service locator"| A4["IServiceProvider"]
        A4 -->|"يحل عند التشغيل"| A3
        A2 -->|"static accessor"| A4
    end

    style CORRECT fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style ANTI fill:#3a1a1a,stroke:#ff4a4a,color:#fff
    style C1 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style C2 fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style C3 fill:#3a1a1a,stroke:#ff4a4a,color:#fff
    style C4 fill:#3a3a1a,stroke:#ffaa4a,color:#fff
    style A1 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style A2 fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style A3 fill:#3a1a1a,stroke:#ff4a4a,color:#fff
    style A4 fill:#3a3a3a,stroke:#888,color:#fff
```

الجانب الأيسر من هذا المخطط يمثل النية المعمارية: التبعيات تتدفق للأسفل فقط، عبر مراجع المشاريع وعقود الواجهات. الجانب الأيمن يمثل ما يحدث دون إنفاذ: طبقة العرض تتصل مباشرة بالوصول، وطبقة منطق الأعمال تُشير إلى أنماط بنية تحتية ملموسة، ونمط Service Locator يُخفي الانتهاك عن أي تحليل ثابت. كلا الرسمين يصفان نظاماً يُترجم وينجح اختباراته. الجانب الأيسر فقط يبقى مفهوماً بعد ستة أشهر من تطوير الميزات بفريق ثمانية مهندسين.

---

## كود C# بالمقاربتين: عقود الواجهات مقابل الاقتران الملموس

التنفيذان التاليان يُنتجان سلوكاً مطابقاً في وقت التشغيل لكود المسار السعيد. كلاهما يُترجم. كلاهما ينجح اختبارات الوحدة. أحدهما يُلزم الحدود الطبقية عبر عقود واجهات، والآخر ينتهكها عبر اقتران ملموس بالبنية التحتية.

<div dir="ltr">

```csharp id="code-04-02"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 02

// ══════════════════════════════════════════════════════════════════════
// المقاربة A — نمط معادي: طبقة منطق الأعمال تُشير إلى DbContext ملموس
//
// هذا الكود يُترجم. الاختبارات تنجح. لكن الخلل المعماري غير مرئي على
// مستوى الوحدة وكارثي على مستوى النظام: طبقة منطق الأعمال اكتسبت
// تبعية في وقت الترجمة إلى Entity Framework Core ومزود قاعدة البيانات
// المحدد وتكوين DbContext. تغيير استراتيجية الحفظ يتطلب تعديل
// كود منطق الأعمال — انتهاك لقاعدة التبعية التي تُنص على أن
// تغييرات البنية التحتية لا تتسرّب إلى قواعد الأعمال.
//
// ══════════════════════════════════════════════════════════════════════

// [X] مشروع .csproj الخاص بطبقة منطق الأعمال يحتوي على:
//    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" />
//
// هذا يعني أن منطق الأعمال "يعرف" SQL Server. الطبقات محطمة.

public sealed class OrderService_A
{
    private readonly AppDbContext _dbContext; // DbContext ملموس — البنية التحتية تتسرّب إلى الأعمال

    public OrderService_A(AppDbContext dbContext) // المنشئ يأخذ نوعاً ملموساً
    {
        _dbContext = dbContext;
    }

    public async Task<OrderResult> PlaceOrderAsync(
        PlaceOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        var order = new Order
        {
            CustomerId = command.CustomerId,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var item in command.Items)
        {
            // منطق الأعمال يتنقل عبر كيانات EF Core المتعقبة مباشرة.
            // هذا يُقيّن قواعد الأعمال بسلوك التتبع في ORM.
            var product = await _dbContext.Products
                .FirstOrDefaultAsync(p => p.Id == item.ProductId, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"المنتج {item.ProductId} غير موجود");

            if (product.Stock < item.Quantity)
                throw new InsufficientStockException(
                    product.Id, item.Quantity, product.Stock);

            product.Stock -= item.Quantity; // تعديل مباشر للكيان — EF Core يتعقب هذا
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });
        }

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken); // منطق الأعمال يتحكم بالمعاملة

        return new OrderResult(order.Id, order.Items.Sum(i => i.UnitPrice * i.Quantity));
    }
}

// ما يحدث خطأً في الإنتاج:
//
// 1. التحويل من SQL Server إلى PostgreSQL يتطلب تعديل .csproj الخاص
//    بمنطق الأعمال للإشارة إلى مزود EF Core مختلف — تغيير يجب أن
//    يكون محصوراً في طبقة الوصول إلى البيانات فقط.
//
// 2. اختبار OrderService يتطلب قاعدة بيانات فعلية أو إعداد EF Core
//    بالذاكرة — لا يمكن اختبار قواعد الأعمال دون تكوين بنية تحتية
//    للحفظ.
//
// 3. فرق متعددة تعدل منطق الأعمال والوصول إلى البيانات فتخلق
//    تعارضات الدمج على تكوينات الكيانات المشتركة.
//
// 4. "قاعدة الأعمال" لتحقق المخزون مرتبطة بسلوك التتبع في EF Core —
//    استخراجها إلى خدمة نطاق قابلة لإعادة الاستخدام يتطلب أيضاً
//    استخراج تبعيات EF Core.
```

</div>

<div dir="ltr">

```csharp id="code-04-03"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 02

// ══════════════════════════════════════════════════════════════════════
// المقاربة B — صحيح: عقود الواجهات تُلزم الحدود الطبقية
//
// طبقة منطق الأعمال تعتمد فقط على التجريدات (IOrderRepository،
// IUnitOfWork). طبقة الوصول إلى البيانات توفر التنفيذات الملموسة.
// سهم التبعية يشير من الوصول إلى الأعمال (تنفذ واجهاتها) لا العكس.
// ══════════════════════════════════════════════════════════════════════

// [OK] طبقة منطق الأعمال تُعرّف العقد:
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

// [OK] طبقة منطق الأعمال تُنفّذ القواعد ضد التجريدات:
public sealed class OrderService_B : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<OrderService_B> _logger;

    // كل تبعية هي واجهة مُعرّفة في طبقة منطق الأعمال.
    // حقل DI يحل التنفيذات الملموسة في وقت التشغيل.
    // لطبقة منطق الأعمال صفر معرفة عن EF Core أو SQL Server
    // أو أي تقنية حفظ.
    public OrderService_B(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ILogger<OrderService_B> logger)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<OrderResult> PlaceOrderAsync(
        PlaceOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "جارٍ إنشاء طلب للعميل {CustomerId}",
            command.CustomerId);

        var order = Order.Create(command.CustomerId);

        foreach (var item in command.Items)
        {
            var product = await _productRepository.GetByIdAsync(
                    item.ProductId, cancellationToken)
                ?? throw new DomainException(
                    $"المنتج {item.ProductId} غير موجود");

            order.AddItem(product.Id, item.Quantity, product.Price);
            // تحقق القواعد يحدث داخل الكيان النطاق —
            // لا في الخدمة، لا في المستودع، لا في DbContext.
        }

        await _orderRepository.AddAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new OrderResult(order.Id, order.TotalAmount);
    }
}

// [OK] طبقة الوصول إلى البيانات توفر التنفيذات الملموسة:
// (تكون في مشروع منفصل: ArchitecturePatternsToolkit.Infrastructure)

public sealed class EfCoreOrderRepository : IOrderRepository
{
    private readonly AppDbContext _dbContext;

    public EfCoreOrderRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Order?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task AddAsync(
        Order order, CancellationToken cancellationToken = default)
    {
        await _dbContext.Orders.AddAsync(order, cancellationToken);
    }
}

// [OK] مشروع .csproj الخاص بمنطق الأعمال يحتوي على:
//    - ArchitecturePatternsToolkit.Domain (يُعرّف الكيانات والواجهات)
//    - Microsoft.Extensions.Logging.Abstractions (لـ ILogger)
//    - لا مرجع إلى Microsoft.EntityFrameworkCore
//    - لا مرجع إلى أي مزود قاعدة بيانات
//
// مشروع .csproj الخاص بالوصول إلى البيانات يحتوي على:
//    - ArchitecturePatternsToolkit.Application (لـ IOrderRepository, IUnitOfWork)
//    - Microsoft.EntityFrameworkCore.SqlServer
//
// اتجاه التبعية: Infrastructure ← Application، لا Application ← Infrastructure.
```

</div>

الفرق بين المقاربتين لا يظهر في اختبار المسار السعيد — كلاهما يُرجع <code dir="ltr">OrderResult</code> بالمجموع الصحيح. الفرق يظهر حين يُغيّر الفريق قاعدة البيانات، أو يكتب اختباراً لـ <code dir="ltr">OrderService</code>، أو يشغّل اختبارات معمارية في خط أنابيب التسليم. المقاربة B تجعل هذه التحديات أداة تكوين بسيطة. المقاربة A تجعلها إعادة هيكلة مؤلمة.

---

## إنفاذ الطبقات عبر مراجع المشاريع ومعدّلات الوصول

الآلية الأساسية لإنفاذ المعمارية متعددة الطبقات في .NET هي رسم مراجع المشاريع — Project Reference Graphs — مقترناً بمعدّلات الوصول — Access Modifiers. كل طبقة مشروع <code dir="ltr">.csproj</code> مستقل. التبعيات تتدفق للأسفل فقط: مشروع العرض يشير إلى مشروع منطق الأعمال؛ مشروع منطق الأعمال يشير إلى مشروع الوصول. لا مراجع دائرية، لا مراجع تصاعدية، لا مراجع بين طبقات غير متجاورة.

المقاربة البسيطة «لا مراجع تصاعدية» تبدو واضحة على الورق. لكن في الممارسة اليومية، تتعرض لضغط مستمر من مطورين يحتاجون اختصارات سريعة. المطور الذي يحتاج بيانات من طبقة الوصول عبر عمليتين يُضيف مرجعاً من العرض إلى الوصول، لأن هذا أسرع من إضافة طريقة جديدة في الخدمة التطبيقية. الكود يترجم. الميزة تعمل. والانتهاك يصبح مرئياً فقط لمن يفحص مراجع المشاريع يدوياً.

الحل المعماري: اجعل الانتهاك خطأً في الترجمة. هذا يعني مشروع <code dir="ltr">.csproj</code> مخصص لطبقة العرض لا يحتوي إلا على مرجع إلى مشروع منطق الأعمال. لا مرجع مباشر إلى الوصول. لا مرجع إلى مكتبة EF Core. لا مرجع إلى أي مزود قاعدة بيانات. المطور الذي يحاول إضافة مرجع مباشر يواجه خطأ ترجمة فوراً — لا يمكنه المتابعة دون تصحيح الهيكل.

هذا الإنفاذ يجب أن يُؤسس أثناء إعداد المشروع الأولي، لا لاحقاً حين تتراكم الاختراقات إلى المئات. الاختبارات المعمارية — التي نفصلها في القسم السادس — تحقق آلياً من أن رسم المراجع يتوافق مع القواعد المحددة، وتفشل البناء عند أي انتهاك. هذا هو الإنفاذ العملي الذي يمنع التدهور التدريجي: كل اختراق يُكتشف في خط أنابيب التسليم قبل أن يصل إلى الإنتاج.

---

## أنماط حقن التبعيات الثلاثة

حقن المنشئ — Constructor Injection — هو النمط السائد في .NET الحديث والوحيد المسموح به لخدمات التطبيق في معمارية طباقية منضبطة. الفئة تُصرح عن تبعياتها كمعاملات لمنشئها، ويحلها حقل DI في وقت الإنشاء. هذا يجعل التبعيات صريحة وقابلة للتحقق في وقت الترجمة — تبعية مفقودة تساوي خطأ في الترجمة — ويُسهّل اختبار الوحدة بتمرير Mock مباشرة إلى المنشئ.

حقن الطريقة — Method Injection — أقل شيوعاً لكنه مناسب حين تكون التبعية مطلوبة لعملية واحدة فقط لا لكامل عمر الفئة. الاهتمامات المستعرضة المارة عبر middleware — مثل <code dir="ltr">CancellationToken</code> أو معرّف الارتباط — مرشحون مناسبون. لا يُنشئ هذا النمط تبعية دائمة؛ الخدمة تُستدعى وتُهمل ضمن نطاق طريقة واحدة.

حقن الخصائص — Property Injection — يجب تجنبه في كود التطبيقات. التبعيات المُحقونة عبر الخصائص غير مرئية في المنشئ، مما يجعل مجموعة التبعيات الحقيقية ضمنية ويضعف التحقق في وقت الترجمة. الاستخدام الوحيد المقبول هو داخل مكونات Framework حيث يتحكم النمط الأساسي في دورة حياة الكائن — مثلاً middleware في ASP.NET Core يعرض <code dir="ltr">HttpContext</code> كخاصية لأن الفئة الأساسية تدير عمره.

القاعدة العملية في .NET الحديث: حقن المنشئ لكل خدمات التطبيق والمستودعات والكيانات النطاقية. حقن الطريقة لسلوكيات middleware المستعرضة. لا حقن خصائص إلا في كود تكامل Framework يفرضه النمط الأساسي. التمييز بين الأنماط الثلاثة ليس نظرياً — حقن المنشئ يجعل مجموعة التبعيات ثابتة وواضحة، وحقن الطريقة يجعلها مؤقتة ومحدودة السياق، وحقن الخصائص يجعلها غير واضحة ومتغيرة.

---

## جذر التركيب

جذر التركيب — Composition Root — هو الموقع الوحيد في التطبيق الذي يُجمع فيه رسم الكائنات — Object Graph. في ASP.NET Core، هذا هو <code dir="ltr">Program.cs</code> وطرق الامتداد التي يستدعيها. كل تسجيلات DI هنا؛ لا يجوز لأي جزء آخر من التطبيق استدعاء <code dir="ltr">services.Add*()</code>.

مركزية التسجيل ليست تنظيمية فحسب بل معمارية. عندما يكون التسجيل موزعاً عبر ملفات ووحدات متعددة، يصبح رسم التبعيات صعب التتبع. المطور الذي يضيف خدمة جديدة قد لا يكتشف تسجيلاً متضارباً في وحدة مختلفة، والمضيف قد يُنفّذ تسجيل الوحدات بترتيب يسبب فشل حل التبعيات عند التشغيل، وهو فشل لا يظهر إلا بنماذج طلبات محددة.

نمط التسجيل على مستوى الوحدة — Module-Level Registration — هو الموصى به للتطبيقات غير التافهة. كل طبقة تُقدّم طريقة امتداد (<code dir="ltr">AddApplicationServices()</code>، <code dir="ltr">AddDataAccessServices()</code>) تُسجّل خدماتها في <code dir="ltr">IServiceCollection</code>. المضيف يستدعي طريقة تسجيل كل وحدة بالتسلسل؛ كل وحدة تُصرح بخدماتها؛ يظل المضيف جاهلاً بالأنواع الملموسة لأي وحدة. هذا هو جذر التركيب: رسم التبعيات تصريح واحد قابل للتدقيق، لا شبكة تسجيلات موزعة وضمنية متناثرة عبر قاعدة الكود.

الفائدة العملية تظهر في قدرة التنقل في الكود. حين يبحث مطور عن كيفية تسجيل خدمة معينة، يفتح ملف التسجيل الخاص بالوحدة بدلاً من البحث في عشرات الملفات. IDE يتتبع مراجع الواجهة بدقة أكبر حين يكون التسجيل مركزاً، مما يُسرّع إعادة الهيكلة ويقلل احتمال فقدان تسجيلات عند نقل الفئات بين الطبقات.

<div dir="ltr">

```csharp id="code-04-11"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 02
//
// تسجيل DI على مستوى الوحدة: كل طبقة تملك تسجيلات خدماتها.
// المضيف ينسّق؛ الوحدات تُصرّح. اتجاه التبعية واضح من كود التسجيل —
// Infrastructure يُسجّل تنفيذات واجهات Application، لا العكس أبداً.

// --- طبقة منطق الأعمال ---
public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        return services;
    }
}

// --- طبقة الوصول إلى البيانات ---
public static class DataAccessServiceExtensions
{
    public static IServiceCollection AddDataAccessServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));
        services.AddScoped<IOrderRepository, EfCoreOrderRepository>();
        services.AddScoped<IInventoryRepository, EfCoreInventoryRepository>();
        services.AddScoped<IUnitOfWork, EfCoreUnitOfWork>();
        return services;
    }
}

// --- طبقة العرض ---
public static class ApiServiceExtensions
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        return services;
    }
}

// --- Program.cs: جذر التركيب ---
var builder = WebApplication.CreateBuilder(args);

// كل وحدة تُسجّل خدماتها. المضيف لا يعرف الأنواع الملموسة التي تقدّمها أي وحدة —
// يعرف فقط أنها متاحة.
builder.Services.AddApplicationServices();
builder.Services.AddDataAccessServices(builder.Configuration);
builder.Services.AddApiServices();

var app = builder.Build();
```

</div>

---

## مشكلة عمر الخدمة — Service Lifetime Management

حقن التبعيات في .NET يدعم ثلاثة أعمار للخدمات: مؤقتة — Transient، نطاقية — Scoped، ومفردة — Singleton. الاختيار بينها قرار معماري له تبعيات مباشرة على صحة النظام تحت الحمل المتزامن.

الخدمات المؤقتة تُنشأ في كل استدعاء <code dir="ltr">GetService<T>()</code>. مناسبة لأدوات خفيفة عديمة الحالة. استخدام Transient لخدمة تُغلّف اتصال قاعدة بيانات يُنشئ اتصالاً جديداً لكل حل — صحيح من ناحية العزل، كارثي من ناحية تجمع الاتصالات تحت الحمل.

خدمات Scoped تُنشأ مرة لكل طلب HTTP وتُشارك عبر كل المكونات في ذلك الطلب. هذا هو العمر الافتراضي للخدمات التي تحمل حالة لكل طلب: سياقات قاعدة البيانات — DbContext —، وحدات العمل — UnitOfWork —، ومؤقتات الطلب. استخدام Scoped لخدمة تحتاج مشاركة بيانات بين الطلبات يخسر البيانات بين الطلبات — المثيل Scope يُدمّر حين ينتهي نطاق الطلب.

خدمات Singleton تُنشأ مرة واحدة وتعيش كامل عمر التطبيق. مناسبة للخدمات عديمة الحالة والآمنة للتزامن — قراء الإعدادات، التخزين المؤقت — أو الخدمات التي تدير موارد مشتركة. الخطأ الأكثر كلفة: استخدام Singleton لخدمة تحمل حالة لكل طلب HTTP في بيئة متعددة الخيوط. إذا سُجل <code dir="ltr">OrderStateCache</code> كـ Singleton وخزّن حالة لكل طلب، تتداخل الطلبات المتزامنة في الذاكرة المشتركة. هذا النوع من الأخطاء لا يظهر إلا في الإنتاج تحت الحمل، ويصعب إعادة إنتاجه في بيئة الاختبار.

المعمارية متعددة الطبقات تُضاعف خطر سوء إدارة العمر. حين يلتقط Singleton في طبقة العرض خدمة Scoped من طبقة الوصول أثناء أول حل له، يحتفظ Singleton بمرجع متقادم لـ DbContext كان نطاقه طلباً منتهياً منذ زمن. الطلبات اللاحقة تحصل على مثيلات Scoped جديدة من حقل DI، لكن Singleton يستمر في استخدام القديمة. النتيجة: تناقض في البيانات لا يظهر في وقت الترجمة ولا في اختبارات الوحدة، ويتجلى فقط تحت الحمل المتزامن المتزامن في الإنتاج.

النمط الإنفذي بسيط: تسجيلات DI يجب أن تكون قابلة للتدقيق، واختبارات معمارية يجب أن تتحقق من عدم اعتماد Singleton على Scoped أو Transient. الاختبار يفحص كود تسجيل DI ومنشئات الأنواع ليتأكد من أن رسم الأعمار لا يحتوي على الحافة الخطرة <code dir="ltr">Singleton → Scoped</code> أو <code dir="ltr">Singleton → Transient</code>. هذا الاختبار يُشغّل في خط أنابيب CI/CD ويفشل البناء عند تقديم انتهاك عمر — وهو أرخص بكثير من اكتشاف الانتهاك في الإنتاج تحت ظروف تؤثر على العملاء.

| العمر | عدد المثيلات | حالة الاستخدام | الحقن الخطير |
|---|---|---|---|
| Transient — مؤقتة | جديد لكل حل | أدوات عديمة الحالة، مصانع خفيفة | تغليف اتصالات قاعدة البيانات (تسرب اتصالات) |
| Scoped — نطاقية | واحد لكل طلب HTTP | DbContext، UnitOfWork، مؤقت الطلب | الالتقاط بواسطة Singleton (مرجع متقادم) |
| Singleton — مفردة | واحد طوال عمر التطبيق | تخزين مؤقت آمن للتزامن، قارئ الإعدادات | احتفاظ بحالة لكل طلب (حالة تنافسية) |

---

## نمط Service Locator المعادي — Anti-Pattern

ينشأ نمط Service Locator المعادي حين يحل الكود التبعيات من حقل DI مباشرة بدلاً من تلقيها عبر حقن المنشئ. في .NET، يظهر عادةً كـ <code dir="ltr">_serviceProvider.GetRequiredService<T>()</code> من كود التطبيق أو النطاق.

في المعمارية متعددة الطبقات، Service Locator مدمر لأنه يُخفي رسم التبعيات. حين تُصرح فئة عن تبعياتها في المنشئ، يكون الرسم مرئياً وقابلاً للتدقيق والإنفاذ — اختبار معماري يستطيع فحص كل منشئ والتحقق من عدم اعتماد أي فئة على نوع من طبقة محظورة. حين تحل فئة التبعيات من الحقل في وقت التشغيل، يختفي الرسم عن التحليل الثابت، وكل حل يصبح نقطة فشل محتملة لا يمكن كشفها قبل وقت التشغيل.

التأثير المعماري مباشر: حدود الطبقات تصبح غير قابلة للتحقق. إذا استدعت فئة في منطق الأعمال خدمة وصول عبر Service Locator، لا خطأ في الترجمة، ولا انتهاك مرجع مشروع، ولا اختبار معماري يستطيع كشف الانتهاك. المعمارية متعددة الطبقات صارت اتفاقاً، لا خاصية هيكلية مفروضة. مع الوقت والعدد الكافي من المطورين، تتآكل الاتفاقات. الخصائص الهيكلية لا تتآكل.

القاعدة العملية المطلقة: لا كود تطبيقي أو نطاق أو أعمال يُسمح له باستدعاء <code dir="ltr">IServiceProvider.GetRequiredService<T>()</code> أو أي طريقة حل في وقت التشغيل. كل التبعيات يجب أن تُستقبل عبر حقن المنشئ، حيث يستطيع المترجم والاختبارات المعمارية التحقق منها. جذر التركيب — <code dir="ltr">Program.cs</code> — هو الكود الوحيد المسموح له بالتعامل المباشر مع حقل DI، ولغرض تجميع رسم الكائنات فقط، لا لحل التبعيات في وقت التشغيل.

---

## مبدأ عزل الواجهات في السياق الطباقي — Interface Segregation

مبدأ عزل الواجهات — Interface Segregation Principle — الذي يُنص على ألا يُجبر المستهلكون على الاعتماد على واجهات لا يستخدمونها، له تأثيرات عملية مباشرة على المعمارية متعددة الطبقات. الواجهات التي تُحدد العقود بين الطبقات يجب أن تكون صغيرة ومركزة ومملوكة للمستهلك لا للمزود.

حين تُعرّف طبقة منطق الأعمال <code dir="ltr">IRepository<T></code> بعشرات العمليات — CRUD واستعلام وتجميع وعمليات مجمّعة — تُجبر طبقة العرض على الاعتماد على واجهة معظمها غير مستخدم. النمط الصحيح: تُعرّف طبقة العرض <code dir="ltr">IOrderQueryService</code> بالطرق التي تحتاجها فقط (<code dir="ltr">GetByIdAsync</code>، <code dir="ltr">SearchAsync</code>). تُعرّف طبقة منطق الأعمال <code dir="ltr">IOrderCommandService</code> بطرق التغيير فقط (<code dir="ltr">PlaceOrderAsync</code>، <code dir="ltr">CancelAsync</code>). كل طبقة تستهلك الواجهات التي تُعرّفها، والتنفيذات تأتي من الطبقة الأدنى. هذا هو CQRS — Command Query Responsibility Segregation — مُطبّقاً على مستوى الواجهات.

الفائدة العملية تظهر في اختبار الوحدة. اختبار يحتاج إلى التحقق من أن مكوناً في طبقة العرض يستدعي خدمة الاستعلام بشكل صحيح يستطيع إنشاء mock لـ <code dir="ltr">IOrderQueryService</code> دون تنفيذ طرق الأمر. هذا يبسّط إعداد الاختبار ويجعل نيته أوضح، ويضمن أن كل اختبار يُمثّل عقد الواجهة الذي يعتمد عليه المكون المُختبر بالضبط.

---

## التعامل مع الاهتمامات المستعرضة عبر الطبقات — Cross-Cutting Concerns

الاهتمامات المستعرضة — التسجيل، التخزين المؤقت، المقاييس، سياسات إعادة المحاولة — تمثل تحدياً خاصاً في المعمارية متعددة الطبقات لأنها تؤثر على طبقات متعددة دون أن تنتمي إلى أي منها. تنفيذها داخل كل طبقة يُكرر الكود وينتهك مبدأ عدم التكرار — Don't Repeat Yourself. تنفيذها كخدمات أساسية مسجلة في الطبقة الأدنى يُدخل تبعية غير مرغوب في الطبقات الأعلى.

الحل العملي: عرّف الواجهات في الطبقة الأنسب ونفّذها عبر المزيّنات — Decorators — في جذر التركيب. لتسجيل عمليات الاستعلام، عرّف <code dir="ltr">IQueryLogger</code> في العقود المشتركة، ونفّذه كـ <code dir="ltr">SerilogQueryLogger</code> في طبقة الوصول إلى البيانات، وزِنّه بمزخرف <code dir="ltr">DebouncingQueryLogger</code> في <code dir="ltr">Program.cs</code>. لا تحتاج طبقة العرض ولا منطق الأعمال إلى معرفة أن التسجيل موجود — لأن المزخرف يُضاف على مستوى التسجيل لا على مستوى الكود.

هذا النهج يتطلب أن تكون مزخرفات الاهتمامات المستعرضة مسجلة في جذر التركيب المركزي لا في وحدات الطبقات. جذر التركيب يرى كل المزيّنات لكل الخدمات، مما يسمح بإدارة الترتيب — مزخرف التخزين المؤقت خارج مزخرف التحقق — دون أن تعرف أي طبقة عن وجود الآخر.

---

## متى تُخترق الطبقات بشكل متحكم — Controlled Exceptions

القاعدة الصارمة «لا مراجع تصاعدية» لها استثناءات محدودة ومنضبطة لمشاكل تقنية معروفة. النمط الأكثر شيوعاً هو حقن خدمات التطبيق في البنية التحتية — Injecting Application Services in Infrastructure — حيث تحتاج مكون بنية تحتية مثل <code dir="ltr">BackgroundService</code> أو middleware إلى استدعاء خدمة تطبيقية لتنفيذ مهمة خلفية.

في هذه الحالة، تُنشأ واجهة للخدمة التطبيقية في العقود المشتركة، وتُنفّذ في طبقة منطق الأعمال، وتُسجّل في DI، وتُحل عبر حقن المنشئ في مكون البنية التحتية. هذا يختلف عن الاختراق غير المنضبط لأن الواجهة مُعرّفة في العقود المشتركة لا في طبقة الأعمال مباشرة. قاعدة التبعية الفعلية هي: Infrastructure يعتمد على Shared Kernel؛ Shared Kernel لا يعتمد على Infrastructure — وهو عكس التبعية المُطبّق على مستوى الوحدة.

الانضباط المطلوب هنا: وثّق كل اختراق متحكم في ملف قرارات معمارية. قرار استخدام واجهة طبقة أعلى من طبقة أدنى يجب أن يكون مبرراً وموقعاً من مالك المعمارية ومُراجعاً عند كل إصدار رئيسي. الاستثناءات الواعية أوضح من الاختراقات الصامتة.

---

## قابلية الاختبار كنتيجة مباشرة للانضباط الطباقي

اختبار الوحدة لخدمة تطبيقية في معمارية طباقية منضبطة لا يحتاج قاعدة بيانات ولا خط HTTP ولا أي بنية تحتية. <code dir="ltr">OrderService_B</code> يستقبل <code dir="ltr">IOrderRepository</code> و <code dir="ltr">IUnitOfWork</code> عبر حقن المنشئ — كلاهما واجهات. اختبار الوحدة يمرر Mock للمستودع و Mock لوحدة العمل ويتحقق من سلوك الخدمة في ميكروثانية.

قابلية الاختبار ليست غاية في حد ذاتها — إنها مؤشر تشخيصي لصحة المعمارية. إذا كان اختبار فئة ما صعباً، فهناك تبعية خفية أو اقتران غير مبرر. اختبار الخدمات التطبيقية دون بنية تحتية هو ممارسة قياسية في أي مشروع .NET منضبط. اختبارات البنية التحتية — التي تتحقق من صحة الاستعلامات وسلوك عملاء HTTP — تُكتب بشكل منفصل كاختبارات تكامل — Integration Tests — ضد قاعدة بيانات اختبارية أو خادم HTTP وهمي. الفصل بين نوعي الاختبارات هو تطبيق مباشر لفصل الاهتمامات على مستوى منهجية الاختبار.

الدورة الفضيلية للطباقية المنضبطة واضحة: حدود مُلزمة → واجهات نظيفة → إعداد اختبار بسيط → تغطية اختبار عالية → ثقة لإعادة الهيكلة → حدود مُحافظ عليها. العكس هو الدورة المذمومة: حدود منتهكة → تبعيات ملموسة → إعداد اختبار معقد → تغطية منخفضة → خوف من إعادة الهيكلة → اختراقات متراكمة. الفرق بين الدورتين ليس مهارة المطور — إنه هل الحدود هيكلية أم اتفاقية.

---

## المزالق و أسباب الفشل في الإنتاج — Operational Implications

**اختصار العرض إلى الوصول.** انتهاك المعمارية متعددة الطبقات الأكثر شيوعاً. مطور يحتاج عرض بيانات تتطلب ربطاً عبر جدولين. الخدمة التطبيقية الحالية لا تكشف شكل البيانات المطلوب. بدلاً من إضافة طريقة جديدة في الخدمة، يُضيف مرجعاً مشاريعاً مباشراً من العرض إلى الوصول، ويحقن المستودع مباشرة، ويستعلم قاعدة البيانات من الـ controller. الكود يترجم والميزة تعمل والانتهاك غير مرئي لكل من لا يفحص مراجع المشاريع يدوياً. هذا الانتهاك يتراكم: كل مطور لاحق، برؤية الانتهاك الحالي، يستنتج أن الطبقات مجرد توصية لا قاعدة.

**مرجع البنية التحتية في منطق الأعمال.** خدمة تطبيقية تحتاج إرسال بريد إلكتروني بعد إنشاء طلب تُشير إلى <code dir="ltr">SmtpClient</code> مباشرة بدلاً من الاعتماد على واجهة <code dir="ltr">IEmailSender</code> مُعرّفة في طبقة منطق الأعمال. هذا يُقيّن قاعدة الأعمال (إرسال تأكيد الطلب) بتنفيذ البنية التحتية (SMTP)، مما يمنع استبدال آلية البريد أو اختبارها بشكل مستقل. التبعية دائمة: التحويل من SMTP إلى مزود بريد عبر API يتطلب الآن تعديل كود منطق الأعمال.

**تراكم النواة المشتركة.** مشروع <code dir="ltr">Common</code> أو <code dir="ltr">Shared</code> يتراكم عليه أنواع تشير إليها كل الطبقات. يبدأ بأنواع مشروعة — DTOs، استثناءات، ثوابت — لكنه يمتص تدريجياً فئات كيانات وواجهات مستودعات وأعمالاً نطاقية يجب أن تعيش في طبقات محددة. المشروع المشترك يصبح ثقباً تبعياً: كل طبقة تعتمد عليه، وهو يعتمد على كل شيء، والطبقات لا تتجاوز اتفاقاً حول تجميع مونوليتي مشترك.

** عدم تطابق عمر DI.** Singleton التقط خدمة Scoped أثناء أول حل له. خدمة Scoped — مثل DbContext — تُنشأ لطلب HTTP واحد، لكن Singleton يحتفظ بمرجع إليها إلى ما لا نهاية. الطلبات اللاحقة تحصل على مثيلات Scoped جديدة، لكن Singleton يستمر في استخدام القديمة. النتيجة: قراءات بيانات من نطاق معاملة منفصل، ومؤقتات تخزين مؤقت تتصل بـ DbContext مربوط بطلب انتهى منذ دقائق، وتعرض متقطع للبيانات لا يظهر إلا تحت الحمل المتزامن.

السمة المشتركة بين أسباب الفشل الأربعة: الكود يترجم والاختبارات تنجح والانتهاك غير مرئي لكل من لا يفحص القيود المعمارية على مستوى النظام. المعالجة ثلاثية: اختبارات معمارية تكشف الانتهاكات تلقائياً (S06)، ومعدّلات وصول تجعل وصول بين الطبقات خطأ في الترجمة، وانضباط فريق يتعامل مع انتهاكات الطبقات باعتبارها أخطاء لا اختصارات مقبولة.

---

## انتقال إلى القسم الثالث

المعمارية متعددة الطبقات حين تُنفّذ بشكل صحيح عبر مراجع المشاريع ومعدّلات الوصول وحقن المنشئ والاختبارات المعمارية، توفر أساساً هيكلياً متيناً للتطبيقات المؤسساتية. لكن للنطاقات المعقدة ذات الفرق المتعددة ونماذج الأعمال المتغيرة، يلزم انضباط يعالج التعقيد الذي لا تكتشفه الطبقات وحدها.

المحدودية الهيكلية للطباقية: منطق الأعمال لا يزال «يعرف» تبعياته البنية التحتية. طبقة الوصول إلى البيانات تقع أسفلها في رسم التبعيات، وطبقة منطق الأعمال تعتمد على واجهات تُنفّذها طبقة الوصول — مما يعني أن منطق الأعمال لا يستطيع الوجود دون طبقة الوصول. سهم التبعية يشير بالاتجاه الخاطئ لتحقيق الاستقلالية النطاقية الحقيقية.

القسم الثالث يُعالج هذا الإشكال بإدخال المعمارية النظيفة — Clean Architecture — والمعمارية السداسية — Hexagonal Architecture — نمطان يبنيان على أساس الطبقات لكنهما يعكسان اتجاه التبعية: النطاق يُعرّف الواجهات، والبنية التحتية تُنفّذها. هما متطابقان هيكلياً — التشاكل البنيوي — Structural Isomorphs — يُعبّران عن المبدأ نفسه بمفردات مختلفة.

# القسم الثالث — المعمارية النظيفة، المعمارية السداسية، وقاعدة التبعية

## الأطروحة الجوهرية

المعماريات لا تفشل في لحظة التبني، بل تنهار في لحظة الاختراق. عندما يتبنى فريق المعمارية النظيفة - Clean Architecture، يرسم الدوائر المركزية الأربعة على لوحة بيضاء، يُنشئ أربعة مشاريع في الحل - وبعد ستة أشهر يحمل الكيان النطاق سمة <code dir="ltr">[Key]</code> وتعليق <code dir="ltr">[Column]</code> وتعليمة <code dir="ltr">using</code> لـ <code dir="ltr">System.Text.Json</code>. المعمارية لم تُهجر. تآكلت، بتنازل واحد في كل مرة، حتى أصبحت طبقة النطاق مقترنة بالبنية التحتية بالضبط كما يكون المونوليت المسطح. قاعدة التبعية - Dependency Rule — المراجع البرمجية يجب أن تشير نحو الداخل نحو السياسات الأعلى مستوى، لا نحو الخارج نحو التفاصيل المنخفضة — هي القيود الوحيد الذي يحدد إن كانت المعمارية بنيوية أم زخرفية. حين تصمد القاعدة، يكون النظام قابلاً للاختبار والتحويل والتطور. حين تُخرق، يصبح النظام مونوليتاً طبقياً بمشاريع إضافية.

---

## الإطار المفاهيمي: مفردتان، مبدأ واحد

المعمارية النظيفة والمعمارية السداسية — Structural Isomorphs — التشاكل البنيوي. كلاهما يُعبّر عن مبدأ عكس التبعية - Dependency Inversion Principle بمفردات مختلفة، وفهم كلتيهما يمنع القياد بأسماء أطر واحدة.

المعمارية النظيفة - Clean Architecture، التي صاغها روبرت سي مارتن - Robert C. Martin، تنظم النظام في دوائر مركزية - Concentric Rings: النطاق - Domain — الكيانات وكائنات القيمة والثوابت النطاقية — في المركز. طبقة التطبيق - Application — حالات الاستخدام والتنسيق — حولها. طبقة البنية التحتية - Infrastructure — الحفظ والرسائل والخدمات الخارجية — حولها. طبقة العرض - Presentation — Controllers وواجهات API — في الأطراف. أسهم التبعية تشير نحو الداخل. طبقة العرض تعتمد على طبقة التطبيق. طبقة التطبيق تعتمد على النطاق. طبقة البنية التحتية تنفذ واجهات محددة في النطاق. لا طبقة تعتمد على طبقة خارجها.

المعمارية السداسية - Hexagonal Architecture، التي صاغها أليستير كوبرن - Alistair Cockburn، تنظم النظام في نواة محاطة بمنافذ ومكيفات - Ports and Adapters. المنفذ - Port هو عقد تحدده النواة: واجهة تصرح بالعمليات التي يحتاجها النواة من العالم الخارجي. المحوّل - Adapter هو التنفيذ الملموس لذلك العقد من مكون بنية تحتية. المنافذ الواردة - Inbound Ports تستقبل أوامر من الخارج؛ المنافذ الصادرة - Outbound Ports تستدعي خدمات في الخارج. سهم التبعية يشير نحو الداخل: المحوّلات تعتمد على واجهات المنافذ المحددة من النواة، لا العكس.

التكافؤ البنيوي دقيق. الدوائر المركزية في المعمارية النظيفة تطابق النواة والمحيط في السداسية. الواجهات في النظيفة تطابق المنافذ في السداسية. التنفيذات في النظيفة تطابق المحوّلات في السداسية. الفرق مفرداتي لا هندسي.

```mermaid id="diagram-04-04"
flowchart LR
    subgraph CLEAN ["العمارة النظيفة — دوائر مركزية"]
        direction TB
        C_P["طبقة العرض<br/>Controllers · Minimal APIs"]
        C_A["طبقة التطبيق<br/>حالات الاستخدام · DTOs"]
        C_D["النطاق<br/>الكيانات · Value Objects · الثوابت"]
        C_I["البنية التحتية<br/>EF Core · HttpClient · Messaging"]

        C_P -->|"تعتمد على"| C_A
        C_A -->|"تعتمد على"| C_D
        C_I -->|"تنفذ واجهات من"| C_D
    end

    subgraph HEX ["العمارة السداسية — منافذ ومكيفات"]
        direction TB
        H_A1["مكيف<br/>EF Core Repository"]
        H_A2["مكيف<br/>REST API Client"]
        H_A3["مكيف<br/>RabbitMQ Publisher"]
        H_Core["النواة<br/>Domain + Application"]
        H_A4["مكيف<br/>Minimal API Controller"]
        H_A5["مكيف<br/>CLI Interface"]

        H_A1 -->|"تنفذ منفذ صادر"| H_Core
        H_A2 -->|"تنفذ منفذ صادر"| H_Core
        H_A3 -->|"تنفذ منفذ صادر"| H_Core
        H_Core -->|"تُعرّف منفذ وارد"| H_A4
        H_Core -->|"تُعرّف منفذ وارد"| H_A5
    end

    style CLEAN fill:#0a1628,stroke:#4a9eff,color:#fff
    style HEX fill:#0a2818,stroke:#4affaa,color:#fff
    style C_P fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style C_A fill:#1a3a3a,stroke:#4affff,color:#fff
    style C_D fill:#3a1a3a,stroke:#ff4aff,color:#fff
    style C_I fill:#3a3a1a,stroke:#ffaa4a,color:#fff
    style H_Core fill:#3a1a3a,stroke:#ff4aff,color:#fff
    style H_A1 fill:#1a3a3a,stroke:#4affff,color:#fff
    style H_A2 fill:#1a3a3a,stroke:#4affff,color:#fff
    style H_A3 fill:#1a3a3a,stroke:#4affff,color:#fff
    style H_A4 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style H_A5 fill:#1a1a3a,stroke:#4a4aff,color:#fff
```

يُقدّم هذا المخطط النموذجين جنباً إلى جنب. على اليسار، الدوائر المركزية الأربعة للمعمارية النظيفة مع أسهم تبعية تشير نحو الداخل. على اليمين، نواة المعمارية السداسية محاطة بفئات المحوّلات، كل منها ينفذ واجهة منفذ محددة من النواة. الخلفيات الداكنة تُميّز المفردتين: الأزرق القاتم لدوائر النظيفة، والأخضر لحدود مكيفات السداسية. القيود البنيوي متطابق في كليهما: النطاق (الدائرة البنفسجية في النظيفة، والنواة البنفسجية في السداسية) لا يعتمد على أي شيء خارجه. كل مكون آخر يعتمد على تجريدات النطاق، لا العكس.

في ممارسة .NET، كثيراً ما تُدمج المفردتان. الدوائر المركزية في المعمارية النظيفة توفر بنية الحل — أربعة مشاريع فئات، كل منها يشير فقط إلى المشاريع الداخلية. مفردات المنافذ والمحوّلات توفر إرشادات تصميم الواجهات — واجهات صغيرة ومركزة تصرح بما يحتاجه النطاق، مع تنفيذات ملموسة موصولة عبر حقن التبعيات. يُنتج الدمج معمارية واضحة بنيوياً ودقيقة مدلولاً.

## كود C# بالمقاربتين: مقترنة بإطار مقابل حرة من الإطار

قاعدة التبعية تُختبر على الكيان النطاق. إذا حمل الكيان أي سمة إطارية أو أي مرجع بنية تحتية أو أي تبعية تسلسل، تُنتهك القاعدة — بغض النظر عن مدى نظافة بقية المعمارية.

<div dir="ltr">

```csharp id="code-04-04"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 03
//
// ══════════════════════════════════════════════════════════════════════
// المقاربة A — نمط معادي: كيان نطاق بتبعيات أطر
//
// هذا الكيان يعرف Entity Framework، والتسلسل، وASP.NET Core.
// لا يمكن اختباره دون سياق قاعدة بيانات. تغيير تقنية الحفظ
// يتطلب تعديل هذا الكيان — الانتهاك الذي تمنعه قاعدة التبعية.
// ══════════════════════════════════════════════════════════════════════

using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ArchitecturePatternsToolkit.Domain.Entities;

public class Order
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [Column(TypeName = "nvarchar(100)")]
    public string CustomerName { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    [JsonIgnore]
    public DateTime CreatedAt { get; set; }

    public OrderStatus Status { get; set; }
}

// ── نقاط الفشل ────────────────────────────────────────────────────────
// 1. [Key]، [Column] — سمات EF Core في النطاق. تغيير ORM يتطلب
//    تعديل هذا الكيان.
// 2. [JsonIgnore] — سلوك التسلسل في النطاق. تغيير صيغة API يتطلب
//    تعديل هذا الكيان.
// 3. string CustomerName — لا كائن قيمة. النطاق لا يستطيع فرض أن
//    يكون اسم العميل غير فارغ ومقطوع ومحدد الطول دون تشتت التحقق
//    عبر كل مسار كود.
// 4. decimal TotalAmount — نوع بدائي خام. لا يمكن فرض اتساق العملة
//    على مستوى النوع؛ مجموعتا Money بعملتين مختلفتين تُجمعان دون
//    خطأ.
// 5. لا سلوك — الكيان كيس بيانات. قواعد الأعمال تعيش في خدمات
//    ومستودعات و controllers لا في الكيان نفسه.

// ══════════════════════════════════════════════════════════════════════
//
// المقاربة B — صحيح: كيان نطاق بلا تبعيات أطر
//
// النمط الصحيح: لا تعليمة using لأي إطار. لا EF Core، لا ASP.NET
// Core، لا مكتبة تسلسل. قواعد الأعمال مُعبّرة عنها كmethods على
// الكيان نفسه. كائنات القيمة تفرض الثوابت على مستوى النوع. آلية
// الحفظ والنقل والتسلسل — كلها غائبة. هذا الكيان يمكن اختباره
// باستدعاء Order.Create(...) والتحقق من النتيجة — لا قاعدة بيانات،
// لا خط HTTP، لا مكتبة تضمين مطلوبة.

namespace ArchitecturePatternsToolkit.Domain.Entities;

public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public Money TotalAmount { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

    public static Order Create(
        Guid customerId,
        IReadOnlyList<OrderItem> items)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("Customer ID is required.");

        if (items.Count == 0)
            throw new DomainException(
                "Order must contain at least one item.");

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Status = OrderStatus.Draft,
            TotalAmount = Money.Sum(items.Select(i => i.LineTotal))
        };

        order._items.AddRange(items);
        return order;
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException(
                $"Cannot confirm order in {Status} status.");
        Status = OrderStatus.Confirmed;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Shipped)
            throw new DomainException(
                "Cannot cancel a shipped order.");
        Status = OrderStatus.Cancelled;
    }
}

// ── الضمانات ──────────────────────────────────────────────────────────
// 1. لا تعليمة using لأي إطار — الكيان يُترجم ضد System.Runtime
//    فقط. لا EF Core، لا ASP.NET، لا مكتبة JSON.
// 2. كائن قيمة Money — اتساق العملة مُفرض على مستوى النوع.
//    Money.Sum() يتحقق من تطابق العملة داخلياً.
// 3. خاصية private set على كل الخصائص — الحالة لا تتغير إلا عبر
//    methods الكيان التي تفرض الثوابت.
// 4. طريقة مصنع Create() — تُحلّ إنشاء التحقق. الطريقة الوحيدة
//    لإنشاء Order هي عبر مسار يتحقق من قواعد الأعمال.
// 5. سلوك على الكيان — Confirm() و Cancel() تفرض انتقالات الحالة.
//    قواعد الأعمال تعيش حيث تعيش البيانات.
```

</div>

التأثير المعماري للمقاربة A بنيوي وتراكمي. كل سمة <code dir="ltr">[Key]</code> تربط النطاق بـ EF Core. كل سمة <code dir="ltr">[JsonIgnore]</code> تربط النطاق بتسلسل ASP.NET Core. كل نوع بدائي <code dir="ltr">decimal</code> يربط النطاق بتحقق يجب أن يكون إنفاذاً في وقت الترجمة. التحول من EF Core إلى Dapper يتطلب تعديل الكيان. التحول من REST إلى gRPC يتطلب تعديل الكيان. طبقة النطاق — الكود الأعلى قيمة في النظام — تصبح الطبقة التي يجب أن تتغير حين تتغير البنية التحتية. هذا هو عكس قاعدة التبعية تماماً: الطبقة الأعمق تعتمد على الطبقات الخارجية.

المقاربة B تزيل نقاط الاقتران هذه عبر ثلاثة آليات. أولاً، لا مراجع أطر للكيان: ملف <code dir="ltr">.csproj</code> الخاص بمشروع النطاق لا يحتوي على مراجع NuGet ولا مراجع مشاريع للبنية التحتية. ثانياً، يستخدم الكيان أشياء قيم (<code dir="ltr">Money</code>، <code dir="ltr">OrderItem</code>) تُغلّف قواعد الأعمال على مستوى النوع، مستبدلة التحقيقات في وقت التشغيل بقيود في وقت الترجمة. ثالثاً، يحتوي الكيان على سلوك (<code dir="ltr">Create</code>، <code dir="ltr">Confirm</code>، <code dir="ltr">Cancel</code>) يفرض ثوابت الأعمال مباشرة، مُزيل الحاجة لخدمات خارجية تحتوي منطق أعمال.

تأمل هذا الكيان: لا سمات <code dir="ltr">[Key]</code>، لا تعليقات <code dir="ltr">[Column]</code>، لا مراجع <code dir="ltr">DbContext</code>، لا تبعيات <code dir="ltr">JsonSerializer</code>، لا أنواع إرجاع <code dir="ltr">IActionResult</code>. الكيان تمثيل نقي لقواعد الأعمال: له حالة وسلوك وثوابت. آلية الحفظ والنقل والتسلسل — كلها غائبة. يمكن اختبار هذا الكائن باستدعاء <code dir="ltr">Order.Create(...)</code> والتحقق من النتيجة — لا قاعدة بيانات، لا HTTP، لا إطار mock. الاختبار مباشر وسريع وموثوق. يتحقق من قواعد الأعمال في ميكروثانية بدلاً من ثوانٍ.

تأثير هذا على قاعدة الكود كبير. عندما تكون كيانات النطاق حرة من تبعيات الأطر، تصبح طبقة البنية التحتية قابلة للاستبدال فعلياً. التحول من EF Core إلى Dapper يتغير فقط في البنية التحتية. التحول من SQL Server إلى PostgreSQL يتغير فقط في البنية التحتية. التحول من REST إلى GraphQL يتغير فقط في العرض. النطاق — الكود الأعلى قيمة — يبقى مستقراً تماماً.

---

## الدوائر المركزية الأربعة

تُحدد المعمارية النظيفة أربع دوائر مركزية - Concentric Circles، كل منها يمثل مستوى تجريداً. الدائرة الأعمق هي النطاق: الكيانات، كائنات القيمة - Value Objects، أحداث النطاق - Domain Events، الثوابت. التي تليها هي طبقة التطبيق: حالات الاستخدام - Use Cases، الخدمات التطبيقية، منطق التنسيق. التي تليها هي طبقة البنية التحتية: الوصول إلى قواعد البيانات، عملاء الخدمات الخارجية، عمليات نظام الملفات. الدائرة الخارجية هي طبقة العرض: Controllers، واجهات API، مكونات واجهة المستخدم.

تُحدد قاعدة التبعية - Dependency Rule أن كل دائرة قد تعتمد فقط على الدوائر الأعمق منها. طبقة العرض تعتمد على طبقة التطبيق. طبقة التطبيق تعتمد على النطاق. طبقة البنية التحتية تنفذ واجهات محددة في النطاق. لا دائرة تعتمد على دائرة خارجها.

---

## المنافذ والمحوّلات في .NET

المنافذ الصادرة - Outbound Ports تشمل واجهات المستودعات (<code dir="ltr">IOrderRepository</code>) للوصول إلى قواعد البيانات، واجهات عملاء HTTP (<code dir="ltr">IPaymentGateway</code>) للتكامل مع خدمات طرف ثالث، واجهات ناقلي الرسائل (<code dir="ltr">IEventPublisher</code>) لنشر أحداث النطاق. المنافذ الواردة - Inbound Ports تشمل واجهات معالجة الأوامر (<code dir="ltr">IPlaceOrderHandler</code>)، واجهات الاستعلام (<code dir="ltr">IOrderQueryService</code>)، واجهات التحقق (<code dir="ltr">IOrderValidator</code>). كل منفذ يمثل عقداً واحداً وواضحاً، والنطاق لا يعرف أي تفاصيل عن المحوّل الذي سيشغّل هذا العقد في الإنتاج.

هذا التفريق مفيد بشكل خاص في تطبيقات CQRS حيث عمليات الأمر والاستعلام لها متطلبات أداء واتساق مختلفة. المنافذ الواردة لعمليات الأمر قد تتطلب اتساقاً قوياً معاملاتياً، بينما المنافذ الصادرة للاستعلامات قد تحتاج تخزيناً مؤقتاً في Redis لأداء عالٍ. الفصل بينهما يسمح بتحسين كل مسار باستقلال.

---

## طبقة النطاق: صفر تبعيات للأطر

كائن النطاق — المكون الأعمق في المعمارية — يجب أن يكون له صفر تبعيات لأي إطار. هذه هي القاعدة التي تجعل المعمارية النظيفة تعمل، وهي القاعدة الأكثر انتهاكاً في الممارسة. عند الالتزام بهذه القاعدة، الفوائد ملموسة: يمكن اختبار النطاق في ميكروثانية دون بنية تحتية. يمكن استبدال Entity Framework بأي ORM آخر دون تغيير سطر في النطاق. يمكن تشغيل النطاق نفسه على واجهة ويب وواجهة سطر أوامر وخدمة خلفية دون تغيير قواعد الأعمال.

المقايضة حقيقية: المعمارية النظيفة تتطلب عملاً تصميمياً في البداية، ومشاريع أكثر في الحل، وواجهات أكثر، وطبقات تجريد إضافية. لتطبيق CRUD بسيط، هذا عبء غير مبرر. لكن لنظام مؤسساتي معقد مع قواعد أعمال متطورة وتكاملات متعددة وأفق صيانة طويل، يعوض هذا العبء نفسه عند أول تغيير كبير في البنية التحتية.

---

## طبقة عزل التغيير: حماية النطاق من الخارج

عند التكامل مع أنظمة خارجية ذات نماذج بيانات خاصة ومتغيرة، تمنع طبقة عزل التغيير - Anti-Corruption Layer (ACL) تلوث النطاق بالنماذج الخارجية. ACL تترجم بين التمثيلات الخارجية والتمثيلات النطاقية، وتضمن أن النطاق يتحدث لغته الخاصة ولا يتبنى مفردات النظام الخارجي.

في .NET، تُنفذ ACL عادةً كفئة مكيف تغلف <code dir="ltr">Client</code> خارجياً وتعيّن الاستجابة الخارجية إلى كائن نطاقي متوافق. المحوّل ينفذ واجهة منفذ صادر محدد من النطاق. النطاق لا يرى النموذج الخارجي أبداً.

هذا النمط حاسم عند التكامل مع أنظمة قديمة - Legacy Systems ذات نماذج سيئة التصميم أو هياكل متغيرة. بدون ACL، تتسرب تغييرات النموذج الخارجي إلى النطاق، مخلقة تبعية تقوّض فائدة المعمارية النظيفة. مع ACL، تُحتوى تغييرات النموذج الخارجي داخل المحوّل فقط.

### ACL في التطبيقات متعددة الأنظمة

عند التكامل مع أنظمة خارجية متعددة — نظام محاسبة قديم، بوابة دفع خارجية، خدمة مخزون تابعة لطرف ثالث — يتضاعف دور طبقة عزل التغيير. كل تكامل يحتاج ACL مستقلة تعزل النطاق عن خصوصية كل نظام خارجي. بدون هذا العزل، يتسرب نموذج النظام القديم — حقول غير طبيعية، أسماء غامضة، منطق أعمال مكرر — إلى النطاق النقي، مما يلغي فائدة المعمارية النظيفة كلها.

هيكل ACL في .NET يتبع نمطاً متسقاً. لكل تكامل خارجي: (1) منفذ صادر — واجهة <code dir="ltr">IPaymentGateway</code> في النطاق تحدد العمليات التي يحتاجها النطاق: <code dir="ltr">AuthorizePayment</code>، <code dir="ltr">CapturePayment</code>، <code dir="ltr">RefundPayment</code>. (2) مكيف — فئة <code dir="ltr">StripePaymentGateway</code> في Infrastructure تنفذ المنفذ باستخدام Stripe SDK. (3) محول — إذا كان SDK الخارجي يعيد <code dir="ltr">PaymentIntent</code> بنموذجه الخاص، يحوله المحوّل إلى كائن نطاقي <code dir="ltr">PaymentResult</code>. النطاق لا يرى <code dir="ltr">Stripe.PaymentIntent</code> أو <code dir="ltr">Stripe.Charge</code> أو أي نوع من Stripe SDK. لو تغيرت بوابة الدفع من Stripe إلى Adyen غداً، يتغير مكيف واحد فقط.

---

## التركيب بدلاً من الوراثة

تفضل المعمارية النظيفة الحديثة في .NET التركيب - Composition على الوراثة - Inheritance في طبقة النطاق. الكيانات تُركب من كائنات القيمة — Money، Address، OrderItem — بدلاً من الوراثة من فئات أساسية. التركيب ينتج مكونات مسطحة وقابلة للاختبار والاستبدال؛ الوراثة تنتج تسلسلات عميقة ومقترنة.

كائنات القيمة - Value Objects أداة قوية للتعبير عن ثوابت النطاق. نوع <code dir="ltr">Money</code> الذي يختزن المبلغ والعملة، بعملة <code dir="ltr">+</code> مُحمّلة تتحقق من اتساق العملة، يمنع فئة كاملة من أخطاء الأعمال في وقت التشغيل. محاولة جمع دولار مع يورو تفشل في وقت التشغيل بدلاً من أن تمر صامتة وتفسد البيانات. كائن <code dir="ltr">Address</code> بحقول مطلوبة — الشارع، المدينة، الدولة، الرمز البريدي — يمنع بيانات العنوان غير المكتملة من دخول النطاق.

أهمية كائنات القيمة تتجاوز منع الأخطاء: تعطي النطاق تعبيراً أنيقاً للثوابت. بدلاً من <code dir="ltr">decimal TotalAmount</code> و<code dir="ltr">string Currency</code> كحقول مستقلة، يمتلك النطاق كائناً <code dir="ltr">Money</code> يحمل المعنى الكامل ويحمي الثوابت تلقائياً. هذا التحول من البيانات المجردة إلى الكائنات ذات المعنى هو ما يجعل كود النطاق مقروءاً حتى لغير المطورين.

---

## النواة المشتركة — Shared Kernel

في بيئات الفرق المتعددة، قد تشترك سياقات نطاق متعددة في مجموعة صغيرة من الأنواع المشتركة: أشياء قيم (<code dir="ltr">Money</code>، <code dir="ltr">Address</code>)، فئات كيانات أساسية (<code dir="ltr">Entity<TId></code>)، وأساس أحداث النطاق (<code dir="ltr">IDomainEvent</code>). تُستخرج هذه الأنواع المشتركة إلى مشروع <code dir="ltr">SharedKernel.csproj</code> يشير إليه كل مشروع نطاق. النواة المشتركة تتبع نفس قواعد التبعية كمشروع النطاق: صفر تبعيات بنية تحتية، مكتبات .NET الأساسية فقط. التغييرات على النواة المشتركة تتطلب تنسيقاً عبر كل الفرق المعتمدة، مما يعني أن النواة المشتركة يجب أن تبقى صغيرة ومستقرة قدر الإمكان. الخطأ الشائع هو توسيع النواة المشتركة بمرور الوقت حتى يتجاوز تكلفة التنسيق فائدة المشاركة.

---

## متى تستحق المعمارية النظيفة الاستثمار

المعمارية النظيفة تفرض عبئاً هيكلياً لا تحتاجه التطبيقات البسيطة. واجهة CRUD بأربع نقاط نهاية وجدول واحد لا تستفيد من أربع دوائر مركزية وطبقات منع فساد وأحداث نطاق.

يستحق النمط الاستثمار عندما: النطاق يملك قواعد أعمال معقدة تتغير باستقلال عن البنية التحتية؛ التطبيق سيُصان لسنوات مع فرق متعددة؛ البنية التحتية قد تتغير؛ أو قواعد الأعمال تحتاج اختباراً واسعاً دون أعباء بنية تحتية.

مؤشرات عملية تدل على حاجتك للمعمارية النظيفة: اختبارات الوحدة تتطلب اتصال قاعدة بيانات — نطاقك مرتبط بالبنية التحتية. قواعد الأعمال موزعة عبر Controllers وطرق مستودعات وفئات خدمات دون نموذج نطاق واضح — معماريتك بالفعل كرة طين كبيرة. تغيير قواعد أعمال يتطلب تعديل ملفات في ثلاث طبقات أو أكثر — الطبقات غير منفصلة بشكل صحيح. فريقك يقضي وقتاً في تتبع التبعيات أكثر من تنفيذ منطق الأعمال — المعمارية تعمل ضدك.

الدليل العملي: إذا كان النطاق يملك أقل من ثلاث ثوابت أعمال مهمة ومتطلبات تعقيد منخفضة، استخدم المعمارية الطبقية (القسم الثاني). إذا كان يملك ثوابت معقدة وسياقات نطاق متعددة وبنية تحتية متغيرة، استخدم النظيفة. المعيار ليس حجم الفريق أو التطبيق، بل تعقيد النطاق والعمر الافتراضي للنظام.

الاختيار بين المعمارية الطبقية والنظيفة ليس نهائياً. في بعض المشاريع، نبدأ بالمعمارية الطبقية لأن النطاق بسيط ومتطلبات التعقيد منخفضة. مع الوقت ونمو النظام، يصبح الانتقال إلى النظيفة مبرراً. الانتقال التدريجي ممكن: ابدأ بفصل الكيانات في مشروع نطاق منفصل، ثم انقل خدمة تطبيقية واحدة إلى النمط النظيف، ثم التالية. هذا النهج أقل خطراً من إعادة الكتابة الكاملة.

---

## إدارة المعاملات عبر الحدود المعمارية

المعاملات التي تمتد عبر حدود المعمارية النظيفة — حفظ أمر مع إرسال بريد إلكتروني وإصدار فاتورة — تشكل تحدياً معمارياً. إذا كان كل نشاط في وحدة منفصلة — Order في النطاق، EmailService في Infrastructure، InvoicingService في Infrastructure — فمن يملك المعاملة؟

الحل ليس معاملة قاعدة بيانات موزعة تشمل الثلاثة — هذا يربط النطاق بتفاصيل قاعدة البيانات وينتهك قاعدة التبعية. الحل هو نمط Saga أو Process Manager: كائن تنسيق في طبقة التطبيق ينفذ العمليات بالتسلسل، ويُسجل كل خطوة في Event Store، ويعوض عن الفشل عبر أحداث تعويضية.

مثلاً: <code dir="ltr">PlaceOrderSaga</code> يُنشئ الطلب في النطاق، يرسل حدث <code dir="ltr">OrderCreatedEvent</code>، يستمع <code dir="ltr">EmailOnOrderCreatedHandler</code> و<code dir="ltr">InvoiceOnOrderCreatedHandler</code> إلى الحدث. إذا فشلت الفاتورة، يرسل حدث <code dir="ltr">InvoiceFailedEvent</code> ويستمع له <code dir="ltr">CancelOrderOnInvoiceFailedHandler</code>. لا معاملة موزعة — كل خطوة إما تنجح أو تطلق حدث تعويض. النطاق لا يعرف تفاصيل البريد الإلكتروني أو الفوترة — يعرف فقط حدثاً نطاقياً خالصاً.

---

## النقاء مقابل البراغماتية: متى نكسر قاعدة التبعية

قاعدة التبعية في المعمارية النظيفة ليست قاعدة مطلقة في كل تطبيق عملي. هناك حالات محدودة حيث كسر القاعدة — باعتدال ووعي — ينتج حلاً أفضل من الالتزام الحرفي.

المثال الأكثر شيوعاً: إضافة سمة <code dir="ltr">[JsonConverter]</code> على كائن نطاق لتخصيص التسلسل. تقنياً، هذا يُدخل تبعية على <code dir="ltr">System.Text.Json</code> في النطاق. عملياً، كلفة إنشاء ACL للتسلسل تتجاوز فائدة النقاء. القاعدة العملية: اكسر قاعدة التبعية عندما تكون التبعية مستقرة وعالمية التبني ولا تحتوي منطق أعمال — مكتبات BCL القياسية، أنواع النظام الأساسية، تعريفات السمات الشائعة. حافظ على صرامة القاعدة للتبعيات غير المستقرة — Entity Framework، عملاء HTTP، مكتبات خارجية — التي يتغير سلوكها بين الإصدارات وتربط النطاق بتفاصيل لا يتحكم بها.

معيار القرار: هل ستتغير هذه التبعية خلال عمر النطاق؟ <code dir="ltr">System.Text.Json</code> موجود وستبقي Microsoft توافقها للإصدارات السابقة — كسر القاعدة مقبول. <code dir="ltr">EntityFramework</code> قد يُستبدل بـ Dapper أو Marten — لا تكسر القاعدة.

---

## جدول المقارنة: النظيفة مقابل السداسية مقابل الطبقية

| الخاصية | المعمارية النظيفة | المعمارية السداسية | المعمارية الطبقية |
|---|---|---|---|
| **اتجاه التبعية** | نحو الداخل نحو حلقة النطاق | نحو الداخل عبر المنافذ | نحو الأسفل نحو طبقة البيانات |
| **النطاق يعرف البنية التحتية** | لا | لا | نعم (تعرف الوصول إلى البيانات) |
| **قابلية الاستبدال** | البنية التحتية قابلة للتحويل لكل مكيف | البنية التحتية قابلة للتحويل لكل مكيف | تغييرات البنية التحتية تصعد للأعلى |
| **ملكية الواجهات** | النطاق يُعرّف الواجهات؛ البنية التحتية تنفذ | النواة تُعرّف المنافذ؛ المحوّلات تنفذ | كل طبقة تُعرّف واجهاتها |
| **المنافذ ثنائية الاتجاه** | ضمنية (حالات استخدام واردة، مكيفات صادرة) | صريحة (منافذ واردة + صادرة) | غير مناسبة |
| **قابلية اختبار النطاق** | اختبارات وحدة دون أي بنية تحتية | اختبارات وحدة دون أي بنية تحتية | غالباً تتطلب قاعدة بيانات أو mocks |
| **عدد المشاريع الإضافية** | 4+ مشاريع (Domain, Application, Infrastructure, Presentation) | 3+ مشاريع (Core, Ports, Adapters) | 3 مشاريع (Presentation, Business, Data) |
| **متى تُستخدم** | نطاق معقد، صيانة طويلة، بنية تحتية قد تتغير | مثل النظيفة؛ مفضلة حين تهم وضوح المنافذ الثنائية | CRUD بسيط، ثوابت قليلة، عمر قصير |
| **المخاطر الرئيسية** | التصميم الزائد لنطاق بسيط | التداخل المفرداتي مع النظيفة | تآكل الحدود دون إنفاذ |

---

## الانتقال إلى القسم الرابع

المعمارية النظيفة والمعمارية السداسية تعتمدان على مبدأ أكثر من أي آخر: كل وحدة تتعامل مع اهتمام واحد ولا تتداخل في نطاق وحدة أخرى. الدوائر المركزية وحدود المنافذ والمحوّلات هي تعبيرات بنيوية لهذا المبدأ — لكن الم نفسه يعمل على مستوى أخفض من التجريد، على الحافة بين الوحدات والفئات والمسؤوليات الفردية. يدرس القسم الرابع كيف يعمل فصل الاهتمامات - Separation of Concerns على مستوى الوحدة في .NET، وكيف تفرض الهياكل القائمة على الميزات الفصل بشكل أكثر فعالية من الهياكل القائمة على الطبقات التقنية، وكيف تعيد المعمارية العمودية - Vertical Slice Architecture تنظيم التطبيقات حول العمليات بدلاً من الطبقات التقنية.

# القسم الرابع — فصل الاهتمامات: حدود الوحدات والشرائح العمودية

## الأطروحة الجوهرية

فصل الاهتمامات - Separation of Concerns هو المبدأ الأكثر استشهاداً والأقل إنفاذاً في المعمارية البرمجية. تُشير إليه الفرق في وثائق التصميم وتُسمّي به مجلداتها وتناديه أثناء مراجعات الكود — لكن الآليات البنيوية التي تجعله قابلاً للإنفاذ في وقت الترجمة غائبة عن معظم قواعد كود .NET. النتيجة متوقعة: تُفصَل الاهتمامات بنظافة في أسابيع المشروع الأولى، ثم تتقارب تحت ضغط التسليم إلى شبكة متشابكة حيث يمتد كل تغيير عبر طبقات وحدود ملكية متعددة.

السبب الجذري: فصل الاهتمامات مبدأ وليس آلية. المبدأ يخبرك بما يجب تحقيقه. الآلية تخبرك كيف تُجبر على تحقيقه حين تخلق المواعيد النهائية وتبادل الموظفين والتعقيد المتراكم ضغوطاً تتجاوز الانضباط. بدون آلية، يتحلل فصل الاهتمامات إلى اتفاقية مجلدات يفسرها كل مطور وفق تفضيلاته — والتفضيلات الشخصية تتباين تحت الضغط. قاعدة الكود تدّعي الفصل في ملف README لكنها تمارسه فقط في المناطق التي فرضها مطور عشوائياً.

يؤسس هذا القسم الآليات التي تجعل فصل الاهتمامات قابلاً للإنفاذ بنيوياً في .NET: هياكل مجلدات قائمة على الميزات، والمعمارية العمودية، وتسجيل DI على مستوى الوحدة، وأنماط حوكمة النواة المشتركة. الحجة الجوهرية: فصل الاهتمامات لا يُجبر عبر التوثيق أو الاتفاقات — التي تتآكل تحت ضغط الوقت — بل عبر مراجع المشاريع في وقت الترجمة وتسجيلات تبعيات DI التي لا يمكن تجاوزها دون خطأ بناء.

---

## الإطار المفاهيمي: الطبقات مقابل الميزات

```mermaid id="diagram-04-05"
flowchart TB
    subgraph LAYER ["هيكل قائم على الطبقات — الكود مبعثر حسب الدور التقني"]
        direction TB
        L1["Controllers/"]
        L2["Services/"]
        L3["Repositories/"]
        L4["Models/"]
        L5["Validators/"]
        L1 --- L1a["OrderController"]
        L1 --- L1b["ProductController"]
        L2 --- L2a["OrderService"]
        L2 --- L2b["ProductService"]
        L3 --- L3a["OrderRepository"]
        L3 --- L3b["ProductRepository"]
        L4 --- L4a["Order"]
        L4 --- L4b["Product"]
        L5 --- L5a["OrderValidator"]
        L5 --- L5b["ProductValidator"]
    end

    subgraph FEATURE ["هيكل قائم على الميزات — الكود مُجمّع حسب المفهوم النطاق"]
        direction TB
        F1["Orders/"]
        F2["Products/"]
        F1 --- F1a["OrderController"]
        F1 --- F1b["OrderService"]
        F1 --- F1c["OrderRepository"]
        F1 --- F1d["الكيان + DTOs"]
        F1 --- F1e["OrderValidator"]
        F2 --- F2a["ProductController"]
        F2 --- F2b["ProductService"]
        F2 --- F2c["ProductRepository"]
        F2 --- F2d["الكيان + DTOs"]
    end

    LAYER -.->|"إعادة تنظيم حسب المفهوم"| FEATURE

    style LAYER fill:#3a1a1a,stroke:#ff4a4a,color:#fff
    style FEATURE fill:#1a3a1a,stroke:#4aff4a,color:#fff
```

يُقدّم هذا المخطط نموذجي تنظيم لنفس قاعدة الكود. النموذج الطبقي يُجمّع الكود حسب الدور التقني: كل controller في <code dir="ltr">Controllers/</code>، كل خدمة في <code dir="ltr">Services/</code>، كل مستودع في <code dir="ltr">Repositories/</code>. النموذج القائم على الميزات يُجمّع الكود حسب المفهوم النطاق: كل ما يخص الطلبات في <code dir="ltr">Orders/</code>، كل ما يخص المنتجات في <code dir="ltr">Products/</code>. الفرق البنيوي ليس تزيانياً — يُحدد سرعة اكتشاف المطور للكود المتعلق، ووضوح ربط <code dir="ltr">pull request</code> بميزة واحدة، وسلامة تعديل بدون آثار جانبية غير مقصودة.

للهيكل الطبقي ميزة حقيقية واحدة: الاكتشاف حسب الدور التقني. حين تحتاج كل Controllers، تتصفح مجلد <code dir="ltr">Controllers/</code>. الكلفة: الكود المتعلق مبعثر. <code dir="ltr">OrderController</code> في <code dir="ltr">Controllers/</code>، <code dir="ltr">OrderService</code> في <code dir="ltr">Services/</code>، <code dir="ltr">OrderRepository</code> في <code dir="ltr">Repositories/</code>، الكيان <code dir="ltr">Order</code> في <code dir="ltr">Models/</code>، و<code dir="ltr">OrderValidator</code> في <code dir="ltr">Validators/</code>. لفهم السلوك الكامل لميزة Order، يجب التنقل بين خمسة مجلدات وفحص خمسة ملفات، مع تبديل السياق الذهني بين منطق العرض ومنطق الأعمال ومنطق الوصول إلى البيانات والنموذج النطاقى والتحقق مع كل خطوة تنقل.

الهيكل القائم على الميزات يعكس هذا. كل ما يخص Orders في مجلد <code dir="ltr">Orders/</code> واحد. المطور الذي يعدّل ميزة Order يعمل في مجلد واحد. <code dir="ltr">pull request</code> يعدّل مجلد <code dir="ltr">Orders/</code> هو تغيير لميزة Order بلا لبس. مراجعة الكود تصبح محدودة، وإصلاحات الأخطاء تصبح محصورة، وإعداد المطورين الجدد يصبح مسألة استكشاف مجلد واحد لكل ميزة بدلاً من ربط شظايا مبعثرة في الحل بأكمله.

---

## كود C# بالمقاربتين: الانتشار الطباقي مقابل DI على مستوى الميزة

**المقاربة A — الانتشار الطباقي.** مكونات ميزة Order موزعة عبر خمسة مجلدات. جذر التركيب يجب أن يعرف كل نوع ملموس في كل طبقة.

<div dir="ltr">

```csharp id="code-04-05"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 04
//
// ══════════════════════════════════════════════════════════════════════
// المقاربة A — الانتشار الطباقي (نمط معادي).
// مكونات ميزة Order موزعة عبر Controllers/، Services/،
// Repositories/، و Models/. جذر التركيب يُسجّل كل شيء مركزيًا.
// كل طبقة تعتمد على كل طبقة أخرى عبر أنواع ملموسة.
// ══════════════════════════════════════════════════════════════════════

// ── Controllers/OrderController.cs ───────────────────────────────────
// طبقة العرض تعتمد على خدمة ملموسة — لا واجهة.
public class OrderController : ControllerBase
{
    private readonly OrderService _service;

    public OrderController(OrderService service)
    {
        _service = service;
    }

    [HttpPost("orders")]
    public async Task<IActionResult> PlaceOrder(
        [FromBody] PlaceOrderRequest request)
    {
        var result = await _service.PlaceOrderAsync(request);
        return Ok(result);
    }
}

// ── Services/OrderService.cs ─────────────────────────────────────────
// منطق الأعمال يعتمد على مستودع ملموس — لا واجهة.
public class OrderService
{
    private readonly OrderRepository _repository;
    private readonly AppDbContext _dbContext;

    public OrderService(OrderRepository repository, AppDbContext dbContext)
    {
        _repository = repository;
        _dbContext = dbContext;
    }

    public async Task<OrderResult> PlaceOrderAsync(PlaceOrderRequest request)
    {
        var order = new Order(request.CustomerId, request.Items);
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
        return new OrderResult(order.Id, order.Total);
    }
}

// ── Repositories/OrderRepository.cs ──────────────────────────────────
// الوصول إلى البيانات مقترن بـ EF Core — لا حدود واجهة.
public class OrderRepository
{
    private readonly AppDbContext _dbContext;

    public OrderRepository(AppDbContext dbContext) => _dbContext = dbContext;

    public async Task<Order?> GetByIdAsync(Guid id) =>
        await _dbContext.Orders.FindAsync(id);
}

// ── Models/Order.cs ──────────────────────────────────────────────────
// كيان نطاق ممزج في مجلد Models مشترك بدون ملكية واضحة.
public class Order
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public decimal Total => Items.Sum(i => i.Price * i.Quantity);
}

// ── Program.cs — جذر التركيب المُشكِل ──────────────────────────────
// المضيف يجب أن يُشير لكل نوع ملموس. إضافة ميزة جديدة تتطلب
// تعديل هذا الملف المركزي الذي يعدّله كل مطور آخر أيضاً.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<OrderRepository>();

var app = builder.Build();
```

</div>

المشكلات البنيوية في المقاربة A تتراكم. <code dir="ltr">OrderController</code> يعتمد على <code dir="ltr">OrderService</code> ملموسة — لا واجهة — فيتعذر اختبار المُحكم بدون الخدمة الحقيقية. <code dir="ltr">OrderService</code> تعتمد على <code dir="ltr">OrderRepository</code> ملموسة و<code dir="ltr">AppDbContext</code> ملموسة — فيتعذر اختبار الخدمة بدون قاعدة البيانات. جذر التركيب يُسجّل كل نوع ملموس مركزيًا — فيصبح إضافة ميزة جديدة تعديلاً في ملف مركزي يعدّله كل مطور آخر. الكود المتعلق بميزة Order موزع عبر أربعة مجلدات، فيتطلب فهم السلوك الكامل للميزة تنقل الحل بأكمله.

**المقاربة B — DI على مستوى الميزة.** كل وحدة ميزة تملك تسجيلات خدماتها. جذر التركيب يُنسّق؛ الوحدات تُصرّح.

<div dir="ltr">

```csharp id="code-04-06"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 04
//
// ══════════════════════════════════════════════════════════════════════
// المقاربة B — هيكل قائم على الميزات مع DI على مستوى الوحدة.
// مكونات ميزة Order تعيش في Orders/. الوحدة تُسجّل خدماتها بنفسها.
// المضيف يستدعي AddOrdersModule() ويثق بأن الوحدة تُسجّل تبعياتها.
// ══════════════════════════════════════════════════════════════════════

// ── Orders/OrderController.cs ────────────────────────────────────────
// طبقة العرض تعتمد على واجهة وسيط — لا خدمة ملموسة.
public class OrderController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrderController(IMediator mediator) => _mediator = mediator;

    [HttpPost("orders")]
    public async Task<IActionResult> PlaceOrder(
        [FromBody] PlaceOrderRequest request)
    {
        var result = await _mediator.Send(request);
        return Ok(result);
    }
}

// ── Orders/PlaceOrder/PlaceOrderHandler.cs ───────────────────────────
// المعالج يعتمد فقط على تجريدات النطاق.
public class PlaceOrderHandler
    : IRequestHandler<PlaceOrderRequest, OrderResult>
{
    private readonly IOrderRepository _repository;
    private readonly IEventPublisher _events;

    public PlaceOrderHandler(
        IOrderRepository repository, IEventPublisher events)
    {
        _repository = repository;
        _events = events;
    }

    public async Task<OrderResult> Handle(
        PlaceOrderRequest request, CancellationToken ct)
    {
        var order = new Order(request.CustomerId, request.Items);
        await _repository.AddAsync(order, ct);
        await _events.PublishAsync(
            new OrderPlacedEvent(order.Id), ct);
        return new OrderResult(order.Id, order.Total);
    }
}

// ── Orders/OrdersModuleExtensions.cs ─────────────────────────────────
// الوحدة تملك تسجيلات DI بالكامل.
public static class OrdersModuleExtensions
{
    public static IServiceCollection AddOrdersModule(
        this IServiceCollection services)
    {
        services.AddScoped<IRequestHandler<PlaceOrderRequest, OrderResult>,
            PlaceOrderHandler>();
        services.AddScoped<IRequestHandler<CancelOrderRequest, bool>,
            CancelOrderHandler>();
        services.AddScoped<IRequestHandler<GetOrderByIdRequest, OrderDto>,
            GetOrderByIdHandler>();
        services.AddScoped<IRequestHandler<SearchOrdersRequest, PagedResult<OrderDto>>,
            SearchOrdersHandler>();
        services.AddScoped<IOrderRepository, EfCoreOrderRepository>();
        services.AddScoped<IEventPublisher, InMemoryEventPublisher>();
        services.AddScoped<IValidator<PlaceOrderRequest>,
            PlaceOrderRequestValidator>();
        return services;
    }
}

// ── Products/ProductsModuleExtensions.cs ─────────────────────────────
// وحدة ثانية، مستقلة تماماً.
public static class ProductsModuleExtensions
{
    public static IServiceCollection AddProductsModule(
        this IServiceCollection services)
    {
        services.AddScoped<IRequestHandler<GetProductRequest, ProductDto>,
            GetProductHandler>();
        services.AddScoped<IRequestHandler<UpdateStockRequest, bool>,
            UpdateStockHandler>();
        services.AddScoped<IProductRepository, EfCoreProductRepository>();
        return services;
    }
}

// ── Program.cs — جذر التركيب النظيف ────────────────────────────────
// المضيف لا يُشير لأي نوع ملموس. كل وحدة تُغلّف تبعياتها.
// إضافة ميزة جديدة تعني إضافة سطر واحد هنا فقط.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOrdersModule();
builder.Services.AddProductsModule();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();
```

</div>

التحسن البنيوي في المقاربة B دقيق. <code dir="ltr">OrderController</code> تعتمد على <code dir="ltr">IMediator</code> — تجريد واحد — لا على أي خدمة ملموسة. <code dir="ltr">PlaceOrderHandler</code> تعتمد على <code dir="ltr">IOrderRepository</code> و<code dir="ltr">IEventPublisher</code> — واجهات نطاقية — لا على EF Core أو أي نوع بنية تحتية. <code dir="ltr">OrdersModuleExtensions</code> تُسجّل كل خدمة تحتاجها وحدة Orders، والمضيف يستدعي <code dir="ltr">AddOrdersModule()</code> دون معرفة الأنواع الملموسة التي تقدمها الوحدة. إضافة وحدة ميزة جديدة تعني إنشاء طريقة امتداد جديدة وإضافة سطر واحد إلى <code dir="ltr">Program.cs</code>. ملف المضيف لا يتضخم تناسبياً مع قاعدة الكود.

---

## الدلالات التشغيلية

الانتقال من الانتشار الطباقي إلى DI على مستوى الميزة له أربع نتائج تشغيلية تتراكم مع الوقت.

**الشرائح العمودية.** كل حالة استخدام داخل ميزة تصبح شريحة مستقلة عبر حزمة التطبيق: معالجها الخاص، و DTOs الخاصة، وقواعد التحقق الخاصة، ومنطق التعيين الخاص. لا تتشارك الشرائح الكود إلا عبر طبقة النطاق. هذا العزل يعني أن تغيير <code dir="ltr">PlaceOrder</code> لا يمكن أن يُثّر على <code dir="ltr">SearchOrders</code> عن غير قصد — لا يتشاركان كوداً ولا خط أنابيب ولا قواعد تحقق. مسار التشخيص من اختبار فاشل إلى السبب الجذرى يكون قصيراً قدر الإمكان، وهذا ميزة تشغيلية كبيرة في قواعد الكود الكبيرة التي تحوي مئات الاختبارات.

**سلسلة أنابيب MediatR.** الاهتمامات المستعرضة — التحقق والسجلات ومراقبة الأداء وإدارة المعاملات — تُنفّذ كسلسلة أنابيب (Pipeline Behaviors) تلف كل استدعاء معالج دون اقتران المعالج بتلك الاهتمامات. <code dir="ltr">PlaceOrderHandler</code> لا يحتوي إلا منطق الأعمال؛ التحقق والسجلات وتسجيل المقاييس يُتولّاها تنفيذات <code dir="ltr">IPipelineBehavior<TRequest, TResponse></code> المسجلة في إعدادات DI للوحدة. إضافة سلسلة تدقيق جديدة تتطلب تسجيل فئة واحدة؛ تغيير استراتيجية التحقق يتطلب تعديل سلسلة واحدة. الاهتمامات المستعرضة تتطور باستقلالية عن منطق الأعمال.

**DI على مستوى الوحدة.** كل وحدة تملك تسجيلات خدماتها. المضيف يُنسّق؛ الوحدات تُصرّح. هذا التغليف يمنع التبعيات المخفية بين الوحدات: وحدة Orders لا تستطيع حل خدمة مسجلة بواسطة وحدة Products عبر الحاوية. التواصل بين الوحدات يجب أن يمر عبر تجريدات نطاق مشتركة — أحداث نطاق، واجهات مشتركة، أو ناقل رسائل. هذا القيود يمنع إنشاء تبعيات تقوّى الفصل الذي يُصمّم الهيكل القائم على الميزات لتحقيقه.

**ملكية الواجهات.** المستهلك يُعرّف الواجهة؛ المزود يُنفّذها. وحدة Orders تُعرّف <code dir="ltr">IOrderRepository</code>؛ طبقة البنية التحتية تُنفّذ <code dir="ltr">EfCoreOrderRepository</code>. هذا يمنع النمط المعادي الشائع حيث يتراكم مشروع "Contracts" مشترك بعشرات الواجهات، معظمها لمستهلك واحد فقط. كل واجهة تعكس الاحتياجات الفعلية لمستهلكها لا الاحتياحات المفترضة لكل المستهلكين المتوقعين — مبدأ فصل الواجهات - Interface Segregation Principle مُطبّق على مستوى الوحدة.

---

## جدول المقارنة

| الخاصية | الهيكل الطبقي | الهيكل القائم على الميزات | الشرائح العمودية |
|---|---|---|---|
| **تنظيم الكود** | حسب الدور التقني (Controllers/, Services/) | حسب المفهوم النطاق (Orders/, Products/) | حسب العملية (PlaceOrder, SearchOrders) |
| **تموضع الميزة** | موزع عبر 4–5 مجلدات | مُركّز في مجلد واحد | مُركّز في معالج واحد + أنواع مساعدة |
| **اقتران ما بين الميزات** | عالٍ (خدمات مشتركة، DbContext مشترك) | منخفض (واجهات نطاق مشتركة فقط) | الحد الأدنى (طبقة نطاق مشتركة فقط) |
| **عزل الاختبارات** | منخفض (الاختبارات تعتمد على بنية تحتية مشتركة) | متوسط (إعداد اختبار على مستوى الوحدة) | عالٍ (كل شريحة لها فئة اختبار مستقلة) |
| **تركيب DI** | مركزي — المضيف يُسجّل كل نوع ملموس | موزّع — كل وحدة تُسجّل خدماتها | موزّع — كل شريحة تُسجّل خدماتها |
| **تكرار الكود** | الحد الأدنى (خدمات مشتركة) | منخفض (تجريدات نطاق مشتركة) | مقصود (كل شريحة تملك منطق استعلامها) |
| **الاهتمامات المستعرضة** | في المعالجات (ممزوجة بمنطق الأعمال) | سلاسل أنابيب أو مُزخرفات | سلاسل أنابيب (MediatR) |
| **وضوح التأهيل** | واضح حسب الدور التقني | واضح حسب المفهوم النطاق | واضح حسب العملية |
| **تكرار تعارضات الدمج** | عالٍ (Program.cs، خدمات مشتركة) | منخفض (حدود الوحدات) | الحد الأدنى (عزل العملية الكامل) |
| **الأنسب لـ** | تطبيقات CRUD بسيطة | أنظمة متوسطة-كبيرة غنية بالنطاق | أنظمة باختلافات جوهرية في خصائص العمليات |

الجدول لا يُوصي بنهج واحد. الهيكل المناسب يعتمد على تعقيد النظام وحجم الفريق ومدى تباين العمليات. معظم تطبيقات .NET الإنتاجية التي تجاوزت CRUD البسيط تستخدم نهجاً هجيناً: طبقات أفقية على المستوى الأعلى (عرض ← تطبيق ← نطاق ← بنية تحتية)، وتنظيم قائمة على الميزات داخل طبقة التطبيق، وشرائح عمودية داخل كل ميزة للعمليات التي لها متطلبات أداء أو تخزين مؤقت أو اتساق مختلفة جوهرياً.

---

## متى نقسم عمودياً مقابل أفقياً

القرار ليس ثنائياً. الإرشاد العملي: إذا كانت العمليات داخل ميزة لها متطلبات أداء مختلفة جوهرياً أو استراتيجيات تخزين مؤقت مختلفة أو متطلبات اتساق مختلفة، قس عمودياً — كل عملية كشريحة مستقلة. إذا كانت العمليات تتشارك خصائص خط الأنابيب نفسه وتختلف فقط في منطق الأعمال، قس أفقياً — خط أنابيب مشترك، معالجات مختلفة.

الدليل العملي: إذا شاركت عمليتان أربعة ملفات أو أكثر، التنظيم الأفقي أكثر فعالية. إذا شاركتا ملفاً واحداً فقط — النطاق المشترك — التنظيم العمودي أكثر فعالية.

معظم التطبيقات تستفيد من نهج هجين: طبقات أفقية على المستوى الأعلى (هيكل يرسم المعمارية)، وتنظيم حسب الميزات على مستوى الحالة الاستخدامية ( مجلدات الميزات ترسم النطاق). المطور الجديد يتنقل في قاعدة الكود على أي مستوى تجريد دون حاجة لفهم التعقيد الكامل للنظام مسبقاً.

فصل الاهتمامات يعمل على ثلاثة مستويات شَجَرية: فصل الطبقات (عرض عن تطبيق عن نطاق عن بنية تحتية)، وفصل الميزات (Orders عن Products عن Customers)، وفصل العمليات (PlaceOrder عن SearchOrders عن CancelOrder). كل مستوى يبني على الذي فوقه. فصل الميزات الفعال يتطلب فصل الطبقات الفعال أولاً — الميزات التي تمتد عبر طبقات بدون حدود واضحة تتشابك. فصل العمليات الفعال يتطلب فصل الميزات الفعال أولاً — العمليات داخل ميزة لا تتشاركان حدوداً مشتركة تتكرر وتختلف. الانضباط المطلوب في كل مستوى يزداد مع العمق، لكن تعودته تزداد أيضاً: فصل العمليات يُنتج الكود الأكثر اختباراً والأكثر صيانة والأكثر عزلاً في النظام.

---

## مجلدات الميزات كحدود تغليف

في المعمارية القائمة على الميزات المُنظّمة، مجلد الميزة هو حدود تغليف — ليس مجرد راحة تنظيمية. الملفات داخل المجلف هي تنفيذ الميزة. الواجهات التي تُظهرها الميزة (أنواع طلب واستجابة المعالج، واجهات الخدمة العامة) هي واجهتها العامة. تنفيذات المعالج والمدققات والمعايرة هي تنفيذها الخاص.

الميزات لا يجب أن تُشير لأنواع داخلية لبعضها. إذا كانت ميزة Orders تحتاج معلومات عن المنتج، تعتمد على واجهة في طبقة النطاق (<code dir="ltr">IProductRepository</code>) أو عقد مشترك (<code dir="ltr">ProductDto</code>)، لا على <code dir="ltr">ProductHandler</code> أو <code dir="ltr">ProductService</code> مباشرة. التبعيات بين الميزات عبر أنواع داخلية تخلق اقتراناً مخفياً يُبطل العزل الذي يوفره الهيكل القائم على الميزات.

آلية الإنفاذ تعتمد على الحجم. إذا كانت كل ميزة مشروعًا منفصلاً، رسم مراجع المشاريع يُرمّز التبعيات المسموح بها في وقت الترجمة. إذا كانت الميزات مجلدات داخل مشروع واحد، التغليف يُنفّذ عبر الاتفاقية ومراجعة الكود — إنفاذ أضعف يعتمد على انضباط الفريق. للفرق الكبيرة أو قواعد الكود طويلة العمر، إنفاذ مبني على المشاريع أكثر موثوقية بشكل ملحوظ لأنه لا يعتمد على يقظة البشر تحت ضغط المواعيد النهائية.

---

## حوكمة النواة المشتركة عبر الوحدات

النواة المشتركة - Shared Kernel — مشروع النطاق الذي يحتوي الكيانات وكائنات القيمة وأحداث النطاق والواجهات المشتركة — هو المكون الأكثر حساسية معمارياً في النظام القائم على الميزات. كل وحدة تعتمد عليه. التغييرات على الأنواع المشتركة تنتقل لكل مستهلك. بدون حوكمة، تتحول النواة المشتركة إلى نقطة تكامل ينهار فيها فصل الاهتمامات: تُضيف الوحدات أنواعاً للنواة لتجنب تعريف واجهات مناسبة، وتكبر النواة لتضمّن أنواعاً يستخدمها وحدة واحدة فقط، وتتآكل الحدود البنيوية التي تفصل الوحدات إلى مساحة أسماء مشتركة بالفعل.

قواعد الحوكمة العملية: النواة المشتركة تحتوي فقط أنواعاً يستخدمها وحدتان على الأقل. النوع الذي تستخدمه وحدة واحدة ينتمي لتلك الوحدة. تعريفات الواجهات تنتمي لوحدة المستهلك لا النواة المشتركة، إلا إذا كانت الواجهة مستخدمة عبر وحدات متعددة. أحداث النطاق المُنشرة عبر حدود الوحدات تنتمي للنواة المشتركة. أحداث النطاق التي تستهلكها وحدة واحدة تنتمي للوحدة الناشرة. هذه القواعد تُنفّذ عبر مراجعة الكود واختبارات المعمارية (قواعد NetArchTest التي تتحقق من رسم التبعيات عند البناء).

---

## النمط الأحادي المعياري

الهيكل القائم على الميزات مع DI على مستوى الوحدة وحوكمة النواة المشتركة يُنتج النمط الأحادي المعياري - Modular Monolith: وحدة نشر واحدة مُكوّنة من وحدات مستقلة داخلياً. لكل وحدة تسجيلاتها الهيكلية وبنيتها الداخلية وحدود تغليفها. تتواصل الوحدات عبر أحداث نطاق أو واجهات مشتركة — لا عبر أنواع داخلية أبداً.

النمط الأحادي المعياري ليس مقايضة بين المونوليت والخدمات المصغرة. هو نمط معماري مميز يوفر بساطة النشر الفردي (عملية واحدة، قاعدة بيانات واحدة، خط CI/CD واحد) مع الاستقلالية البنيوية للخدمات المصغرة (ملكية على مستوى الوحدة، تطوير معزول، تنفيذات قابلة للاستبدال). حين تحتاج وحدة إلى استخراجها إلى خدمة مستقلة لاحقاً، حدود الوحدة موجودة بالفعل — الاستخراج قرار نشر لا إعادة هيكلة.

الخصائص البنيوية التي تجعل هذا النمط فعالاً: كل وحدة يمكن تطويرها واختبارها ومراجعتها باستقلالية. تطبيق المضيف يُكوّن الوحدات عبر طرق امتداد عامتها. النواة المشتركة تُ enforcing سطح العقد بين الوحدات. سلاسل الأنابيب تُطبّق الاهتمامات المستعرضة بانتظام دون اقتران المعالجات بالبنية التحتية. النتيجة نظام يتضخم تنظيمياً (ملكية الفريق لكل وحدة) دون العبء التشغيلي للأنظمة الموزعة (زمن انتقال الشبكة، الاتساق غير الفوري، اكتشاف الخدمات).

---

## قاعدة ملكية الواجهات

في المعمارية القائمة على الميزات، ملكية الواجهات تتبع قاعدة واضحة: المستهلك يحدد الواجهة؛ المزود يُنفّذها. وحدة Orders تُحدد <code dir="ltr">IOrderRepository</code>؛ طبقة البنية التحتية تُنفّذ <code dir="ltr">EfCoreOrderRepository</code>.

هذا يمنع النمط المعادي الشائع حيث يتراكم مشروع "Contracts" مشترك بعشرات الواجهات، معظمها لمستهلك واحد فقط. عندما تكون الواجهات مجاورة لمستهلكيها، تعكس كل واجهة الاحتياجات الفعلية للكود الذي يستخدمها. هذا يقلص عدد الواجهات ويجعل كل منها أصغر وأكثر تركيزاً.

القاعدة التكميلية: المزود يُنفّذ الواجهة التي يُحددها المستهلك. وحدة Orders تملك التصميم الكامل للواجهة — العمليات، المعاملات، أنواع الإرجاع — والبنية التحتية تملك التنفيذ فقط. إذا تغيرت احتياجات المستهلك، تتغير الواجهة أولاً، ثم يتكيف المزود. هذا عكس التبعية على مستوى الوحدة.

التأثير على جودة الاختبارات جوهري. عندما تُحدد Orders واجهة <code dir="ltr">IOrderRepository</code> بثلاث عمليات فقط (<code dir="ltr">GetByIdAsync</code>، <code dir="ltr">AddAsync</code>، <code dir="ltr">GetByCustomerIdAsync</code>) بدلاً من واجهة عامة بعشرين، اختبارات الوحدة تركز على العمليات الثلاث ذات الصلة. لا حاجة لتهيئة بيانات اختبار لعمليات غير مستخدمة.

---

## التعاقد والتطور في الأنظمة المعيارية

عندما تتواصل الوحدات عبر واجهات وأحداث نطاق، يصبح إدارة التعاقد - Contract Management تحدياً منفصلاً. إصدار جديد من وحدة Orders قد يغير تعريف حدث <code dir="ltr">OrderPlacedEvent</code>، مما يكسر مستهلكي الحدث في وحدات أخرى — Shipping، Invoicing، Analytics.

استراتيجية التطور: استخدم الإصدار الدلالي للأحداث — <code dir="ltr">OrderPlacedEventV1</code> للأحداث القديمة، <code dir="ltr">OrderPlacedEventV2</code> للجديدة — وانشر كليهما خلال فترة الانتقال. المستهلكون يختارون الإصدار الذي يعالجونه. بعد أن ينتقل كل المستهلكين، يُحذف الإصدار القديم في إصدار رئيسي لاحق. التوثيق الصريح لشكل الحدث — حقول مطلوبة، اختيارية، وأنواعها — يمنع افتراضات ضمنية تسبب أخطاء تكامل صامتة.

هذا النهج معتمد من أنظمة الرسائل المؤسساتية وينتقل بسلاسة إلى نمط الخدمات المصغرة عندما تتحول الوحدة إلى خدمة مستقلة — لأن التعاقد هو نفسه، وآلية النشر فقط هي التي تتغير.

---

## قاعدة البيانات المشتركة مقابل قاعدة بيانات لكل وحدة

في النمط الأحادي المعياري، يطرح سؤال حاسم: هل تتشارك الوحدات قاعدة بيانات واحدة أم لكل وحدة قاعدة بيانات مستقلة؟ الخيار الأول — قاعدة بيانات مشتركة — أبسط في النشر والإدارة والتكامل، لكنه يخلق اقتراناً ضمنياً بين الوحدات عبر المخطط التوحيدي - Schema Coupling: تغيير جدول Orders قد يكسر استعلامات في وحدة Shipping.

الخيار الثاني — قاعدة بيانات لكل وحدة — يحقق عزلاً كاملاً لكنه يتطلب تكاملاً عبر أحداث النطاق أو استدعاءات API داخلية، مما يضيف تعقيداً. القاعدة العملية للمشاريع الجديدة: ابدأ بقاعدة بيانات واحدة مع عزل على مستوى المخطط — لكل وحدة Schema خاصها داخل قاعدة البيانات نفسها — ومعاملة عبر الحدود عبر Saga بدلاً من المعاملات الموزعة. هذا يبقي عمليات النشر بسيطة مع الحفاظ على الحدود المعمارية واضحة. عند بلوغ حد الأداء أو حد تنظيم الفريق، يمكن ترقية أي وحدة إلى قاعدة بيانات مستقلة دون إعادة هيكلة معمارية — لأن حدود الوحدة كانت محصنة منذ البداية.

---

## الانتقال إلى القسم الخامس

آليات فصل الاهتمامات في هذا القسم — الهياكل القائمة على الميزات، الشرائح العمودية، DI على مستوى الوحدة — تُنشئ حدوداً قابلة للإنفاذ والتحقق بين الميزات. لكن تسجيلات DI التي تدعم هذه الحدود هي نفسها مصدر تعقيد عند التوسع. حين يمتلك النظام عشرات الوحدات، كل منها يُسجّل مئات الخدمات، يصبح تكوين DI مشكلة صيانة كبيرة تتطلب استراتيجيتها التنظيمية الخاصة. يعالج القسم الخامس هذا مباشرة عبر أنماط حقن التبعيات المتقدمة في .NET: سلاسل المُزخرف للاهتمامات المستعرضة، الأنواع المفتوحة للتسجيل العام، والخدمات المعتمدة على المفاتيح للتنفيذات المسماة، والعلاقة بين قرارات تصميم حاوية DI والقابلية اختبار على مستوى المؤسسات.

# القسم الخامس — حقن التبعيات على نطاق واسع — حين يصبح الحقل هو الهيكل المعماري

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

# القسم السادس — الحدود المعمارية — حيث تُلزَم القواعد وحيث تنثني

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
