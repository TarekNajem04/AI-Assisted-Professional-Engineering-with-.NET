# Section 01 — Strategic Design Fundamentals

## The Undifferentiated Codebase Problem

A .NET team receives a contract to build an order management system. Six months later, the solution contains three projects: a Web API, a class library, and a test project. The class library holds 200,000 lines of code. Invoice calculation logic sits next to shipping rate tables. Authentication policies share a namespace with inventory reservation rules. A change to the tax calculation requires recompiling the payment module. The team spends more time understanding which code affects which than actually writing new features.

This is not a hypothetical failure. It is the default outcome when teams treat the entire business domain as a single, undifferentiated codebase. The system compiles. The tests pass. The architecture is technically present — there are layers, there is dependency injection, there are interfaces — but the layers have no semantic content. The interfaces group code by technical function rather than by business purpose. The result is a system that is structurally correct but semantically incoherent, where the cost of every change scales with the total size of the codebase rather than with the size of the affected subdomain.

The problem is not that the team lacks architectural skill. The problem is that the team never asked the foundational question that must precede all architecture: *which parts of this domain are important, and which parts are not?*

The symptoms of this failure are recognisable across enterprise .NET codebases. Dependency injection containers register hundreds of services with no visible grouping by domain importance. Integration tests exercise every module with the same depth, regardless of whether the module implements a competitive algorithm or a commodity logging utility. Code review guidelines apply the same standards to infrastructure plumbing and to core business rules. The absence of differentiation at the classification level propagates through every engineering decision, and the result is a system where engineering effort is distributed uniformly across areas of wildly unequal business value.

Consider a concrete .NET example: a fintech platform houses its credit scoring algorithm — the single piece of logic that directly determines loan eligibility and revenue — in the same project as its SMTP email delivery helper. Both classes live under `Core/Services`. Both are registered in the same `IServiceCollection` via `services.AddScoped<ISomething, SomethingImpl>()`. Both receive the same code review scrutiny, the same test coverage targets, and the same deployment cadence. When a regulatory change requires the credit scoring logic to be audited and versioned independently, the team discovers that the scoring algorithm is entangled with generic infrastructure through shared base classes and static helper references. Untangling them requires weeks of refactoring that could have been avoided had the original classification distinguished core from generic at the project level.

This uniformity also distorts AI-assisted development. When an AI assistant is asked to generate a new business feature, it scans the codebase for conventions. If every module follows the same flat structure with identical naming patterns and dependency depth, the AI has no signal about which area requires careful invariant enforcement and which area needs a thin wrapper around a third-party library. The result is generated code that applies enterprise-grade patterns to commodity capabilities and lightweight patterns to critical business logic — the exact inverse of correct architectural investment.

---

## Why Domains Are Not Uniform

A business domain is not a homogeneous space where every piece of logic carries equal weight. An e-commerce platform has core competitive algorithms for pricing and recommendation that directly differentiate it from competitors. It also has shipping calculation logic that must exist but does not create competitive advantage. And it has email sending infrastructure that is functionally identical to what every other platform uses.

These three categories — core, supporting, and generic — represent fundamentally different engineering investments. The pricing algorithm deserves the best engineers, the most rigorous testing, and the most careful architectural treatment. Shipping calculation deserves competent engineering but not architectural innovation. Email sending deserves a proven library and minimal custom code.

The discipline of classifying domain areas into these categories is called *strategic design*. It is the highest-level architectural decision a team makes, and it must precede every other design decision because it determines where engineering effort should be concentrated and where it should be conserved.

The classification is not arbitrary. It follows from a precise question: *does this subdomain directly generate revenue or competitive advantage for the organisation?* If the answer is unambiguously yes, the subdomain is core. If the answer is no but the subdomain is required for the business to function, it is supporting. If the answer is no and the problem has a well-established industry solution, it is generic.

Most .NET teams skip this classification entirely. They allocate engineers to features based on sprint capacity rather than domain importance. The email notification feature gets the same architectural treatment as the pricing engine. The result is predictable: the core domain is under- engineered while the generic domain is over-engineered, and the system's competitive advantage is buried inside infrastructure that could have been a NuGet package.

```mermaid id="diagram-05-01"
graph TD
    subgraph CORE ["Core Domain"]
        C1["Pricing Algorithm"]
        C2["Recommendation Engine"]
        C3["Order Optimization"]
    end

    subgraph SUPPORT ["Supporting Domain"]
        S1["Shipping Calculation"]
        S2["Inventory Management"]
        S3["Reporting"]
    end

    subgraph GENERIC ["Generic Domain"]
        G1["Email Sending"]
        G2["Authentication"]
        G3["File Storage"]
    end

    CORE -->|"competitive advantage"| TEAM1["Best engineers\nHighest testing rigor\nCareful architecture"]
    SUPPORT -->|"necessary but not differentiating"| TEAM2["Competent engineering\nProven patterns\nStandard testing"]
    GENERIC -->|"buy or reuse"| TEAM3["Third-party libraries\nMinimal custom code\nStandard integration"]

    style CORE fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style SUPPORT fill:#2a2a1a,stroke:#ffff4a,color:#fff
    style GENERIC fill:#3a1a1a,stroke:#ff4a4a,color:#fff
```

The diagram above captures the strategic allocation problem. The same engineering team cannot apply the same level of investment to every part of the system. Strategic design provides the principled basis for deciding where to invest heavily and where to invest minimally.

---

## Subdomains and Their Engineering Implications

Each category of subdomain has distinct engineering characteristics that affect technology choices, team structure, and architectural patterns.

**Core subdomains** are the source of competitive advantage. They contain the business logic that differentiates the organisation from its competitors. For a financial services company, this might be risk assessment algorithms. For an e-commerce platform, it might be pricing optimisation. Core subdomains change frequently because the organisation continuously refines its competitive edge. They require domain experts working closely with engineers. The architecture must support rapid iteration without sacrificing correctness — which in .NET typically means Clean Architecture with explicit domain models, comprehensive unit testing, and strict separation from infrastructure concerns.

**Supporting subdomains** are necessary for the business to function but do not create differentiation. An order management system needs shipping calculation, but the shipping algorithm is dictated by carrier APIs rather than by internal innovation. Supporting subdomains change less frequently than core subdomains. They require competent engineering but not architectural innovation. In .NET, these areas benefit from straightforward implementation patterns — service classes with clear interfaces, integration tests against real carrier APIs, and standard dependency injection without elaborate abstraction layers.

**Generic subdomains** are problems that have already been solved by the industry. Authentication, email sending, file storage, logging — these are commodity capabilities where the engineering investment should be minimal. In .NET, generic subdomains are typically implemented by integrating established libraries: IdentityServer for authentication, Azure Communication Services for email, Azure Blob Storage for file storage. Writing custom implementations of generic capabilities is one of the most common architectural mistakes in enterprise .NET development. The pattern is recognisable: a team builds a custom authentication system because "our requirements are special," discovers that the special requirements were actually standard OAuth flows, and now maintains 15,000 lines of code that a library would have handled with zero maintenance.

The engineering implication is direct: the same codebase contains three fundamentally different types of code, and treating them identically produces a system where core logic is under-protected and generic logic is over-invested. The architectural patterns, testing strategies, and team structures must reflect these differences — not because the team prefers complexity, but because the business domain demands it.

In a .NET solution, these distinctions manifest at the project level. A `Domain.Pricing.Core` project carries full domain models, value objects, and invariant rules with one hundred percent unit test coverage and mutation testing. A `Domain.Shipping` project uses straightforward service classes with integration tests against carrier APIs. An `Infrastructure.Email` project wraps a third-party library with thin adapters and minimal custom code. The solution structure itself encodes the strategic classification, making it visible to every engineer and every AI assistant that navigates the codebase.

The consequences extend to error handling. Core subdomains require domain-specific exception types that carry semantic meaning — `PricingRuleViolationException` communicates a business constraint violation, while `ArgumentException` does not. Supporting subdomains typically use standard exception types with descriptive messages. Generic subdomains let the third-party library's exceptions propagate directly. These are not stylistic preferences; they are engineering decisions that determine how quickly a production incident can be diagnosed and resolved.

---

## The Dependency Direction Problem

Strategic design is not merely a classification exercise. It has direct architectural consequences, and the most important of these is the dependency direction.

Core subdomains must never depend on supporting or generic subdomains. The pricing algorithm must not reference the email sending library. The recommendation engine must not import the shipping calculation module. Dependencies flow inward: supporting subdomains may depend on core abstractions (via interfaces), and generic subdomains provide services that all other layers consume. But the core domain remains independent.

This is not a convention. It is an architectural invariant enforced by project references in the .NET solution. When a core domain project references a supporting domain project, the dependency has been inverted at the wrong level, and the system's ability to evolve its core logic independently is compromised.

```csharp id="code-05-01"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 01
// book/chapters/chapter-05/sections/section-01.en.md
//
// A .NET solution structure where project references enforce strategic
// design: the core domain never references supporting or generic projects.

// Project: Domain.Pricing (Core)
// References: NOTHING — this is the innermost layer
namespace Domain.Pricing;

public sealed class PricingEngine
{
    public Money CalculatePrice(OrderRequest request, CustomerProfile profile)
    {
        // Core domain logic — no infrastructure dependencies
        // This code must be independently testable and deployable
        var basePrice = request.Product.BasePrice;
        var discount = profile.CalculateDiscount(request.Quantity);
        var tax = TaxCalculator.Calculate(basePrice - discount, request.Region);
        return basePrice - discount + tax;
    }
}

// Project: Domain.Shipping (Supporting)
// References: Domain.Pricing (may use core abstractions)
namespace Domain.Shipping;

public sealed class ShippingCalculator
{
    private readonly ICarrierService _carrierService;

    public ShippingCalculator(ICarrierService carrierService)
    {
        _carrierService = carrierService;
    }

    public ShippingCost Calculate(Order order, Address destination)
    {
        // Supporting domain — depends on carrier infrastructure
        // but does NOT depend on pricing logic
        return _carrierService.GetRate(order.Weight, destination);
    }
}

// Project: Infrastructure.Email (Generic)
// References: Domain abstractions only via interfaces
namespace Infrastructure.Email;

public sealed class EmailSender : IEmailSender
{
    private readonly IMessageBroker _broker;

    public EmailSender(IMessageBroker broker) => _broker = broker;

    public async Task SendAsync(EmailMessage message)
    {
        // Generic domain — standard integration, no business logic
        await _broker.PublishAsync(message);
    }
}

// Project: Api (Composition Root)
// References: All projects — wires dependencies correctly
// Core ← Supporting → Generic
// No cross-references between Supporting and Generic
```

The project structure above enforces strategic design at compile time. The core domain project has zero project references to infrastructure. The supporting domain references core abstractions but not infrastructure. The generic domain provides services consumed by all layers. If an engineer accidentally adds a reference from core to infrastructure, the build fails.

---

## Strategic Design as an Ongoing Discipline

Strategic design is not a one-time exercise completed during project inception and filed in a wiki. Business domains evolve. A supporting subdomain today may become a core subdomain tomorrow if the organisation decides to differentiate on that capability. A core subdomain may become generic if the industry standardises a solution.

The engineering consequence is that the classification must be periodically revisited. When a supporting subdomain begins receiving frequent changes and domain expert attention, the team should evaluate whether it has migrated to core status — and if so, whether its architectural treatment should be elevated. When a core subdomain stabilises and the organisation stops differentiating on it, the team should evaluate whether it can be demoted to supporting status and simplified.

