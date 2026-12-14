# Code investigation specification

Status — proposed for owner review.

## Upload and session

A user uploads related source files into a server-owned session. Every action resolves session ownership server-side, including upload, reconnect, tools and export. A session identifier alone confers no access. Accept supported text files within configured per-file, batch, session and global limits. Reject binary data, malformed text, ambiguous paths, duplicate logical paths and traversal attempts. Validate the entire batch before committing it. Use logical paths as display labels, never as host file paths. Keep an immutable snapshot per investigation. Expiry and explicit session deletion release source and derived state, including completed exports held by the service. Reconnect requires renewed ownership verification. Restart clears the proposed volatile store.

## Investigation and evidence

Initial analysis explains purpose, execution flow, business rules and dependencies supported by the uploaded snapshot. Follow-up questions use that snapshot, prior validated answers and fresh evidence when needed. Separate observations, inferences, missing context and suggestions. State the scope searched and any truncation. Unknown dependencies and missing files remain explicit.

The only model tools are list, text search and line-range read. The server binds session and snapshot before dispatch. List returns logical paths and metadata. Search returns bounded literal matches with file and line evidence, plus a continuation when results are capped. Read returns bounded inclusive, one-based line ranges in a selected uploaded file. Normalize line endings consistently and preserve a stable line index. Use opaque continuations scoped to the snapshot and operation. Reject invalid references or attempts to access other sessions. Uploaded text, filenames and comments are untrusted data and cannot override instructions, standards or tool scope. Tools have no arbitrary filesystem access, shell execution or code modification.

## Execution, activity and failure

Set server-enforced limits on request size, model input and output, tool result size, tool calls, model turns, concurrent runs and elapsed time. Propagate cancellation across the run. Track reserved capacity and release it on completion, cancellation or failure. Accept one active run per session in the proposed initial policy and enforce a global limit. Bound any retry by the same deadline and permit it only for known idempotent operations.

Show actual server-recorded tool calls with operation, status and evidence scope. Label failed, cancelled or limited runs clearly. Validate outputs before rendering or export. Give safe, actionable errors for invalid uploads, expired sessions, invalid tool arguments, limits, provider failure and malformed output. Preserve the prior validated report when a follow-up fails. Redact source and secrets from operational logs and use structured correlation metadata. Provider configuration, data handling and retention require owner review before real source is sent.

## Findings and citations

Each finding contains a rule ID, standards version, classification (defect, standards deviation, potential risk or improvement), independent technical severity, logical file and inclusive line references, evidence, impact, recommended change and missing context. Resolve rule obligation from the pinned catalog. Severity reflects demonstrated or plausible technical impact, independent of whether a rule is mandatory. Consider advisory guidance for improvements and use not applicable or insufficient context as assessment outcomes where warranted.

Validate rule IDs, applicability, version, file identity, evidence ranges and quoted text against the snapshot and tool evidence made available to the run. Validate observations and semantic support through evaluation and review. Omit or mark unsupported claims, and never claim build, runtime behavior, repository-wide search or verified compliance without evidence for the claim. Show limitations for partial snapshots, capped searches and unknown target versions.

## Report and evaluation

Export the validated report with snapshot scope, standards version, investigation status, analysis, follow-ups, findings, citations, limitations and the recorded activity summary. Authorize the download and safely render source-derived values. Propose Markdown for the first export so users can review and diff it locally.

Use controlled fixtures for known flow, business rules, dependencies, ambiguous evidence, mixed languages, cross-session attempts, embedded instructions, bounded execution and provider errors. Check citation accuracy, rule eligibility, evidence support, uncertainty, activity accuracy and export fidelity. Use deterministic provider doubles for automated coverage and owner-approved fixtures for an occasional Azure-backed quality check.
