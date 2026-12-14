<!--
Sync Impact Report
Version change: scaffold → 1.0.0
Modified principles: replaced five placeholder principles with project principles I–V.
Added sections: Platform and Boundaries, Development Workflow, and Governance details.
Removed sections: none.
Template check: spec acceptance scenarios, plan Constitution Check and story-based tasks
support these principles. The feature spec must explicitly require relevant behavioral
tests so the tasks template's conditional test guidance generates them.
Follow-up: owner ratification and architecture choices recorded in docs/decisions.md.
-->
# Code Investigation Assistant Constitution

## Core Principles

### I. Spec-driven traceability

Feature work MUST follow constitution → specification → clarification → plan → tasks →
consistency analysis → implementation → validation. Link observable acceptance criteria to
work and verification evidence. Record resolved ambiguities and surface decisions that need
owner input. Name features, use cases and tests by capability.

### II. Proportionate dependency boundaries

Use Clean Architecture dependency direction, feature/use-case organization and lightweight
command/query separation. Keep UI, investigation orchestration, file access, model integration
and report validation distinct. Application policy owns its ports and MUST remain independent
of UI, storage and provider details. Inject service interfaces and register dependencies
explicitly. Keep scope focused, reuse existing capabilities and preserve public contracts unless
the requested change expressly alters them.

### III. Faithful C# and documentation conventions

Each class, record, interface and enum MUST have its own appropriately named file.
Keep methods focused. Consider decomposition above approximately 40 lines when it improves
readability within scope. Wrap lines around 160 characters as a guideline. Use available async
I/O, propagate supplied cancellation and avoid unnecessary Task.Run. Use ArgumentNullException
guards for required dependencies where applicable and avoid redundant null checks. Handle
exceptions where meaningful and preserve the original as the inner exception when wrapping.

Group fields under `Member Variables`, constructors under `Constructors` and related methods
in functional regions. Use `<see cref="TypeName"/>` for XML type references. Begin member
summaries with `Represents the <see cref="TypeName"/> that` and method summaries with
`Represents the method that`. Document constructor and method parameters as
`The <see cref="TypeName"/> that represents ...`, with appropriate CLR references for
primitive or framework types where practical. Document meaningful return values with what
they represent and intentional contractual exceptions with their trigger conditions.

### IV. Bounded, isolated and observable investigations

Uploaded code and comments are untrusted data. Tools MUST enforce server-side ownership and
read-only list, search and read access to the current session's uploaded files. Source
execution, shell access, arbitrary filesystem access and automatic code modification are
prohibited. Bound concurrency, elapsed time, tool/model iterations and context size.
Propagate cancellation and release resources. Show server-observed tool actions and
outcomes. Private model reasoning is outside the activity record.

### V. Versioned standards and evidence

Implementation MUST apply approved C# rules. The server MUST load, select and pin approved
catalog records for runtime reviews. Apply rules by language, version and context. Generalized
interpretations require owner approval. Development-process rules require independent evidence
and are excluded from source-only runtime compliance assessments.

Findings MUST include the standards version, rule ID, classification, inclusive file and line
references, evidence, impact, recommendation and relevant missing context. Assess obligation
separately from technical severity. Use not applicable or insufficient context where warranted.
Review output MUST distinguish observations, inferences and suggestions. Validate supporting
evidence independently of the model response. Numeric quality scores and unsupported claims
of compliance, execution or search completeness are prohibited.

## Platform and Boundaries

Use .NET 10, C#, ASP.NET Core and a Blazor Web App with server interactivity. Keep Azure
OpenAI access behind server-side services. Use macOS, VS Code and the .NET CLI for
development. Start without a database. Add hosts, layers and dependencies only for
demonstrated needs.

Use secure configuration and least privilege. Preserve authentication, authorization,
transport and certificate protections. Use structured ILogger<T> logging with useful safe
context. Uploaded source, credentials, secrets, tokens and sensitive derived content MUST
stay out of logs. Client errors MUST protect internal exception details.

## Development Workflow

Plan small, independently reviewable increments with learning checkpoints. At each checkpoint,
compare actual behavior and evidence against acceptance criteria, record what changed and update
later work when warranted. Resolve material scope or architecture changes with the owner.

Feature specifications MUST explicitly require relevant behavioral tests so those tests flow
through planning and tasks. Include relevant failure and edge cases and preserve valid existing
tests. Review the diff, build affected application projects and run relevant tests when present.
Record actual commands, results, unresolved failures and environmental limits in validation.md.
Completion requires evidence for the claimed scope.

## Governance

This constitution governs project development and takes precedence over the catalog and agent
instructions. The catalog is the canonical rule inventory. Each catalog change MUST retain
traceable source wording and be checked against this constitution. Use the source mapping to
resolve interpretation questions and seek owner approval for proposed generalizations.

Amendments require a documented rationale, owner approval, an impact review of the catalog
and templates, and a migration plan where needed. Use a major version for incompatible
governance changes, a minor version for added or expanded principles and a patch for
clarifications. Version runtime catalog changes separately and preserve rule IDs. Review
constitutional compliance during planning, consistency analysis and validation.

**Version**: 1.0.0 | **Ratified**: Pending owner review | **Last Amended**: 2026-12-13
