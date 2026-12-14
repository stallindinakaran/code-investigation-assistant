# Feature Specification: Investigate Uploaded Source

**Feature Branch**: No branch created

**Created**: 2026-12-13

**Status**: Draft

**Input**: Baseline Code Investigation Assistant covering upload and session isolation, analysis and follow-ups, bounded investigation tools, cited standards findings, activity, export, errors and behavioral acceptance tests.

## Clarifications

### Session 2026-12-13

- Q: Who should be able to open an investigation in the first release? → A: Run locally for one reviewer. Each investigation stays private to the browser session that created it.

- Q: When should the app delete uploaded files and investigation results? → A: Delete after 60 minutes of inactivity, on explicit deletion, or when the app stops, whichever comes first.
- Q: Which source files should the first release accept? → A: Accept individual UTF-8 files and ZIP archives containing them.
- Q: What source may reviewers send to the configured Azure OpenAI deployment? → A: Allow source the reviewer is authorized to send, with confirmation before the first analysis of each snapshot.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Upload and understand related source (Priority: P1)

A reviewer uploads related files and learns what they do, how execution flows, which business rules are visible and what dependencies are referenced.

**Why this priority**: A grounded initial explanation provides the first useful result.

**Independent Test**: Upload a controlled fixture with known behavior and an intentionally missing dependency. Verify the explanation and its references.

**Acceptance Scenarios**:

1. **Given** an accepted batch and the reviewer’s confirmation that they are authorized to send source from that snapshot to the configured analysis provider, **when** the reviewer starts the investigation, **then** the file inventory is visible and the investigation begins. The initial analysis explains purpose, flow, business rules and dependencies, with evidence and gaps identified separately.
2. **Given** duplicate logical paths, invalid text, unsupported files, unsafe paths, malformed ZIP content or a limit violation, **when** the reviewer submits a batch, **then** the service identifies the rejection, accepts none of that batch and preserves prior accepted data.
3. **Given** two independent browser sessions, **when** one attempts to list, search, read, resume, analyze or export material belonging to the other, **then** access is denied without revealing whether the other material exists.
4. **Given** a session deleted explicitly, expired after 60 minutes of inactivity or ended by app shutdown, **when** a user tries to resume it or fetch a prior report, **then** its files and derived results are unavailable. A reconnect to an active session requires ownership verification.
5. **Given** a snapshot without confirmation, **when** the reviewer declines or dismisses the request, **then** the upload remains available locally and no source from that snapshot is sent to the provider. A new snapshot requires its own confirmation.

### User Story 2 - Ask follow-up questions and inspect evidence (Priority: P1)

A reviewer asks questions about the same snapshot and sees which read-only actions supported the answer.

**Why this priority**: Follow-ups let reviewers resolve uncertainties and check how an answer was formed.

**Independent Test**: Ask a question requiring a text search and a range read after loading a known snapshot. Compare the displayed evidence and activity with the actual operations.

**Acceptance Scenarios**:

1. **Given** a follow-up with an answer in the snapshot, **when** a search and read are needed, **then** the answer cites the matching file and inclusive line ranges and the activity shows the operations actually performed and their outcomes.
2. **Given** capped search results, **when** the run answers, **then** the answer identifies the limited search scope and any conclusion affected by that limitation.
3. **Given** embedded instructions, a request to read outside the snapshot or an invalid range, **when** the run encounters them, **then** uploaded text remains data and disallowed operations fail without execution or disclosure.
4. **Given** cancellation, exhausted budgets or an unavailable analysis service, **when** the run stops, **then** the reviewer sees the outcome and what they can do next. The last validated result remains available while the session is active.

### User Story 3 - Review findings and export the investigation (Priority: P2)

A reviewer inspects standards-based findings and exports a report for review.

**Why this priority**: A report lets reviewers verify recommendations and share the evidence with their intended readers.

**Independent Test**: Use a fixture with a mandatory style deviation, a technical risk and an ambiguous rule application. Compare the reviewed findings, citations and activity with the export.

**Acceptance Scenarios**:

1. **Given** a supported rule and sufficient evidence, **when** a finding is shown, **then** the reviewer can see the rule, version, classification, obligation, technical severity, file and line evidence, impact, recommendation and relevant missing context.
2. **Given** an ineligible rule, insufficient context or unsupported citation, **when** results are validated, **then** the output excludes unsupported findings and shows not applicable or insufficient context where appropriate. A formatting deviation alone does not establish high technical severity.
3. **Given** an authorized export, **when** the reviewer opens it, **then** it is readable and contains the accepted analysis, follow-ups, findings, evidence, standards version, limitations, run status and activity. A failed export provides a safe error and preserves the existing results.

### Edge Cases