This reclassification is an architectural decision with real consequences. Promoting a subdomain to core status means allocating better engineers, increasing test coverage, and potentially restructuring the code to use Clean Architecture patterns. Demoting a subdomain means simplifying the code, reducing abstraction layers, and potentially replacing custom code with a standard library.

The practical indicator that reclassification is needed is change frequency combined with domain expert involvement. When a supporting subdomain starts receiving weekly changes instead of monthly changes, and when those changes are driven by business strategy rather than technical maintenance, the subdomain has likely migrated to core status. The engineering response should follow — not lag — that migration.

In .NET specifically, reclassification often manifests as project structural changes. A supporting domain project that has grown to encapsulate core business rules should be split: the core rules move to a dedicated core domain project with Clean Architecture constraints, while the remaining supporting logic stays in the original project with simpler architectural patterns.

The metrics that signal reclassification are concrete. When a supporting subdomain's test suite grows beyond what its architectural pattern justifies — when integration tests for shipping calculation start requiring mocking frameworks and scenario matrices that rival the core pricing engine's test suite — the classification is stale. When a core subdomain's change frequency drops below that of a supporting subdomain, the investment is misallocated. These metrics should be tracked not as performance indicators but as architectural health indicators, reviewed during sprint retrospectives or quarterly architecture reviews.

Reclassification also affects team composition. A subdomain promoted to core status requires engineers with deep domain expertise, not merely proficiency in C# and ASP.NET Core. A subdomain demoted to supporting or generic status may no longer require a dedicated engineer — it can be maintained by the team as a whole with occasional AI assistance. This resource reallocation is one of the most significant business outcomes of strategic design: it directs human talent toward the problems that create competitive advantage and away from problems that have standard solutions.

The teams that do this well treat strategic design as a living document that is reviewed during architecture retrospectives — not a static classification that was correct at project inception and is assumed to remain correct indefinitely.

---

## The Connection to AI-Assisted Development

Strategic design matters even more when AI is generating implementation code. Without clear subdomain classification, AI has no basis for determining the appropriate level of architectural treatment for a given piece of code. It will apply the same patterns to the pricing algorithm as to the email notification handler — because from the AI's perspective, both are "implement a class that does something."

With strategic design in place, the engineer can direct AI assistance appropriately. For core subdomains, the engineer specifies the domain model, the invariants, and the architectural constraints before asking AI to generate implementation code. For supporting subdomains, the engineer provides the interface and lets AI fill in the implementation. For generic subdomains, the engineer selects a library and asks AI only for integration code.

This triage is only possible when the team has already classified its subdomains. Without that classification, AI assistance becomes another source of architectural entropy — generating code that is technically correct but strategically misaligned.

The connection runs deeper than triage. When the subdomain classification is explicit, the engineer can encode it in project structure, naming conventions, and architectural tests. A domain layer project named `Domain.Pricing.Core` signals to both human engineers and AI assistants that this code carries the highest architectural standards. A project named `Infrastructure.Email.Generic` signals that this code should be simple, standard, and thin. These signals propagate through the codebase and constrain the behaviour of everyone — human and AI — who modifies the code.

---

## Strategic Design Identifies Where Decisions Live

This section established that business domains are not uniform — they contain core, supporting, and generic subdomains that require fundamentally different engineering investments. The classification determines team allocation, architectural patterns, testing strategies, and technology choices.

The next question is more specific: within a subdomain, how does the team communicate the domain model so that every engineer — and every AI assistant — uses the same vocabulary, understands the same rules, and produces code that is semantically consistent? That requires a shared language: the ubiquitous language.

# Section 02 — Ubiquitous Language

## The Translation Loss Problem

A .NET team builds an invoicing module. The product owner describes the business process in domain terms: "The customer *submits* an invoice, the system *validates* it against the purchase order, *calculates* the tax liability, and *records* the payment obligation." Every phrase maps to a specific business concept with specific rules.

The engineers implement this process. The class is called `ServiceHandler`. The methods are `Process`, `Validate`, `Calculate`, and `Handle`. The database table is called `data_table_1`. The unit tests call `ServiceHandler_Process_Should_Return_True`.

The implementation compiles. The tests pass. But the code no longer describes the business. A new engineer joining the team cannot determine from the code what the system actually does. `Process` could mean anything. `Handle` conveys no intent. To understand what `ServiceHandler` does, the engineer must read the implementation — every method, every branch, every side effect — because the names provide no semantic information.

This is translation loss: the business describes a process in one language, the engineers implement it in a different language, and the gap between those two languages is filled by individual memory that walks out the door every evening. When that memory leaves — through attrition, through reassignment, through simple forgetfulness — the codebase becomes undecipherable to anyone who was not present for the original conversations.

The translation loss problem compounds in .NET solutions because the language spans multiple artefacts. A single business concept might appear as a controller action name, a service method, a repository interface, a database migration, and a DTO property. If any one of these artefacts uses a different term for the same concept, the language fragments. The controller calls the operation `ProcessOrder`, the service calls it `HandleOrderRequest`, the repository interface defines `SaveOrderData`, and the DTO property is named `OrderPayload`. Each name is plausible in isolation, but together they create four parallel vocabularies for a single business operation. A new engineer attempting to trace the flow of an order through the system must mentally map four different names to one concept — a cognitive burden that accumulates across every operation in the codebase.

---

## Language as Engineering Artifact

The ubiquitous language is the shared, domain-specific vocabulary that is used identically in business conversations, design documents, and code. Every class name, method name, variable name, and database column name is drawn from this language. When the language changes — because the team's understanding of the domain deepens — the code changes with it.

This is not a glossary appended to a requirements document. A glossary is a reference that people consult occasionally. The ubiquitous language is the primary engineering artifact: it is the medium through which domain knowledge is encoded in the system. A class named `InvoiceSubmissionHandler` with methods `ValidateAgainstPurchaseOrder`, `CalculateTaxLiability`, and `RecordPaymentObligation` communicates its purpose without documentation. The names carry domain semantics that are immediately clear to anyone who knows the business.

The discipline works in both directions. Business experts who read the code can verify that it reflects their understanding of the domain. Engineers who participate in domain conversations can verify that their implementation matches the business intent. This bidirectional validation is only possible when the same language is used in both contexts.

```mermaid id="diagram-05-02"
graph LR
    subgraph BUSINESS ["Business Side"]
        BE["Business Experts"]
        BD["Domain Conversations"]
        BL["Business Language"]
    end

    subgraph CODE ["Engineering Side"]
        EN["Engineers"]
        ED["Design Documents"]
        CL["Code Language"]
    end

    BL <-->|"same vocabulary"| CL
    BE -->|"participate in"| BD
    BD -->|"expressed in"| BL
    EN -->|"participate in"| BD
    EN -->|"implement from"| ED
    ED -->|"expressed in"| CL

    style BUSINESS fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style CODE fill:#1a1a3a,stroke:#4a4aff,color:#fff
```

The diagram shows the alignment that ubiquitous language creates. Business experts and engineers participate in the same conversations, express domain concepts in the same vocabulary, and verify that the code reflects the shared understanding. When this alignment breaks — when engineers use different terms than the business — the system accumulates translation artifacts that degrade maintainability.

---

## The Generic Vocabulary Trap

AI-generated code defaults to generic programming vocabulary. Given a requirement to handle invoice processing, an AI assistant will produce classes named `ServiceHandler`, `Manager`, `Processor`, `Helper`, or `Utility` with methods named `Process`, `Handle`, `Execute`, or `Run`. These names are syntactically valid and semantically empty — they describe what the code does at a technical level (it processes something) without describing what the code means at a business level (it validates an invoice against a purchase order).

The trap is that generic names feel neutral and professional. They seem like good engineering practice: why would you name a class something business-specific when a generic name is more reusable? The answer is that reusability through generic naming is an illusion. A `ServiceHandler` is not reusable because it is generic — it is unreusable because it is opaque. No one can determine what it does without reading the implementation, and no one can determine whether a change to it is safe without understanding every caller.

The opacity becomes acute in large .NET solutions. When a solution contains fifteen classes all suffixed with `Service` or `Handler`, the developer experience degrades from navigation to archaeology. Go-to-definition on a `ServiceHandler` reference reveals a class with eight methods, none of which are named in terms of the business. The developer must read the implementation of each method, trace the private helper calls, and mentally reconstruct what business operation the service performs. This reconstruction work is pure waste — it exists solely because the names refused to carry domain meaning.

The cost compounds across a codebase. When every handler is called `ServiceHandler`, finding the code that handles a specific business operation requires grep, not navigation. When every method is called `Process`, understanding what a particular code path does requires reading the implementation, not the signature. The codebase becomes a flat landscape of identically named artefacts where the only way to locate functionality is to read everything.

This flatness has a direct impact on AI-assisted navigation. When an engineer asks an AI assistant to explain what `ServiceHandler.Process` does, the AI cannot answer without reading the method body — the name provides zero discriminative signal. In a solution with forty service classes all following the `I[Thing]Service` / `[Thing]Service` convention, AI-generated refactoring suggestions become unreliable because the model cannot distinguish which `Service` handles invoicing from which handles shipping. The generic vocabulary defeats not only human navigation but also the machine-learning heuristics that modern AI tools rely on to identify relevant code. The result is a double maintenance penalty: engineers spend cognitive effort reconstructing intent, and AI assistants spend context tokens searching for the right code to modify. Furthermore, generic naming propagates through generated tests. When an AI assistant generates unit tests for `ServiceHandler`, the test names mirror the generic method names — `ServiceHandler_Process_Should_Return_True` — creating test suites that are as opaque as the production code they exercise. A failing test named `Process_Should_Return_True` tells the on-call engineer nothing about which business rule was violated, only that some process returned an unexpected boolean. Replacing these with domain-specific names like `SubmitInvoice_WithInvalidPurchaseOrder_ShouldReturnRejected` transforms the test suite from a technical artifact into executable documentation that business experts can partially validate.

```csharp id="code-05-02"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 02
// book/chapters/chapter-05/sections/section-02.en.md
//
// Before: generic vocabulary that obscures business intent.
// Every name is technically correct but semantically meaningless.

public class ServiceHandler
{
    private readonly IDataStore _store;

    public ServiceHandler(IDataStore store) => _store = store;

    public async Task<Result> Process(Request request)
    {
        var data = await _store.Get(request.Id);
        if (!Validate(data)) return Result.Failure("Invalid");
        var calculated = Calculate(data);
        await Handle(data, calculated);
        return Result.Success();
    }

    private bool Validate(object data) => data != null;
    private decimal Calculate(object data) => (decimal)data * 0.1m;
    private async Task Handle(object data, decimal value)
    {
        await _store.Update(data, value);
    }
}

// After: ubiquitous language that communicates business intent.
// Every name reflects the domain vocabulary used by business experts.

public class InvoiceSubmissionHandler
{
    private readonly IInvoiceRepository _invoices;

    public InvoiceSubmissionHandler(IInvoiceRepository invoices)
        => _invoices = invoices;

    public async Task<SubmissionResult> SubmitInvoice(InvoiceRequest request)
    {
        var invoice = await _invoices.GetById(request.InvoiceId);
        if (!invoice.ValidateAgainstPurchaseOrder())
            return SubmissionResult.Rejected("Does not match purchase order");

        var taxLiability = invoice.CalculateTaxLiability(request.Region);
        invoice.RecordPaymentObligation(taxLiability);
        await _invoices.Save(invoice);

        return SubmissionResult.Accepted(invoice.InvoiceNumber);
    }
}
```

