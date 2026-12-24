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