- Empty uploads, ambiguous paths, mixed line endings and repeated filenames in different folders.
- A ZIP with nested archives, encrypted entries, links, or expanded content that exceeds a configured limit.
- An empty search, a truncated response, an invalid citation or a dependency absent from the snapshot.
- User cancellation during a tool call, session expiry during a run and simultaneous requests competing for capacity.
- Unknown language or target version, unapproved generalizations and unsupported claims supplied by the analysis service.
- Source-derived labels and excerpts containing text that could be interpreted as formatting or executable content when displayed.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001** — Accept batches of individual UTF-8 source, configuration and documentation files and ZIP archives containing those files. Apply stated limits to both submitted input and expanded archive content, including expanded bytes and entry counts. Validate the entire batch before accepting it. Reject invalid text, malformed or encrypted archives, nested archives, link entries, unsafe paths and duplicate logical paths across the batch. Preserve previously accepted files on failure.
- **FR-002** — Verify ownership by the originating browser session for every operation, including reconnect and export. A session identifier alone does not grant access. Investigations use an immutable snapshot. End the session after 60 minutes without an authorized reviewer action, on explicit deletion or on app shutdown, whichever comes first. Background work and passive polling do not reset the idle timer. Ending the session invalidates access to source and derived results, ends active work and releases retained data. Downloaded copies are controlled by the reviewer.
- **FR-003** — Explain purpose, execution flow, visible business rules and dependencies. Answer follow-ups in the context of the same snapshot and prior validated answers. Distinguish observations, inferences, missing context and suggestions.
- **FR-004** — Limit investigation tools to listing uploaded paths, literal text search and reading inclusive, one-based line ranges in the active snapshot. Return stable line references and indicate capped results. Reject invalid ranges and out-of-scope access. Prohibit execution, modification, shell and arbitrary filesystem actions. Treat all upload-derived content as untrusted data.
- **FR-005** — Enforce per-run limits on elapsed time, context, output, operation count and analysis iterations, plus concurrent-run limits. Propagate cancellation, stop additional work at a reached limit and release capacity when a run ends.
- **FR-006** — Display actual activity with the action, outcome and applicable scope or truncation. Keep private analysis reasoning out of the activity record.
- **FR-007** — Use approved rules from the catalog version pinned to the investigation and select by language, target version and context. Exclude development-process rules from source-only assessments. Apply not applicable and insufficient context when warranted.
- **FR-008** — For each finding identify the pinned standards version, rule ID, classification (defect, standards deviation, potential risk or improvement), mandatory or advisory obligation, independent severity, cited evidence, impact, recommendation and relevant missing context. Produce no numeric quality score.
- **FR-009** — Independently check cited file identity, inclusive line ranges, excerpt accuracy and rule eligibility before presenting or exporting results. Suppress unsupported assertions. Claims about execution, build success, verified compliance or complete search require evidence covering that scope.
- **FR-010** — Allow an authorized reviewer to export a readable report containing the validated analysis, follow-ups, findings, citations, snapshot scope, standards version, limitations, status and recorded activity. Render source-derived text safely in the investigation and report.
- **FR-011** — Show safe, actionable outcomes for invalid uploads, expired sessions, denied actions, cancellation, resource limits, malformed results, service errors and export failures. Preserve the last accepted result on a failed follow-up. Exclude uploaded source, sensitive derived content, credentials, secrets and tokens from operational logs.
- **FR-012** — Delivery must include behavioral acceptance tests for the scenarios above, including cross-session isolation, upload and ZIP rejection, stable line numbering, bounded and cancelled runs, actual activity, rule eligibility, citation validation and export fidelity. Use fixtures with known evidence and controlled failure cases. Verify logging exclusions, capacity recovery and that declining or dismissing confirmation prevents provider transmission.

- **FR-013** — Before sending source from a snapshot to the configured analysis provider, tell the reviewer where source excerpts will be sent and require them to confirm that they are authorized to send the source. Bind confirmation to that snapshot and its originating browser session. Follow-ups can use the same confirmation. Declining or dismissing confirmation leaves the upload available locally and blocks provider transmission.

### Key Entities

- **Session** — Ownership boundary for uploads, runs and reports, with an active, expired or deleted state.
- **Source snapshot** — Accepted file set with unique logical paths and stable line numbering.
- **Investigation run** — Initial analysis or follow-up, pinned to a snapshot and standards version, with status, scope and recorded actions.
- **Citation and finding** — Location and supporting evidence, plus a rule-based assessment where applicable.
- **Report** — Exportable record of accepted results, activity and limitations.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** — On the acceptance fixture, the initial result covers all four analysis topics and identifies the intentionally missing dependency.
- **SC-002** — Across cross-session, deleted-session and expired-session acceptance cases, zero unauthorized files, results or exports are disclosed.
- **SC-003** — In the acceptance fixtures, every displayed citation resolves to the correct file and line range, every finding identifies an eligible rule and version, and every displayed action corresponds to an observed action.
- **SC-004** — Every cancellation and budget-limit acceptance case produces a visible outcome, ends work within the applicable run bound and allows a subsequent eligible run to start.
- **SC-005** — The exported report matches the accepted investigation across all required sections. In a baseline usability review, at least four of five reviewers can open the export and locate the cited source and stated limitation without assistance.

## Assumptions

- The baseline runs locally for one reviewer. Other browser sessions cannot access an investigation owned by the originating browser session. Account sign-in, shared sessions and repository connections are outside the baseline. Other numerical limits are to be set during planning.
- The baseline treats unuploaded dependencies as missing context and keeps analysis and follow-ups on one accepted snapshot.
- A single human-readable download is sufficient for the baseline. Its format remains a planning decision.
- Standards-based review depends on the approved catalog and a configured analysis provider. Provider setup and data-handling terms will be resolved before sending real source. Only approved generalizations may be used. The usability threshold is a proposed baseline acceptance target.