The refactored version is not merely renamed. The class name `InvoiceSubmissionHandler` tells the reader exactly what business operation this code performs. The method `SubmitInvoice` matches the business terminology exactly. The private methods `ValidateAgainstPurchaseOrder`, `CalculateTaxLiability`, and `RecordPaymentObligation` describe specific business operations, not generic technical actions. A new engineer can understand what this code does without reading the implementation.

---

## Where Language Breaks Down

The ubiquitous language is not created once and preserved indefinitely. It breaks down in predictable ways, and recognising these patterns is essential to maintaining semantic integrity.

The most common failure mode is naming drift. The business team introduces a new term — "proforma invoice" — and the engineers, unfamiliar with the distinction, continue using the existing `Invoice` class. The language splits: business experts use "proforma invoice" in conversations while the codebase uses "invoice" for both. Six months later, a bug surfaces because a proforma invoice was processed through a code path designed for final invoices. The root cause is not a coding error but a language error: the code failed to distinguish two concepts that the business treats as distinct.

The second failure mode is developer-invented vocabulary. Engineers, particularly those with strong technical backgrounds, invent names that sound precise but carry no domain meaning. `InvoiceValidator` might sound domain-specific, but if the business calls this operation "purchase order reconciliation," the class should be named `PurchaseOrderReconciler`. The technical name creates an alternative vocabulary that competes with the domain vocabulary and eventually supplants it, because engineers spend more time in the code than in domain conversations.

The third failure mode is AI-accelerated genericisation. When an AI assistant generates code from requirements written in generic terms, it defaults to generic names. When an engineer pastes a business process description into an AI prompt, the AI translates the domain-specific language into generic programming terms. The output compiles and runs, but the ubiquitous language has been silently stripped away. Each generated class introduces generic names that, once committed, become expensive to rename because other code references them.

The discipline required is straightforward but non-negotiable: every naming decision must be validated against the ubiquitous language. If the business calls it "order acceptance," the code must contain `OrderAcceptor`, not `OrderProcessor`. If the business calls it "shipment dispatch," the code must contain `ShipmentDispatcher`, not `ShippingService`. The mapping must be one-to-one and maintained across every layer of the system. A naming review — where an engineer compares every public class and method name against the current ubiquitous language glossary — should be a standard part of the pull request process for any change that touches the domain layer.

---

## Language Evolution and Code Evolution

When the ubiquitous language changes, the code must change with it. This is the most demanding aspect of the discipline: it means that learning about the domain has a direct, immediate cost in code modifications.

Consider a team that initially understands "invoice" as a single concept. Through ongoing collaboration with business experts, the team discovers that the business actually distinguishes three types: proforma invoices (advance notice), tax invoices (legally binding), and credit notes (reversals). The ubiquitous language expands to include these three terms. The code must follow.

This is not optional cleanup. If the code continues to use a single `Invoice` class while the business distinguishes three types, the system will incorrectly process proforma invoices through tax invoice workflows, credit notes through proforma workflows, and the resulting bugs will be difficult to trace because the code appears to be handling "invoices" correctly — the problem is that "invoice" no longer means what the code assumes it means.

The practical implication is that ubiquitous language changes must be treated with the same engineering rigour as architectural changes. A vocabulary change that affects class names requires updating the class, all its references, all tests that exercise it, and all documentation that describes it. This cost is real and non-trivial, but it is substantially smaller than the cost of maintaining a codebase whose language has diverged from the business.

In .NET, the cost of vocabulary evolution is partially mitigated by tooling. The IDE's rename refactoring can propagate a class or method name change across the solution. However, automated renaming cannot address the cases where the language change requires structural changes — where a single concept splits into two classes, or where a process gains new steps that require new methods. These structural changes require manual design work, and the ubiquitous language provides the specification for that work.

The testing implications of vocabulary evolution are also significant. When a class is renamed to reflect a language change, every test that references it must be updated. But the update is not merely mechanical — the test descriptions themselves should reflect the new vocabulary. A test named `Process_Should_Return_True` becomes `SubmitInvoice_ShouldReturnAccepted`, and the new name communicates the business intent of the test. Test names written in ubiquitous language serve as executable documentation: they describe what the system does in terms that business experts can validate.

In .NET specifically, language evolution often manifests as namespace restructuring. When a single `Invoices` namespace splits into `Invoices.Proforma`, `Invoices.Tax`, and `Invoices.Credits`, the namespace structure itself becomes a map of the domain vocabulary. This structural commitment makes the language visible at the solution level and prevents the slow drift that occurs when vocabulary distinctions exist only in comments and documentation.

---

## AI Assistance and Language Discipline

AI-generated code requires additional language discipline because AI defaults to the most statistically common names in its training data — which are generic, not domain-specific. An engineer using AI assistance must establish the ubiquitous language *before* generating code, not after.

The practical workflow is: write the domain terms first, then ask AI to implement against those terms. If the business process is "submit invoice, validate against purchase order, calculate tax liability, record payment obligation," the engineer provides these exact terms to the AI and requires the generated code to use them verbatim. The engineer then reviews the output not for correctness of logic alone, but for fidelity to the language.

This pre-establishment of language is the engineer's primary contribution when using AI assistance. The AI can generate implementation code faster than the engineer can write it, but it cannot determine what the code should mean. That determination comes from domain conversations, and the vocabulary from those conversations must be specified before code generation begins.

The connection between ubiquitous language and AI assistance is asymmetric: AI is powerful at generating implementation but blind to meaning. The engineer provides the meaning through language, and the AI provides the implementation through code. When this relationship is respected, the result is code that is both semantically correct and technically competent. When it is inverted — when the engineer lets AI choose the vocabulary — the result is code that is technically functional but semantically orphaned.

---

## Ubiquitous Language Connects Decisions to Boundaries

The ubiquitous language is the bridge between strategic design and code structure. Strategic design identifies which subdomains are important. The ubiquitous language defines what exists within each subdomain's boundary — every entity, every value object, every operation is named using the language that the team and business experts share.

When the language is clear and consistent, boundaries become visible. The term "invoice" means one thing within the invoicing bounded context and something different within the sales context — and the language makes that distinction explicit. When the language is vague or generic, boundaries blur, and the system drifts toward the undifferentiated codebase that strategic design was meant to prevent.

The next question is structural: once the language defines what exists within a boundary, how does the team determine where those boundaries are drawn, and how do they manage the relationships between contexts that use different models for the same real-world concepts?

# Section 03 — Bounded Contexts and Context Mapping

## The God Model Problem

A .NET team builds an order management system. The product owner describes three business processes: the sales team creates orders, the fulfillment team ships orders, and the accounting team invoices orders. The engineers build a single `Order` class with forty properties, fifteen methods, and side effects that cascade across unrelated business processes. The sales team's concept of "order" (customer details, pricing, discounts) lives in the same class as the fulfillment team's concept of "order" (shipping address, carrier selection, tracking numbers) and the accounting team's concept of "order" (tax liability, payment status, credit notes).

The result is a class that no team owns. The sales team adds a property, which breaks a fulfillment workflow. The accounting team adds a method, which changes the behaviour of a sales query. Every change requires coordinating with every team that uses the class, and every team that uses the class has different priorities, different timelines, and different definitions of what "correct" means.

This is not a design failure. It is the predictable consequence of modelling the domain as a single, unified space. In reality, the same word "order" means fundamentally different things to different teams, and those meanings must not share a single class. The boundary that separates them is called a bounded context.

The God model problem is especially prevalent in .NET systems that use a shared database schema. When all teams read from and write to the same tables, the natural tendency is to build a single entity class that maps to those tables. The `Order` class gains forty properties because the database table has forty columns — one set from Sales, another from Fulfillment, a third from Invoicing. The class becomes a mirror of the database schema rather than a representation of a business concept. Entity Framework Core encourages this pattern by default: a single `DbContext` with entity configurations that map all tables to classes in a single namespace. Breaking out of this pattern requires deliberate architectural choices — separate contexts, separate projects, explicit boundary definitions — that the framework does not enforce automatically.

---

## What Bounded Contexts Are

A bounded context is the explicit boundary within which a particular domain model is valid. Inside the boundary, every term, every entity, every value object, and every operation has a single, unambiguous meaning. Outside the boundary, the same term may mean something entirely different, and the models must not leak across the boundary.

The bounded context is not a technical artefact like a namespace or a project reference. It is a business-level decision: which team is responsible for which concepts, and where does one team's model end and another's begin? The technical implementation follows this decision — separate namespaces, separate projects, separate databases — but the decision itself is organizational.

The bounded context concept builds directly on strategic design from Section 01 and the ubiquitous language from Section 02. Strategic design identifies which subdomains are important. The ubiquitous language defines what exists within each subdomain. The bounded context defines the structural boundary that prevents models from one subdomain from leaking into another. Without all three disciplines working together, the system drifts toward the undifferentiated codebase.

In an order management system, the three bounded contexts might be Sales, Fulfillment, and Invoicing. Each has its own `Order` model. The Sales `Order` contains customer details, product selections, and pricing. The Fulfillment `Order` contains shipping details, carrier assignments, and tracking information. The Invoicing `Order` contains tax calculations, payment obligations, and credit notes. These are three different classes with the same name that serve three different teams with three different purposes.

The engineering discipline is to prevent these models from leaking. The Sales `Order` must not be imported by Fulfillment code. The Fulfillment `Order` must not appear in Invoicing logic. Each context operates on its own model, and translation between contexts is an explicit, controlled process — not an implicit side effect of shared code.

```mermaid id="diagram-05-04"
graph LR
    subgraph SALES ["Sales Context"]
        SO["Order\n(customer, pricing,\ndiscounts)"]
    end

    subgraph FULFILLMENT ["Fulfillment Context"]
        FO["Order\n(shipping, carrier,\ntracking)"]
    end

    subgraph INVOICING ["Invoicing Context"]
        IO["Order\n(tax, payment,\ncredit notes)"]
    end

    SO -->|"Upstream: Sales\nprovides pricing data"| FO
    FO -->|"Upstream: Fulfillment\nprovides shipping confirmation"| IO
    IO -->|"Downstream: Invoicing\nconsumes from both"| SO

    SO -.->|"ACL: translate\nSales Order →\nFulfillment Order"| FO
    FO -.->|"ACL: translate\nFulfillment Order →\nInvoicing Order"| IO

    style SALES fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style FULFILLMENT fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style INVOICING fill:#3a1a3a,stroke:#ff4aff,color:#fff
```

The diagram shows three bounded contexts, each with its own Order model, connected by explicit translation boundaries. The arrows indicate upstream/downstream relationships: Sales provides data that Fulfillment consumes, and Fulfillment provides data that Invoicing consumes. The dashed ACL lines indicate translation layers that convert one model into another at the context boundary.

---

## Context Mapping: How Contexts Relate

Context mapping is the practice of documenting how bounded contexts relate to each other. A context map records which contexts are upstream (providers of data or services), which are downstream (consumers of data or services), and what integration pattern they use.

The most common integration patterns are:

**Shared Kernel:** Two contexts share a small set of common models that both teams maintain. This is useful when two contexts have genuinely overlapping concepts but is risky because changes to the shared kernel affect both teams simultaneously.

**Customer-Supplier:** One context (the supplier) provides services to another (the customer). The customer's needs influence the supplier's API, but the supplier is not blocked by the customer's timeline. In .NET, this typically manifests as one project exposing an interface that another project consumes.

