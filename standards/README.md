# Review standards

[rules.json](rules.json) is the canonical catalog. Each entry records a stable ID, title, description, rationale, source document and heading, applicability, exceptions, requirement, verification method and provenance. Semicolons in source headings identify multiple contributing headings. The source is the supplied Command prototype Copilot Instructions, a record of the owner's preferences for that prototype.

- Language-neutral rules cover scope and compatibility, design, I/O, validation, errors, logging, security, concurrency, integrations and conditional database practices.
- C# rules retain file layout, DI, method and wrapping qualifications, async and constructor behavior, logging, XML documentation and framework-specific practices.
- Development-process rules govern delivery and are excluded from runtime source-only compliance findings. A visible test file can support an observation about coverage. Test execution and change history require separate evidence.

Proposed generalizations use native service contracts, async and cancellation facilities, resource ownership and error mechanisms. Contract documentation follows the target language and version, with exact XML phrasing, regions and CLR references limited to C#. Uploaded source is classified as sensitive for this project. Database rules remain applicable to qualifying uploads. Use exceptions from each entry and record unknown applicability as insufficient context.

Mandatory and advisory describe obligation. Verification labels describe the primary method. Deterministic checks need complete inputs and sufficient language or project context. Model-assisted checks need cited evidence and server validation. Manual rules require separate evidence or owner judgment.

The application will package a reviewed catalog with the server, validate its structure and unique IDs on startup, and pin the version to each investigation. The server selects owner-approved rules by detected language, target version and feature context, excluding development-process entries. Unapproved proposed generalizations stay inactive. Unknown language or version limits language-specific claims. The server builds trusted model context from selected rule records and validates returned IDs against that selection. Changes to review behavior require a new version. Keep IDs stable across revisions and never reassign retired IDs. Development instruction files reference this catalog. Runtime loading is an explicit application responsibility.

The Command constitution, templates, API design standard and linked API documentation skill were referenced but unavailable. The supplied attachment is the source for this adaptation.

The [project constitution](../.specify/memory/constitution.md) governs the catalog.
The [source mapping](../docs/standards-source-mapping.md) records each rule’s original heading and line range. The source attachment is private. Catalog 1.0.1 adds provenance
ranges and clarifies mixed mandatory and advisory clauses. Read the
`requirementNotes` field where present when evaluating a composite rule.
