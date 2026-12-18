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