**Anti-Corruption Layer:** A translation boundary that converts one context's model into another's, preventing the downstream context from being corrupted by the upstream context's model. This is the most common pattern in enterprise .NET systems because it provides the strongest isolation.

**Open Host Service:** The upstream context exposes a well-defined protocol that multiple downstream contexts can consume. This is typical for platform APIs where the provider does not want to customise its interface for each consumer.

The choice of integration pattern is an architectural decision that directly affects code structure. An anti-corruption layer requires a translation class in the downstream context. A shared kernel requires a shared project referenced by both contexts. A customer-supplier relationship requires interface definitions that the supplier controls. These are not implementation details — they are structural decisions that determine how the system evolves and how teams coordinate their work.

The selection of an integration pattern should be documented in the context map with a rationale — not just the pattern chosen but why it was chosen over alternatives. When a new engineer encounters an anti-corruption layer between Sales and Fulfillment, the context map should explain whether the ACL exists because the two contexts have divergent models, because the Sales team refuses to accommodate Fulfillment's data requirements, or because the two contexts have different change cadences that make direct coupling risky. Without the rationale, the next engineer may "simplify" the system by removing the ACL and introducing a coupling that will cause problems six months later.

In .NET, context map patterns also affect NuGet package boundaries. A shared kernel typically lives in a shared package that both contexts reference. An anti-corruption layer lives in the downstream context's project. An open host service lives in the upstream context's package and is consumed by multiple downstream packages. The package dependency graph should mirror the context map — when it does not, the map is outdated or the packages are misorganised.

In practice, most enterprise .NET systems use anti-corruption layers as the default integration pattern because they provide the strongest isolation. The translation cost is real — someone must write and maintain the adapter code — but the benefit is that each context can evolve independently. The Sales team can restructure its Order model without affecting Fulfillment code, as long as the adapter is updated to handle the new structure. This independence is the primary engineering value of bounded contexts.

```csharp id="code-05-03"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 03
// book/chapters/chapter-05/sections/section-03.en.md
//
// Three Order classes in separate bounded contexts, each with properties
// and methods specific to its context. An ACL translates between them.

// Context: Sales
namespace Sales.Orders;

public sealed class Order
{
    public OrderId Id { get; }
    public CustomerId CustomerId { get; }
    public IReadOnlyList<OrderLine> Lines { get; }
    public Money TotalPrice { get; }
    public DiscountPercentage Discount { get; }

    public Money CalculateFinalPrice()
    {
        var subtotal = Lines.Sum(l => l.LineTotal);
        var discountAmount = subtotal.Apply(Discount);
        return subtotal - discountAmount;
    }
}

// Context: Fulfillment
namespace Fulfillment.Orders;

public sealed class Order
{
    public OrderId Id { get; }
    public SalesOrderId SourceOrderId { get; }
    public ShippingAddress Address { get; }
    public Carrier Carrier { get; }
    public TrackingNumber TrackingNumber { get; }
    public ShipmentStatus Status { get; }

    public void AssignCarrier(Carrier carrier)
    {
        if (Status != ShipmentStatus.Pending)
            throw new InvalidOperationException(
                "Cannot reassign carrier after shipment");
        Carrier = carrier;
    }
}

// Context: Invoicing
namespace Invoicing.Orders;

public sealed class Order
{
    public OrderId Id { get; }
    public SalesOrderId SourceOrderId { get; }
    public Money TaxLiability { get; }
    public PaymentStatus PaymentStatus { get; }
    public IReadOnlyList<CreditNote> CreditNotes { get; }

    public void ApplyCreditNote(CreditNote note)
    {
        CreditNotes.Add(note);
        PaymentStatus = PaymentStatus.Credited;
    }
}

// Anti-Corruption Layer: translates Sales Order → Fulfillment Order
namespace Fulfillment.ACL;

public sealed class SalesToFulfillmentAdapter
{
    private readonly ISalesOrderRepository _salesOrders;

    public SalesToFulfillmentAdapter(ISalesOrderRepository salesOrders)
        => _salesOrders = salesOrders;

    public FulfillmentOrder Convert(SalesOrderId salesOrderId)
    {
        var salesOrder = _salesOrders.GetById(salesOrderId);
        return new FulfillmentOrder
        {
            SourceOrderId = salesOrderId,
            Address = MapAddress(salesOrder.ShippingAddress),
            Status = ShipmentStatus.Pending
        };
    }

    private ShippingAddress MapAddress(SalesAddress source)
        => new(source.Street, source.City, source.PostalCode);
}
```

The code shows three classes named `Order` in three namespaces, each containing only the properties and methods relevant to its bounded context. The Sales `Order` knows about pricing and discounts. The Fulfillment `Order` knows about shipping and carriers. The Invoicing `Order` knows about tax and payments. No class leaks context-specific knowledge into another context.

The `SalesToFulfillmentAdapter` is the anti-corruption layer. It translates the Sales model into the Fulfillment model at the context boundary, preventing Fulfillment code from depending on Sales internals. If the Sales team changes the `Order` structure, only the adapter needs to be updated — the Fulfillment context is insulated.

---

## The AI Amplification of God Models

AI-generated code makes the God model problem worse. Given a large, complex class with many methods, AI generates code that calls methods on it without questioning whether those methods belong together. The AI sees a class with `CalculatePrice()`, `ShipOrder()`, and `GenerateInvoice()` and generates code that invokes all three, because from the AI's perspective, they are all methods on the same object.

The result is code that tightens the coupling between contexts. Every new method added to the God model becomes available to every consumer, and AI assistance makes those consumers more numerous and more tightly coupled than they would be with manual coding alone.

The bounded context discipline counters this tendency. When each context has its own model, AI-generated code within a context operates only on that context's model. The Sales AI assistant cannot accidentally call `ShipOrder()` because that method does not exist in the Sales model. The boundary is enforced by the code structure, not by the engineer's memory.

---

## Where to Draw the Boundaries

The question of where to draw bounded context boundaries is a business decision, not a technical one. The boundaries follow organisational lines: which team is responsible for which concepts? The Sales team owns customer relationships and pricing. The Fulfillment team owns shipping and logistics. The Invoicing team owns financial transactions.

In .NET systems, these organisational boundaries typically map to project boundaries. Each bounded context becomes a separate project (or set of projects) with its own namespace, its own models, and its own tests. The projects reference each other only through well-defined interfaces, and anti-corruption layers handle translation at the boundaries.

The practical indicator that a boundary is wrong is the frequency of cross-context changes. If a single business operation requires changes in multiple bounded contexts, the boundary may be in the wrong place. The team should evaluate whether the two contexts should be merged (if they share the same team and the same change cadence) or whether the boundary should be adjusted (if the business concepts are more tightly coupled than the current model suggests).

The temptation in .NET projects is to draw boundaries along technical lines — a data access context, a business logic context, a presentation context. This is layering, not bounded context separation, and it does not solve the semantic coupling problem. The Fulfillment team's data access code and the Sales team's data access code may share the same ORM, but they operate on different models with different invariants. Bounded contexts must follow business concepts, not technical layers.

---

## Context Maps as Living Documents

The context map is not a one-time architectural artefact. It is a living document that must be updated as contexts evolve, teams reorganise, and integration patterns change. An outdated context map is worse than no context map at all, because it gives engineers false confidence about relationships that no longer exist.

When a new team takes ownership of a context, the upstream/downstream relationships may change. When a business process is reorganised, the boundaries may shift. When a new integration pattern is adopted — for example, migrating from point-to-point integration to an event-driven architecture — the context map must reflect the new reality.

In .NET specifically, context maps are often maintained as architectural decision records (ADRs) or as diagrams in the team's documentation repository. The map should be reviewed during architecture retrospectives and updated whenever a boundary changes. The cost of an outdated context map is subtle but real: new engineers make integration decisions based on relationships that no longer exist, and the resulting code violates assumptions that the rest of the system depends on.

---

## Bounded Contexts Connect Language to Structure

The bounded context is the structural mechanism that enforces the ubiquitous language. Without bounded contexts, the language has no boundaries — the same term can drift to mean different things in different parts of the codebase, and no structural constraint prevents the drift. The term "order" in Sales and the term "order" in Fulfillment become gradually more different as each team modifies its model, and without a bounded context boundary, nothing prevents those modifications from leaking across teams.

With bounded contexts, each context maintains its own vocabulary, and the boundaries prevent vocabulary from one context polluting another. The bounded context is the structural enforcement mechanism for the linguistic discipline established in Section 02.

The next question is how to maintain consistency within a bounded context: how to group entities and value objects into transactional units that preserve invariants. That is the aggregate.

# Section 04 — Aggregates and Consistency Boundaries

## The Scattered Invariant Problem

A .NET team builds an order management system. The Sales context has an `Order` entity with an `OrderLine` collection. A business rule states that an order cannot contain more than twenty line items. The engineers implement this rule as a validation check in the API controller, the application service, and the repository — three separate locations that each enforce the same invariant independently.

One day, a bug surfaces: a user adds the twenty-first line item through a bulk import endpoint that bypasses all three validation points. The invariant was violated not because the rule was wrong, but because the rule was scattered across multiple locations instead of being enforced at a single, structural boundary.

This is the scattered invariant problem: business rules that should be enforced at a single point of control are instead distributed across multiple layers, each independently checking the same condition. The distribution creates gaps — paths through the code that bypass validation — and those gaps are exploitable by new code paths, bulk operations, and integration points that the original engineers did not anticipate.

The aggregate solves this problem by defining a structural boundary around a cluster of entities that must be treated as a single unit for data changes. All invariants within the aggregate must be satisfied at the end of every transaction, and the only entry point for modifications is the aggregate root.

The aggregate concept builds directly on bounded contexts from Section 03. Bounded contexts define where models live — which team owns which concepts. Aggregates define how models behave within a bounded context — which entities must be loaded together, which invariants must be enforced, and what transaction scope is required. Without aggregates, bounded contexts provide structural separation but no consistency discipline within each context.

The relationship between bounded contexts and aggregates mirrors the relationship between a country and its legal system. The bounded context is the border — it determines which laws (models) apply within its territory. The aggregate is the legal jurisdiction — within the bounded context, it defines which entities must be judged together and which rules apply to them as a unit. A bounded context without aggregates is a territory without courts: the border exists, but there is no mechanism for enforcing the rules that should apply within it.

---

## What Aggregates Are

An aggregate is a cluster of domain objects — entities and value objects — that can be treated as a single unit for data changes. The aggregate has one designated entry point: the aggregate root. All external code interacts with the aggregate exclusively through the root. No external code may directly modify entities or value objects inside the aggregate.

The aggregate root is not merely a convenience wrapper. It is the enforcement mechanism for the aggregate's invariants. Every method on the root that modifies internal state must validate the invariants before allowing the change. If the change would violate an invariant, the root throws an exception and the change is rejected.

The aggregate defines the consistency boundary: all invariants within the aggregate must be satisfied at the end of every transaction. This means that the aggregate is always in a valid state — there is no point in time where the aggregate violates its invariants, because every modification goes through the root, which enforces the invariants.

