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

</div>