```mermaid id="diagram-05-05"
graph TD
    subgraph AGGREGATE ["Order Aggregate"]
        ROOT["Order (Root)\n- OrderId\n- CustomerId\n- OrderLines\n- ShippingAddress\n+ AddLine()\n+ RemoveLine()\n+ CalculateTotal()"]
        LINE1["OrderLine 1\n- ProductId\n- Quantity\n- UnitPrice"]
        LINE2["OrderLine 2\n- ProductId\n- Quantity\n- UnitPrice"]
        LINE3["OrderLine 3\n- ProductId\n- Quantity\n- UnitPrice"]
        ADDR["ShippingAddress (Value Object)\n- Street\n- City\n- PostalCode"]
    end

    ROOT --- LINE1
    ROOT --- LINE2
    ROOT --- LINE3
    ROOT --- ADDR

    EXT["External Code"] -->|"Only through root"| ROOT

    style ROOT fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style LINE1 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style LINE2 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style LINE3 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style ADDR fill:#3a3a1a,stroke:#ffff4a,color:#fff
    style EXT fill:#3a1a1a,stroke:#ff4a4a,color:#fff
```

The diagram shows the Order aggregate with the Order root as the single entry point. External code can only interact with the aggregate through the root — it cannot directly access `OrderLine` entities or the `ShippingAddress` value object. The root enforces all invariants when methods like `AddLine()` are called.

---

## Aggregate Roots in .NET

In .NET, the aggregate root is a class that encapsulates its internal entities and value objects. The collection of internal entities is typically a private `List<T>` exposed as a read-only `IReadOnlyList<T>`. External code can read the collection but can only modify it through methods on the root.

```csharp id="code-05-04"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 04
// book/chapters/chapter-05/sections/section-04.en.md
//
// An Order aggregate root with encapsulated OrderLine collection,
// invariant enforcement, and repository that loads/saves the whole
// aggregate — never individual lines.

public sealed class Order
{
    private readonly List<OrderLine> _lines = new();
    private const int MaxLineItems = 20;

    public OrderId Id { get; }
    public CustomerId CustomerId { get; }
    public ShippingAddress ShippingAddress { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public Money TotalPrice => CalculateTotal();

    private Order(OrderId id, CustomerId customerId)
    {
        Id = id;
        CustomerId = customerId;
    }

    public static Order Create(CustomerId customerId, ShippingAddress address)
    {
        return new Order(OrderId.CreateUnique(), customerId)
        {
            ShippingAddress = address
        };
    }

    public void AddLine(Product product, int quantity)
    {
        if (_lines.Count >= MaxLineItems)
            throw new InvalidOperationException(
                $"Order cannot contain more than {MaxLineItems} lines");

        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity),
                "Quantity must be positive");

        if (_lines.Any(l => l.ProductId == product.Id))
            throw new InvalidOperationException(
                "Product already exists in order");

        _lines.Add(new OrderLine(product.Id, quantity, product.Price));
    }

    public void RemoveLine(ProductId productId)
    {
        var line = _lines.FirstOrDefault(l => l.ProductId == productId)
            ?? throw new InvalidOperationException(
                "Product not found in order");
        _lines.Remove(line);
    }

    private Money CalculateTotal()
    {
        return _lines.Aggregate(
            Money.Zero,
            (sum, line) => sum + line.LineTotal);
    }
}

public sealed class OrderLine
{
    public ProductId ProductId { get; }
    public int Quantity { get; }
    public Money UnitPrice { get; }
    public Money LineTotal => UnitPrice * Quantity;

    internal OrderLine(ProductId productId, int quantity, Money unitPrice)
    {
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

// Repository that loads and saves the entire aggregate
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(OrderId id);
    Task SaveAsync(Order order);
}

public sealed class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _context;

    public OrderRepository(ApplicationDbContext context)
        => _context = context;

    public async Task<Order?> GetByIdAsync(OrderId id)
    {
        return await _context.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task SaveAsync(Order order)
    {
        _context.Orders.Update(order);
        await _context.SaveChangesAsync();
    }
}
```

The `Order` class enforces invariants at the aggregate root level. The `AddLine()` method checks three conditions: the maximum line count, positive quantity, and no duplicate products. These checks cannot be bypassed because there is no other way to add a line to the order. The repository loads and saves the entire aggregate — it never persists individual `OrderLine` objects independently.

---

## Why AI Bypasses Aggregate Roots

AI-generated code tends to operate on individual entities directly. Given a requirement to add a line to an order, AI generates code that creates an `OrderLine` object and adds it directly to the collection — bypassing the aggregate root's invariants entirely.

The reason is structural: AI sees a `List<OrderLine>` property and generates code that calls `Add()` on it. The AI does not recognise that the collection is private and should only be modified through the root, because the AI does not understand the business invariants that the root enforces.

The consequence is code that violates invariants silently. The `OrderLine` is added, the database is updated, and the invariant violation is only discovered later — during a business operation that expects fewer than twenty lines, or during an audit that finds duplicate products.

The aggregate discipline counters this by making the only access path through the root. When the collection is private and the only public modification method is `AddLine()` on the root, AI-generated code that tries to bypass the root will fail to compile. The structural constraint is enforced by the type system, not by documentation.

This is the same principle that bounded contexts apply at the context level: structural constraints that prevent undesirable behaviour regardless of who writes the code — human or AI. At the context level, project references enforce dependency direction. At the aggregate level, access modifiers and encapsulation enforce invariant boundaries. Both levels use the same strategy: make the correct behaviour the only behaviour the type system permits.

---

## Choosing Aggregate Boundaries

The boundary of an aggregate is a design decision that determines transaction scope, concurrency behaviour, and data integrity. An aggregate should be as small as possible while still protecting its invariants.

The Order aggregate should contain `OrderLine` entities because the invariant "maximum twenty lines" requires checking the entire collection. The Order aggregate should not contain the `Customer` entity because the Customer has its own lifecycle and its own invariants. If the Order needed to reference the Customer, it should reference only the `CustomerId` — a lightweight identifier that does not create an ownership relationship.

The practical test for aggregate boundaries is the invariant question: *which entities must be loaded together to enforce a business rule?* If the answer is "these two entities must be checked together," they belong in the same aggregate. If the answer is "these entities are independent," they belong in separate aggregates.

Overly large aggregates — those that contain too many entities — create performance and concurrency problems. When two users modify different parts of the same aggregate simultaneously, one of them receives a concurrency conflict. Smaller aggregates reduce contention and improve throughput.

The trade-off between aggregate size and invariant complexity requires careful analysis. An aggregate that is too small forces cross-aggregate coordination for business rules that span multiple entities, reintroducing the scattered invariant problem at a higher level. An aggregate that is too large serialises unrelated operations and degrades under concurrent load. The correct boundary is determined by the invariant question: which entities must be loaded together to enforce a business rule, and no more. In a .NET order system, the `Order` aggregate typically contains `OrderLine` entities because line count limits and total price calculation require the full collection. It does not contain `Invoice` or `Shipment` entities, because those belong to their own consistency boundaries with independent lifecycles. AI-generated code often incorrectly merges these into a single aggregate because the class diagram shows them connected — the engineer must override this tendency by enforcing the invariant-driven boundary rule at design time.

The design of aggregate boundaries has direct consequences for the repository implementation. In .NET with Entity Framework Core, each aggregate typically maps to a separate `DbContext` or a separate set of tables. The repository for an aggregate loads the root and its internal entities using `Include` or owned entity type configuration. The repository never loads partial aggregates — if an aggregate has three internal entities, the repository loads all three or none.

This all-or-nothing loading strategy may seem inefficient, but it is correct. Loading a partial aggregate and allowing modifications to it creates the risk that the loaded state does not reflect the complete aggregate, and the modifications will violate invariants that depend on entities that were not loaded. The performance cost of loading additional entities is substantially smaller than the consistency cost of a partial load.

---

## Repositories and Aggregate-Level Persistence

The repository pattern in DDD operates at the aggregate level. A repository loads an entire aggregate from the database and saves the entire aggregate back. It never persists individual entities within an aggregate independently.

This is not an implementation convenience — it is a consistency guarantee. When the repository saves an aggregate, it saves the complete state of the aggregate as it exists after the transaction. If the aggregate contained three order lines before the operation and two after, the repository persists two order lines. The aggregate is the unit of persistence, not the individual entity.

In .NET with Entity Framework Core, this means that the `DbContext` configuration for an aggregate should use owned entity types or explicit include statements to ensure that the entire aggregate is loaded as a single unit. The repository's `SaveAsync` method should call `Update` on the root entity and let EF Core's change tracker handle the cascade to owned entities. The `OrderLine` entities within the Order aggregate are typically configured as owned entity types using `OwnsMany(o => o.Lines)`, which ensures that EF Core treats them as part of the Order aggregate rather than as independent entities with their own table.

This configuration has a practical implication for database design: the Order and its OrderLines share a single table or a tightly coupled set of tables. Updates to OrderLines are part of the same database transaction as updates to the Order root. There is no possibility of a partial commit where the Order is saved but an OrderLine is not, because the entire aggregate is persisted as a single transactional unit.

The aggregate-level persistence pattern also determines how optimistic concurrency is implemented. In .NET with EF Core, the aggregate root carries a concurrency token — typically a `RowVersion` property. When two transactions modify the same aggregate concurrently, the second transaction detects the concurrency conflict at the root level and throws a `DbUpdateConcurrencyException`. This is correct behaviour: two concurrent modifications to the same aggregate represent a genuine business conflict that must be resolved, either by retrying the entire operation or by applying conflict resolution logic at the application level.

Aggregates in separate contexts or separate repositories can be modified concurrently without conflict, because they are independent consistency boundaries. This is a deliberate design choice — by keeping aggregates small, the team minimises concurrency contention and maximises throughput. The engineering discipline is to resist the temptation to merge aggregates that are frequently modified together: if two aggregates are always changed in the same transaction, they may belong in a single aggregate. But if they can be changed independently, keeping them separate preserves concurrency performance.

---

## Aggregates and Domain Events

Aggregates handle state changes within a boundary. When something meaningful happens — an order is placed, a line is added, a shipment is dispatched — that occurrence needs to be captured as a domain event. The aggregate root is the natural publisher of domain events, because it is the structural boundary where business decisions are made.

The connection between aggregates and domain events is that the aggregate produces events when invariants are satisfied, and those events propagate the business fact to other bounded contexts. The aggregate ensures consistency within its boundary; domain events propagate consistency across boundaries.

---

## Aggregates Define Where Invariants Live

The aggregate is the structural mechanism that prevents the scattered invariant problem. Business rules are enforced at the aggregate root, and the root is the only entry point for modifications. This eliminates the gaps that scattered validation creates and provides a single, reliable point of control for every business rule.

In .NET systems, the aggregate boundary is enforced through encapsulation: private collections, internal constructors, and public methods on the root that validate invariants before allowing changes. When an engineer — or an AI assistant — tries to modify aggregate state, they must go through the root, and the root ensures that the modification is valid.

The aggregate discipline is particularly important when AI generates application service code. AI will produce use cases that create, load, and modify aggregates. If the aggregate root enforces invariants correctly, the AI-generated application code only needs to call the appropriate methods on the root — the invariants are guaranteed by the root, not by the application code. This separation of concerns means that the application layer can be AI-generated with confidence, because the domain layer provides the structural guarantees.

The next question is how to capture the business facts that aggregates produce — how to record that something meaningful happened and propagate that fact to other parts of the system. That is the domain event.

# Section 05 — Domain Events

## The Coupled Notification Problem

A .NET team builds an order management system. When an order is placed, the `Order` aggregate calls three services directly: it reserves inventory, it charges the customer's payment method, and it sends a confirmation email. The three calls are sequential, synchronous, and embedded in the `Order` aggregate's `Place()` method.

A business requirement arrives: the accounting team needs to generate a tax invoice when an order is placed. The engineers add a fourth service call to the `Place()` method. A second requirement arrives: the marketing team needs a notification when a high-value order is placed. The engineers add a fifth service call. A third requirement: the analytics team needs to log order events for a recommendation engine. The engineers add a sixth.

Each addition makes the `Place()` method longer, slower, and more fragile. When the email service is down, the order placement fails — even though the business operation succeeded. When the analytics team changes their API, the order placement code must be modified. When the accounting team requests a change to the invoice format, the order placement code is affected.

The root cause is that the `Order` aggregate knows about every system that cares about order placement. Every new consumer creates a new dependency, and every dependency creates a new failure mode. The aggregate has become a coupling point that connects unrelated business concerns through direct method calls.

This coupling compounds over time in ways that are not immediately visible. Each service call added to the `Place()` method introduces its own timeout configuration, retry policy, and error-handling logic. The method grows from a simple business operation into a coordination orchestrator that manages network boundaries, serialization formats, and infrastructure idiosyncrasies. When the email service adopts a new SDK version, the order placement code must be updated. When the payment gateway changes its rate limits, the order placement code must absorb the retry logic. When the analytics team introduces a new required field, the order placement code must be extended to supply it.

The coupling also creates temporal dependencies. The order placement latency becomes the sum of all downstream call latencies. If inventory reservation takes 200 milliseconds, payment processing takes 500 milliseconds, email sending takes 300 milliseconds, invoice generation takes 250 milliseconds, and analytics logging takes 150 milliseconds, the `Place()` method blocks for 1.4 seconds — and the order cannot be confirmed until every downstream system responds. A single slow consumer degrades the experience for every order, even though the slow consumer's concern is entirely unrelated to the order placement business rule.

Over multiple release cycles, the aggregate accumulates implicit contracts with downstream systems. The `Order` class gains properties like `IsInvoiceGenerated` or `AnalyticsLogged` that exist solely to satisfy infrastructure concerns. The domain model becomes polluted with implementation details, and refactoring any single consumer requires understanding the full dependency graph embedded in the aggregate.

---

## What Domain Events Are

A domain event is a record of something meaningful that happened in the domain. It is not a UI event, a message broker notification, or an infrastructure callback. It is a business fact: "an order was placed," "a payment was received," "a shipment was dispatched."

To be precise, a domain event satisfies four criteria. First, it represents a state change that the business cares about — not every technical state change qualifies. A database row being updated is not a domain event; a customer's order transitioning from Pending to Placed is. Second, it is named in the past tense because it describes something that has already occurred, not something that should happen. Third, it is immutable: once created, the event's data never changes because the fact it records is irreversible. Fourth, it carries only the data that consumers need to react to the business fact — no instructions, no commands, no routing metadata beyond what the messaging infrastructure requires.

What a domain event is not matters as much as what it is. A domain event is not a command. Commands like `PlaceOrder` or `SendEmail` express intent and expect a response; events express outcome and expect nothing. A domain event is not an audit log entry, although it may feed one. Audit logs capture everything for compliance; domain events capture only what downstream business processes need to react to. A domain event is not an integration event — although the terms are sometimes used interchangeably, integration events are a narrower subset that crosses system boundaries, while domain events can also propagate within a single bounded context between aggregates.

Domain events decouple the producer of a business fact from its consumers. When an order is placed, the `Order` aggregate publishes an `OrderPlaced` event. The inventory system, the payment system, the email system, the accounting system, and the analytics system each subscribe to this event and react independently. The `Order` aggregate does not know — and must not know — which systems consume its events.

The domain event is an immutable record. It contains the data that consumers need to react to the business fact: the order ID, the customer ID, the order total, the timestamp. It does not contain commands or instructions — it is a statement of fact, not a request for action.

The naming convention for domain events is past tense: `OrderPlaced`, `PaymentReceived`, `ShipmentDispatched`. The past tense communicates that the event has already happened — it is a record, not a command. This distinction prevents the common mistake of treating domain events as synchronous commands that require an immediate response.

```mermaid id="diagram-05-06"
graph TD
    ORDER["Order Aggregate\n(Order Placed)"]
    ORDER -->|"publishes"| EVENT["OrderPlaced Event\n- OrderId\n- CustomerId\n- TotalAmount\n- Timestamp"]

    EVENT -->|"consumed by"| INV["Inventory Reservation\n(Reservation System)"]
    EVENT -->|"consumed by"| PAY["Payment Processing\n(Payment System)"]
    EVENT -->|"consumed by"| EMAIL["Email Notification\n(Notification System)"]
    EVENT -->|"consumed by"| ACCT["Tax Invoice Generation\n(Accounting System)"]
    EVENT -->|"consumed by"| ANALYTICS["Order Analytics\n(Analytics Platform)"]

    style ORDER fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style EVENT fill:#2a2a1a,stroke:#ffff4a,color:#fff
    style INV fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style PAY fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style EMAIL fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style ACCT fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style ANALYTICS fill:#1a1a3a,stroke:#4a4aff,color:#fff
```

The diagram shows the `Order` aggregate publishing an `OrderPlaced` event that is consumed by five independent systems. The aggregate does not reference any of the consumers. Adding a new consumer — for example, a loyalty points system — requires no changes to the aggregate. The decoupling is structural: the aggregate publishes facts, and consumers subscribe to them.

---

## Domain Events in .NET

In .NET, domain events are typically implemented as immutable records with strongly-typed properties. The aggregate root publishes events through an event publisher interface, and consumers subscribe to events through a dispatcher or message broker.

```csharp id="code-05-05"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 05
// book/chapters/chapter-05/sections/section-05.en.md
//
// A domain event record, a publisher interface, and consumers in
// separate bounded contexts that reference only the event contract.

// Domain event record — immutable, past tense, business fact
public sealed record OrderPlacedEvent : IDomainEvent
{
    public required OrderId OrderId { get; init; }
    public required CustomerId CustomerId { get; init; }
    public required Money TotalAmount { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
    public required IReadOnlyList<OrderItemSnapshot> Items { get; init; }
}

// Event publisher interface — domain layer port
public interface IDomainEventPublisher
{
    Task PublishAsync<TDomainEvent>(
        TDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
        where TDomainEvent : notnull;
}

// Within the Order aggregate root — publish after invariant enforcement
public sealed class Order
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void Place()
    {
        // Invariants are checked here — order is valid
        if (_lines.Count == 0)
            throw new InvalidOperationException("Cannot place empty order");

        Status = OrderStatus.Placed;
        PlacedAt = DateTimeOffset.UtcNow;

        // Record the business fact — do not publish yet
        _domainEvents.Add(new OrderPlacedEvent
        {
            OrderId = Id,
            CustomerId = CustomerId,
            TotalAmount = CalculateTotal(),
            Timestamp = PlacedAt,
            Items = _lines.Select(l => new OrderItemSnapshot
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice
            }).ToList()
        });
    }
}

// Consumer in the Invoicing bounded context
namespace Invoicing.EventHandlers;

public sealed class OrderPlacedEventHandler
{
    private readonly IInvoiceGenerator _generator;

    public OrderPlacedEventHandler(IInvoiceGenerator generator)
        => _generator = generator;

    public async Task HandleAsync(
        OrderPlacedEvent domainEvent,
        CancellationToken cancellationToken)
    {
        var invoice = await _generator.GenerateForOrder(
            domainEvent.OrderId,
            domainEvent.Items,
            domainEvent.TotalAmount,
            cancellationToken);
    }
}

// Consumer in the Notification bounded context
namespace Notifications.EventHandlers;

public sealed class OrderPlacedEventHandler
{
    private readonly IEmailService _emailService;

    public OrderPlacedEventHandler(IEmailService emailService)
        => _emailService = emailService;

    public async Task HandleAsync(
        OrderPlacedEvent domainEvent,
        CancellationToken cancellationToken)
    {
        await _emailService.SendOrderConfirmation(
            domainEvent.CustomerId,
            domainEvent.OrderId,
            cancellationToken);
    }
}
```

The event is a simple immutable record with strongly-typed properties. The aggregate records the event during `Place()` but does not publish it immediately — the publishing happens after the repository saves the aggregate, ensuring that the event is only dispatched if the transaction succeeds. The consumers in the Invoicing and Notification contexts reference only the event contract, not the `Order` model itself.

---

## AI-Generated Event Systems: Common Mistakes

AI-generated event systems often conflate domain events with infrastructure events or UI events. The three most common mistakes are:

**Too fine-grained:** Every property change produces an event. An `OrderLineQuantityChanged` event, an `OrderLinePriceChanged` event, an `OrderShippingAddressUpdated` event. The result is an event storm where consumers cannot distinguish meaningful business facts from noise.

**Too coarse-grained:** A single `SystemEvent` class carrying a JSON payload. Every business occurrence is recorded as the same event type with a string payload. The result is events that carry no type safety and no semantic meaning — consumers must deserialize and inspect the payload to determine what happened.

**Infrastructure coupling:** The aggregate publishes events through a concrete message broker class rather than through a domain interface. The aggregate depends on RabbitMQ or Azure Service Bus, and changing the broker requires modifying the domain layer.

The correct granularity is determined by the business question: *what occurrence would a consumer need to react to?* If the accounting system needs to know when an order is placed (not when each line is added, not when the address changes), the event is `OrderPlaced`. If the shipping system needs to know when a specific line item is dispatched, the event is `LineItemShipped`. The event granularity follows the consumer's needs, not the data model's structure.

When guiding AI to generate event systems, the engineer must provide constraints that anchor the generation to domain semantics rather than data structure. The most effective approach is to supply the domain model definitions, a list of business processes that react to state changes, and explicit rules: events must be past-typed, immutable records; events must carry only the data consumers require; events must not reference infrastructure types. Without these constraints, AI models tend to produce events that mirror database table structures — one event per entity, with every column as a property — which reproduces the coupling problem in event form.

A practical technique is to ask the AI to enumerate the business processes that depend on each aggregate, then generate one event per process triggering point rather than one event per state mutation. For example, the Order aggregate may participate in five business processes: inventory reservation, payment processing, confirmation notification, tax invoice generation, and analytics tracking. These five processes map to three distinct events — `OrderPlaced`, `OrderPaymentConfirmed`, and `OrderCancelled` — not five, because some processes share the same triggering fact. The engineer validates this mapping against the domain expert's mental model, not against the class diagram.

Another frequent AI-generated mistake is publishing domain events from within infrastructure adapters rather than from aggregate roots. A generated `OrderService` might call `_eventPublisher.PublishAsync(new OrderPlacedEvent(...))` directly inside a controller action or a background job, bypassing the aggregate's invariant enforcement entirely. The event fires before the aggregate has validated its state, meaning consumers may react to business facts that were never actually confirmed. The correct placement is inside the aggregate root's method — after invariants pass but before the repository persists — with the dispatcher invoked only after a successful transaction commit. Engineers must audit every `PublishAsync` call site in generated code to verify that the event originates from within an aggregate boundary and that the publishing occurs at the correct lifecycle stage. This audit cannot be automated by structural tests alone; it requires an understanding of the aggregate's state machine that only the domain model specification provides.

AI models also tend to include infrastructure metadata in event payloads — correlation IDs, trace identifiers, routing keys, and broker-specific headers — inside the domain event record itself. These fields belong in the messaging infrastructure layer, not in the domain contract. Including them couples every consumer to the producer's infrastructure choices. If the team later migrates from RabbitMQ to Azure Service Bus, every consumer that deserialises the event's `RoutingKey` property must be updated. The domain event record should contain only business data: IDs, amounts, timestamps, and entity snapshots. All transport metadata belongs in a separate envelope type managed by the messaging infrastructure, never by the domain layer.

---

## Event Publishing and Transactional Integrity

The relationship between domain events and transactional integrity is critical. The aggregate records events during state changes, but the events should be published only after the transaction commits. If the aggregate publishes an event before the transaction commits, and the transaction fails, consumers have received a fact that never happened.

In .NET, the typical pattern is:

1. The aggregate records domain events in a collection during business operations.
2. The repository saves the aggregate and its events in the same transaction.
3. After the transaction commits, a dispatcher publishes the events to consumers.

This pattern ensures that events are only published for committed transactions. The in-memory event collection on the aggregate root serves as a staging area: events are recorded when the business operation happens, but they are not visible to the outside world until the persistence transaction succeeds.

However, this pattern has a limitation when the message broker is a separate system from the database. If the transaction commits successfully but the dispatcher crashes before publishing the events, the events are lost. The aggregate state has changed, but no consumer has been notified. This is the dual-write problem: the system writes to two independent stores (database and message broker) without atomicity guarantees between them.

The outbox pattern solves this reliability gap. Instead of publishing events directly to the message broker after the transaction commits, the repository writes the events to an `Outbox` table within the same transaction as the aggregate. A separate background process — the outbox relay — polls the `Outbox` table, publishes each event to the message broker, and marks it as dispatched. Because the event write and the aggregate write share a transaction, either both succeed or both fail. The relay guarantees at-least-once delivery: if the relay crashes after publishing but before marking an event as dispatched, the event is published again on relay restart. Consumers must therefore be idempotent — they must handle duplicate deliveries without side effects.

In .NET, the outbox pattern integrates cleanly with the repository lifecycle. The repository saves the aggregate, writes its domain events to the outbox table, and the transaction commits atomically. The outbox relay runs as a hosted service using `IHostedService` or a background worker, processing the outbox table with configurable polling intervals. This architecture keeps the domain layer free of infrastructure concerns while guaranteeing that every committed business fact eventually reaches its consumers.

---

## Events Across Bounded Contexts

Domain events are the primary mechanism for cross-context communication. When the Sales context publishes an `OrderPlaced` event, the Invoicing context consumes it and generates a tax invoice, the Notification context consumes it and sends a confirmation email, and the Analytics context consumes it and records the event for the recommendation engine.

Each consumer transforms the event into its own context-specific action. The Invoicing context creates an `Invoice` in its own model. The Notification context creates an `EmailMessage` in its own model. The Analytics context creates an `OrderRecord` in its own model. The event provides the shared contract; each consumer provides the context-specific interpretation.

This decoupling has a practical implication: adding a new consumer to the `OrderPlaced` event requires no changes to the Sales context. The Sales team does not need to know about the loyalty points system, the fraud detection system, or any other system that reacts to order placement. The event is an open contract: anyone can subscribe, and subscribing does not create a dependency on the producer.

This openness introduces a versioning challenge. As the system evolves, the event contract must change: new fields are added, deprecated fields are removed, and the semantic meaning of existing fields may shift. Every producer change has the potential to break existing consumers, even though the consumers live in separate deployment units and may be maintained by different teams.

The most reliable versioning strategy is backward-compatible extension. New fields are always added as optional with sensible defaults. Existing fields are never removed or renamed in a breaking way — instead, a new field is introduced alongside the old one, consumers are migrated, and the old field is deprecated in a subsequent release. This approach requires discipline: the producer must never remove a field that existing consumers depend on without first confirming that all consumers have migrated.

For breaking changes that cannot be accommodated through extension, the producer publishes both the old and new event versions simultaneously during a transition period. Consumers on the old version continue to function while they are updated to consume the new version. The transition period is bounded — the producer sets a deprecation date after which the old version is no longer published. This strategy mirrors the API versioning practices used in HTTP services, but applied to asynchronous event contracts. Each versioned event type is a distinct record, such as `OrderPlacedV1` and `OrderPlacedV2`, and the relay routes each to the correct consumer group.

---

## Domain Events Connect Aggregates to the System

Domain events are the mechanism that propagates business facts from one aggregate to other parts of the system. The aggregate ensures consistency within its boundary; domain events propagate that consistency across boundaries.

The next question is how to extract domain knowledge systematically and how AI assistance can support domain modelling without undermining the disciplines that make domain events, aggregates, and bounded contexts effective.

# Section 06 — Extracting Domain Knowledge with AI, Maintaining Domain Integrity, and AI-Assisted Domain Modeling

## The AI Domain Knowledge Gap

A .NET team begins building an insurance claims processing system. The team uses an AI coding assistant to generate the initial domain model. The assistant produces a `Claim` entity with properties like `Status`, `Amount`, `Date`, and `Description`. It generates a `ClaimService` class with methods `Submit()`, `Approve()`, and `Reject()`. The code compiles. The unit tests pass. The CRUD endpoints work.

Three months later, the system fails in production. A claim with a supplemental payment is approved, but the approval triggers a regulatory reporting event that should have been suppressed because the supplemental payment is under review. The bug is not a logic error in the traditional sense — the code correctly transitions the claim status from `UnderReview` to `Approved`. The error is semantic: the domain model does not distinguish between a claim that is approved after full adjudication and a claim that is approved with pending supplemental payments. The AI-generated model collapsed two distinct business states into one because the prompt did not encode the business rule, and the AI has no mechanism to discover it independently.

This failure exposes the central limitation of AI in domain-driven development. Large language models can generate syntactically correct code that compiles, passes static analysis, and satisfies structural patterns. They cannot extract domain knowledge from the business environment because domain knowledge does not exist in any form that a language model can access. It lives in the heads of underwriters, claims adjusters, and compliance officers. It is embedded in business processes, regulatory documents, and operational procedures. It is encoded in the distinctions that domain experts make when they describe a situation — distinctions that are invisible to someone who does not already understand the domain.

The engineer's role in an AI-augmented workflow is therefore not primarily that of a code writer. It is that of a domain knowledge translator: the person who extracts business semantics from human conversations and encodes them in structures that AI can implement but cannot invent. This section examines three facets of that role — how to extract domain knowledge with AI assistance, how to maintain domain integrity as AI generates increasing amounts of code, and how to structure the workflow so that the engineer specifies the domain model first and AI implements it second.

---

## Extracting Domain Knowledge with AI

Domain knowledge extraction is not a requirements gathering exercise. It is an analytical process that identifies the concepts, invariants, relationships, and behavioral rules that define how the business operates. Traditional requirements gathering captures what the system should do — "the user submits a claim, the system routes it to an adjuster, the adjuster approves or denies it." Domain knowledge extraction captures why the business works the way it does — "claims under $10,000 with no prior loss history are eligible for expedited processing because the actuarial risk is below the threshold that justifies manual review."

AI can accelerate parts of this process, but only when the engineer provides the right framing. The most effective technique is structured interview analysis: the engineer conducts domain expert interviews, records the conversations, and then uses AI to identify candidate domain concepts, potential invariants, and relationship patterns from the transcripts. The AI acts as a pattern recognizer, surfacing terms and distinctions that appear frequently or that the expert emphasizes through repetition or qualification.

The critical constraint is that the engineer must validate every extracted concept against the expert's actual mental model. AI is effective at identifying that a term like "subrogation" appears frequently in claims processing transcripts and that it involves a relationship between the claim, the at-fault party, and the recovery amount. It cannot determine whether subrogation is a process (a workflow that an adjuster initiates), an entity (a `SubrogationClaim` that exists independently of the original claim), or a state transition (a flag on the original claim that changes when recovery proceedings begin). The engineer must ask the domain expert which interpretation matches the business reality, and then encode that interpretation in the domain model.

A practical workflow for AI-assisted domain extraction follows three phases. In the first phase, the engineer provides the AI with raw domain material — interview transcripts, regulatory documents, existing business process descriptions, and domain-specific glossaries — and asks it to identify candidate bounded contexts, aggregate candidates, and domain events. The AI produces a structured list of concepts grouped by apparent domain area. In the second phase, the engineer reviews this list against domain expert knowledge, merging concepts that represent the same business reality under different names, splitting concepts that appear unified but actually belong to different bounded contexts, and discarding concepts that are artifacts of the source material rather than genuine business entities. In the third phase, the engineer formalizes the validated concepts into domain model elements — entities, value objects, aggregates, and domain events — and provides these formal definitions to the AI as input for implementation generation.

This workflow inverts the common approach where AI generates the domain model from a requirements document. The inversion is essential because requirements documents describe system behavior, not domain semantics. A requirements document states that "the system shall calculate the claim payout based on the coverage limits and deductible." The domain model must capture that a claim payout is not a single calculation but a sequence of evaluations: first the coverage applicability check, then the deductible application, then the limits computation, and finally the subrogation offset — each with its own invariants and failure modes. The engineer extracts this sequence from domain expertise, not from requirements text.

```mermaid id="diagram-05-07"
graph LR
    subgraph EXTRACT ["Extraction"]
        A1["Domain Expert Interviews"] --> A2["AI: Identify Candidates"]
        A2 --> A3["Engineer: Review and Formalize"]
    end

    subgraph SPEC ["Specification"]
        B1["Formal Domain Model"]
        B1 --> B2["Aggregates and Invariants"]
        B1 --> B3["Bounded Contexts"]
        B1 --> B4["Domain Events"]
    end

    subgraph GENERATE ["Generation"]
        C1["AI: Generate Implementation"]
        C2["Engineer: Review Fidelity"]
    end

    EXTRACT --> SPEC
    SPEC --> GENERATE

    B1 -->|"reference standard"| C2
    C2 -->|"feedback"| BACK["Feedback\nfor specification refinement"]

    style EXTRACT fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style SPEC fill:#2a2a1a,stroke:#ffff4a,color:#fff
    style GENERATE fill:#1a1a3a,stroke:#4a4aff,color:#fff
```

Diagram 05-07 shows the sequence that must not skip a stage. The engineer extracts and formalizes domain knowledge first; the AI generates the implementation second. Reversing the sequence — letting the AI define the model from a requirements document — produces systems that are structurally consistent but semantically hollow, because requirements text cannot encode the invariants that the domain model must enforce.

---

## Maintaining Domain Integrity with AI

As AI generates more implementation code, the risk of domain integrity degradation increases. Domain integrity means that the code accurately represents the business semantics — that aggregate boundaries are respected, that ubiquitous language terms are used consistently, that domain events capture the correct business facts, and that invariants are enforced in the right places. AI-generated code erodes domain integrity not through deliberate violation but through semantic indifference: the model optimizes for syntactic correctness and structural conformity, not for business meaning.

The erosion follows predictable patterns. AI generates repository interfaces that expose individual entities rather than aggregate roots, breaking the consistency boundary that the domain model defines. It introduces utility methods on domain objects that bypass invariant enforcement. It names classes and methods using generic programming vocabulary instead of ubiquitous language terms. It creates circular dependencies between bounded contexts by importing types that should be translated through an anti-corruption layer. Each of these violations compiles without error and passes structural tests that verify only architectural layering rules, not domain semantics.

Preventing this degradation requires three categories of enforcement: static constraints, runtime validation, and continuous monitoring.

Static constraints operate at the code structure level. Architectural tests — typically implemented as unit tests that inspect assembly references, namespace dependencies, and type hierarchies — can enforce that domain layer assemblies do not reference infrastructure assemblies, that aggregate roots are the only public entry points for mutation, and that bounded context boundaries are not crossed by direct type references. These tests run in the CI/CD pipeline and fail the build when violations are introduced. They are the first line of defense against AI-generated code that compiles but violates structural rules.

Runtime validation operates at the business logic level. Invariant enforcement methods within aggregate roots — such as `CanAccept()` or `IsValid()` methods that are called before every state transition — ensure that the business rules are applied regardless of how the state change is initiated. When AI generates a new method on an aggregate root, the engineer must verify that the method routes through the same invariant enforcement path as existing methods. A technique that works well is invariant test generation: the engineer provides the AI with the invariant rules as test cases, and asks it to verify that every public method on the aggregate root either enforces or delegates to a method that enforces those invariants.

Continuous monitoring operates at the semantic level. As the system evolves, the domain model may drift from the business reality — not because of AI-generated code alone, but because the business changes and the code does not keep pace. Regular domain model reviews, where the engineer compares the code's domain model against the current business understanding with domain experts, detect drift that no automated test can find. The review asks specific questions: does this aggregate still reflect the consistency boundary that the business requires? Do these domain events still represent the business facts that consumers depend on? Does this ubiquitous language term still mean what it meant when the code was written?

The integration of AI into this integrity framework is paradoxical but productive. The same AI that generates code capable of degrading domain integrity can also be used to detect degradation patterns. By providing the AI with the domain model definitions and asking it to audit generated code against those definitions, the engineer creates a feedback loop: the AI generates implementation code, and then a separate AI invocation checks whether the generated code preserves the domain model's structural and semantic constraints. This does not replace human review — the AI cannot determine whether a domain model is correct, only whether the code matches the model — but it significantly reduces the manual effort required to maintain consistency between the domain model and its implementation.

---

## AI-Assisted Domain Modeling

The correct workflow for AI-assisted domain modeling is a strict sequence: the engineer specifies the domain model first, and the AI generates the implementation second. Reversing this sequence — asking AI to generate both the model and the implementation — produces systems that are structurally coherent but semantically hollow.

The specification phase is where engineering judgment is irreplaceable. The engineer defines the bounded contexts and their relationships, identifies the aggregates within each context, specifies the aggregate roots and their consistency boundaries, names the entities and value objects using ubiquitous language terms, and declares the domain events that represent meaningful state transitions. Each of these decisions encodes business knowledge that the AI cannot derive from requirements text or code patterns.

The specification must be precise enough to constrain AI generation without being so detailed that it becomes implementation itself. A well-formed specification for AI consumption includes the aggregate root's public interface — the methods that external code may call — and the invariants that those methods must enforce, expressed as preconditions and postconditions. It includes the relationships between aggregates, expressed as "may reference by ID but must not hold a direct object reference." It includes the domain events that the aggregate produces, expressed as "when [condition], record [event] with [data]." This level of specification gives the AI enough structure to generate implementation code while preserving the semantic decisions that only the engineer can make.

The generation phase is where AI provides genuine acceleration. Given a complete aggregate specification, AI can generate the entity classes, value object structs, repository interfaces, domain event records, and infrastructure adapters with speed and consistency that manual implementation cannot match. The generated code follows the structural patterns defined by the specification — the aggregate root's public methods enforce invariants, the repository interface operates at the aggregate level, the domain events carry only the data that consumers require. The engineer's role shifts from author to reviewer: verifying that the generated code faithfully implements the specification, that the ubiquitous language terms are used correctly, and that no infrastructure concerns have leaked into the domain layer.

Code 05-06 contrasts a specification with the implementation that an AI generates from it. The specification lists the public methods and invariants; the implementation enforces them inside the aggregate root rather than in a service class, preserving the consistency boundary that the domain model defines.

```csharp id="code-05-06"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 06
// book/chapters/chapter-05/sections/section-06.en.md
//
// A Claim aggregate specification followed by the implementation that
// honors its invariants. The engineer authors the specification; the
// AI generates the implementation against it.

// Specification — authored by the engineer, consumed by the AI
// Aggregate: Claim
// Public interface:
//   Submit()                    — requires Status == Draft
//   InitiateSubrogation()       — requires Status == UnderReview
//                                 records ClaimSubrogationStarted
// Invariants:
//   A claim with pending supplemental payments cannot be approved.
//   Subrogation is irreversible once initiated.

public interface IClaimAggregate
{
    ClaimId Id { get; }
    ClaimStatus Status { get; }
    Money PayableAmount { get; }

    void Submit();
    void InitiateSubrogation();
    void AddSupplementalPayment(Money amount);
}

public interface IClaimRepository
{
    Task<IClaimAggregate> GetByIdAsync(ClaimId id, CancellationToken ct);
    Task SaveAsync(IClaimAggregate claim, CancellationToken ct);
}

// Implementation — generated by AI from the specification above
public sealed class Claim : IClaimAggregate
{
    private readonly List<DomainEvent> _domainEvents = new();
    private readonly List<SupplementalPayment> _supplementalPayments = new();

    public ClaimId Id { get; private set; }
    public ClaimStatus Status { get; private set; } = ClaimStatus.Draft;
    public Money PayableAmount { get; private set; } = Money.Zero;

    public void Submit()
    {
        Ensure(Status == ClaimStatus.Draft,
            "Only draft claims can be submitted.");
        Status = ClaimStatus.UnderReview;
    }

    public void InitiateSubrogation()
    {
        Ensure(Status == ClaimStatus.UnderReview,
            "Subrogation can start only while the claim is under review.");
        _domainEvents.Add(new ClaimSubrogationStarted(Id, DateTimeOffset.UtcNow));
    }

    public void AddSupplementalPayment(Money amount)
    {
        _supplementalPayments.Add(new SupplementalPayment(amount));
        PayableAmount += amount;
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new DomainException(message);
    }
}
```

This workflow creates a natural quality gate. Because the specification exists before the code, the specification serves as the reference standard against which the code is evaluated. If the AI generates a method that is not in the specification, the method is removed. If the AI omits a method that the specification defines, the method is added manually or the AI is given a more precise specification. The specification is the single source of truth, and the code is its implementation artifact. This relationship is unambiguous: either the code implements the specification, or it does not.

The specification-driven approach also creates a durable knowledge artifact. The domain model specifications — the aggregate definitions, invariant rules, bounded context boundaries, and event contracts — capture the business understanding at the time of authoring. When the business changes, the specifications change first, and the code follows. This creates traceability: every line of implementation code can be traced to a specification element, and every specification element can be traced to a business requirement. When AI generates new code in a future session, the specifications provide the context that prevents the model from introducing semantically incorrect implementations.

---

## The Engineering Discipline That AI Cannot Replace

The theme that runs through every chapter of this book is that AI amplifies engineering judgment but does not replace it. In the domain modelling context, this principle is especially acute because domain knowledge is the one category of information that language models cannot generate from their training data alone.

An LLM's training corpus contains vast amounts of code, architecture patterns, framework documentation, and general software engineering knowledge. It can generate a repository pattern, an aggregate root, a domain event record, and an anti-corruption layer with high fidelity. What it cannot generate is the knowledge that in this specific insurance domain, a claim enters subrogation when the adjuster identifies a third-party liability, that subrogation is irreversible once initiated, and that the subrogation amount must be tracked separately from the claim payout because it follows a different regulatory reporting timeline. This knowledge is not in the training corpus. It exists only in the minds of the people who do the work.

The engineer who understands the domain serves as the translation layer between business reality and AI-generated code. This translation involves four distinct skills. First, the ability to ask domain experts the right questions — not "what should the system do?" but "what makes this situation different from that situation?" and "what rules apply here that do not apply there?" Second, the ability to formalize the answers into domain model elements — entities, value objects, aggregates, invariants, and events — that capture the business semantics precisely. Third, the ability to specify these elements in a form that AI can implement correctly — aggregate interfaces with preconditions, invariant rules as testable assertions, event contracts with typed data. Fourth, the ability to verify that the AI-generated implementation preserves the domain semantics — that the code does not merely compile and pass structural tests, but that it actually does what the business requires.

No amount of AI capability eliminates the need for these skills. As language models improve at generating syntactically correct and structurally conformant code, the bottleneck shifts further upstream — from "can we write the code?" to "do we know what the code should do?" The answer to that question resides in domain expertise, and domain expertise is a human capability that AI augments but does not create.

The practical implication is that investment in domain understanding yields higher returns than investment in AI prompt engineering. A team that deeply understands their business domain and provides precise specifications to AI will produce better systems than a team that writes sophisticated prompts around vague domain understanding. The prompt is only as good as the knowledge it encodes, and knowledge originates in human expertise.

This principle manifests in concrete .NET workflows. When an engineer writes a domain model specification for a `Claim` aggregate — defining its public interface as `Submit()`, `Adjudicate()`, and `InitiateSubrogation()`, along with the invariants that `Adjudicate()` requires all supplemental payments to be resolved before approval — the AI generates implementation code that respects those boundaries. The invariant check becomes a private method on the aggregate root, the repository interface exposes only the aggregate, and the domain event `ClaimAdjudicated` carries precisely the data that downstream consumers require. Without this specification, the same AI generates a `ClaimService.Adjudicate(Claim claim)` method that directly mutates `claim.Status = ClaimStatus.Approved`, bypassing every invariant and producing a code path that compiles and passes tests but violates regulatory requirements.

The specification also serves as a regression anchor. When a future engineer — or a future AI session — modifies the claim aggregate to add a new state such as `PendingRehabilitation`, the existing specification documents the invariants that the new state must satisfy. Without it, the modification risks introducing state transitions that the business never authorised. Engineering teams that invest in specification authorship before code generation consistently produce domain models that survive organisational change, while teams that rely on AI-generated models from requirements text produce systems that require wholesale replacement after the first major business process change.

---

## Chapter Close

Chapter 04 established the architectural patterns that make .NET systems maintainable: layering, Clean Architecture, dependency injection, and boundary enforcement. Those patterns define the structural skeleton — the layers, the dependency directions, and the rules that prevent infrastructure from contaminating business logic.

Chapter 05 addressed what goes inside that skeleton. Strategic design identifies which parts of the system deserve the most engineering attention. Ubiquitous language ensures that code communicates business meaning instead of generic programming concepts. Bounded contexts prevent model corruption across system boundaries. Aggregates enforce consistency within transactional units. Domain events propagate business facts without coupling producers to consumers. And this section demonstrated that AI can accelerate the implementation of these structures — but only when an engineer who understands the domain specifies them first.

The structural discipline of Domain-Driven Design prevents the system from becoming architecturally incoherent. But architectural coherence alone does not guarantee correctness. A system can have clean layers, well-defined bounded contexts, properly encapsulated aggregates, and still violate business rules that no structural test can detect. The invariants that define business correctness — the rules that say "a claim in subrogation cannot be closed until recovery proceeds are resolved," or "an order with a pending supplemental payment cannot be fully approved" — require a different kind of discipline: verification discipline.

Chapter 06 introduces that discipline through Specification-Driven Development. Where DDD defines the structural rules that the code must follow, specifications define the behavioral rules that the code must satisfy. Specifications encode business requirements as verifiable, machine-readable assertions that can be evaluated automatically — catching semantic violations that compile without error and pass structural tests without difficulty. Together, DDD and specifications form a complementary pair: DDD ensures the structure is sound, and specifications ensure the behavior is correct. In an AI-augmented workflow, where implementation code is generated at increasing speed, this complementary pair provides the governance framework that keeps generated code aligned with business reality.
