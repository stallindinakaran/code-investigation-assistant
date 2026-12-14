# Tasks: Investigate Uploaded Source

**Inputs** — [Specification](spec.md), [plan](plan.md), [research](research.md), [data model](data-model.md), [interaction contract](contracts/interaction.md) and [quickstart](quickstart.md).

## Format

Each entry is a numbered checkbox. `[P]` identifies tasks with separate edit targets that can proceed together after their stated prerequisites. `[US1]`, `[US2]` and `[US3]` identify story tasks.

## Path Conventions

Application files live under `src/CodeInvestigationAssistant/`. Behavioral tests live under `tests/CodeInvestigationAssistant.Tests/`. Apply the constitution and approved implementation standards throughout.

## Phase 1: Setup (Shared Infrastructure)

- [X] T001 Create `CodeInvestigationAssistant.slnx` and the .NET 10 Blazor Web App in `src/CodeInvestigationAssistant/CodeInvestigationAssistant.csproj` with server interactivity and loopback HTTPS.
- [X] T002 Add the NUnit and ASP.NET Core test-host project in `tests/CodeInvestigationAssistant.Tests/CodeInvestigationAssistant.Tests.csproj` and register it in `CodeInvestigationAssistant.slnx`.

## Phase 2: Foundational (Blocking Prerequisites)

- [X] T003 [P] Define validated batch, session, process, tool and run options from the research defaults in `src/CodeInvestigationAssistant/Application/Features/Sessions/InvestigationLimits.cs`; keep secret configuration outside committed settings.
- [X] T004 [P] Add the namespace dependency check for application portability and explicit composition in `tests/CodeInvestigationAssistant.Tests/Architecture/DependencyBoundaryTests.cs`.
- [X] T005 [P] Add synthetic fixtures and shared test setup with controllable time and captured safe diagnostics in `tests/CodeInvestigationAssistant.Tests/Fixtures/`.
- [X] T006 Define scoped use-case contracts and port interfaces in `src/CodeInvestigationAssistant/Application/Features/` for session storage, upload, investigation, catalog and reports; register explicit dependencies, packaged catalog loading and the clock in `src/CodeInvestigationAssistant/Program.cs`.

## Phase 3: User Story 1 — Upload and understand related source (Priority: P1, MVP)

**Goal** — Accept a batch within the owning browser session and explain its source with validated evidence.  
**Independent test** — Upload equivalent individual files and a ZIP, approve a snapshot for a scripted provider, check all four analysis topics and a missing dependency, then verify isolation and lifecycle behavior.

### Tests for User Story 1

- [X] T007 [P] [US1] Specify browser ownership, reconnect, cross-session denial, expiry, explicit deletion, shutdown and late-publication tests in `tests/CodeInvestigationAssistant.Tests/Sessions/SessionLifecycleTests.cs` (FR-002, SC-002).
- [X] T008 [P] [US1] Specify upload boundary and atomicity tests for individual entries, ZIP expansion, malformed entries, unsafe aliases, duplicate paths, quotas, cancellation and stable line indexing in `tests/CodeInvestigationAssistant.Tests/Uploads/UploadBatchTests.cs` (FR-001/002/012).
- [X] T009 [P] [US1] Specify consent and initial analysis tests for decline, dismissal, changed snapshot or destination, actual evidence and unsupported output in `tests/CodeInvestigationAssistant.Tests/Investigations/InitialAnalysisTests.cs` (FR-003/009/011/013, SC-001/003).

### Implementation for User Story 1

- [X] T010 [US1] Establish protected browser proof on bootstrap and verify it at HTTP, circuit and use-case boundaries in `src/CodeInvestigationAssistant/Infrastructure/Sessions/BrowserOwnershipService.cs` and `src/CodeInvestigationAssistant/Program.cs`; apply [data-model.md](data-model.md) `Browser ownership proof.token` and `Browser ownership proof.server-side association`.
- [X] T011 [US1] Add volatile session and quota storage, inline expiry, idle sweep, shutdown cleanup and guarded publication in `src/CodeInvestigationAssistant/Infrastructure/Sessions/InMemorySessionStore.cs`; apply [data-model.md](data-model.md) `Session.id`, `Session.owner binding`, `Session.last authorized reviewer action`, `Session.closure state`, `Session.snapshots` and `Session.run slots`.
- [X] T012 [US1] Stage and validate individual UTF-8 and ZIP inputs with bounded byte/entry accounting and atomic commit in `src/CodeInvestigationAssistant/Application/Features/Uploads/AcceptUploadBatchHandler.cs`; apply [data-model.md](data-model.md) `Upload batch.request identity`, `Upload batch.candidate entries`, `Upload batch.measured input bytes`, `Upload batch.expanded bytes`, `Upload batch.reservation`, `Source snapshot.snapshot ID`, `Source snapshot.session ID`, `Source snapshot.unique logical paths`, `Source snapshot.normalized UTF-8 text` and `Source snapshot.line index`.
- [X] T013 [US1] Add same-origin antiforgery-protected multipart upload and an inventory and deletion UI in `src/CodeInvestigationAssistant/Program.cs` and `src/CodeInvestigationAssistant/Components/Features/Uploads/`.
- [X] T014 [US1] Require and recheck explicit consent before source transfer in `src/CodeInvestigationAssistant/Application/Features/Investigations/ConfirmProviderConsentHandler.cs`; apply [data-model.md](data-model.md) `Provider consent.owner binding`, `Provider consent.session ID`, `Provider consent.snapshot ID`, `Provider consent.provider destination identity` and `Provider consent.timestamp`.
- [X] T015 [US1] Provide snapshot-bound list, literal search and range read with scoped continuations and tool response caps in `src/CodeInvestigationAssistant/Application/Features/Investigations/SnapshotToolDispatcher.cs` (FR-004).
- [X] T016 [US1] Implement the shared bounded run loop, conservative serialized-request budget check before dispatch and publication check in `src/CodeInvestigationAssistant/Application/Features/Investigations/InvestigationRunner.cs`; apply [data-model.md](data-model.md) `Investigation run.run ID`, `Investigation run.snapshot ID`, `Investigation run.prior accepted answers`, `Investigation run.pinned catalog version`, `Investigation run.deadline`, `Investigation run.counters`, `Investigation run.status` and `Investigation run.cancellation`. Bind the current approved catalog version in this story and expand rule selection in US3.
- [X] T017 [US1] Record scoped activity and available evidence, validate claims and excerpts independently, and render the initial answer and failure states in `src/CodeInvestigationAssistant/Application/Features/Investigations/RunEvidenceValidator.cs` and `src/CodeInvestigationAssistant/Components/Features/Investigations/`; apply [data-model.md](data-model.md) `Activity and evidence.run ID`, `Activity and evidence.actual operation`, `Activity and evidence.status`, `Activity and evidence.bounded scope`, `Activity and evidence.truncation` and `Activity and evidence.evidence references`. Register the development-only scripted provider and launch profile for the story checkpoint. Publish verbatim observations only when supported by the cited range and label remaining interpretations.

## Phase 4: User Story 2 — Ask follow-up questions and inspect evidence (Priority: P1)

**Goal** — Investigate the same snapshot across questions and show actual tool activity.  
**Independent test** — Seed a snapshot and a validated initial answer, ask a follow-up requiring search and read, and verify citations, truncation, cancellation and capacity recovery.

### Tests for User Story 2

- [X] T018 [P] [US2] Specify follow-up continuity, tool contract and activity tests for invalid ranges, scoped continuation, embedded instructions, truncation and exact evidence in `tests/CodeInvestigationAssistant.Tests/Investigations/FollowUpEvidenceTests.cs` (FR-003/004/006/009, SC-003).
- [X] T019 [P] [US2] Specify deadline, counter and concurrent-run limits, cancellation, provider failure, diagnostics redaction and prior-result preservation in `tests/CodeInvestigationAssistant.Tests/Investigations/RunLimitTests.cs` (FR-005/011/012, SC-004).

### Implementation for User Story 2

- [X] T020 [US2] Add follow-up use case scoped to validated history for the active snapshot in `src/CodeInvestigationAssistant/Application/Features/Investigations/AskFollowUpHandler.cs`; reuse `Investigation run.prior accepted answers` and `Investigation run.snapshot ID` from [data-model.md](data-model.md).
- [X] T021 [US2] Add the server-side Azure OpenAI adapter with explicit development credential selection, configured destination, transport cancellation, stateless requests and budget-aware retry settings in `src/CodeInvestigationAssistant/Infrastructure/Model/AzureOpenAiModelClient.cs` and register it in `src/CodeInvestigationAssistant/Program.cs`. Use scripted tests by default. Gate the synthetic deployment check on authorization and verify deployment terms before real source.
- [X] T022 [US2] Display follow-up, cancellation, terminal statuses and actual activity without extending idle lifetime through passive updates in `src/CodeInvestigationAssistant/Components/Features/Investigations/`.

## Phase 5: User Story 3 — Review findings and export the investigation (Priority: P2)

**Goal** — Review approved standards findings and download the validated report.  
**Independent test** — Seed a pinned run with valid, insufficient and ineligible rule applications. Verify evidence filtering, independent severity, safe download and fidelity.

### Tests for User Story 3

- [X] T023 [P] [US3] Specify catalog pinning, approval, applicability and evidence checks in `tests/CodeInvestigationAssistant.Tests/Standards/FindingsValidationTests.cs` (FR-007/008/009, SC-003).
- [X] T024 [P] [US3] Specify authorized export, expired and cross-session denial, safe literal rendering, content parity and safe failure in `tests/CodeInvestigationAssistant.Tests/Reports/ReportExportTests.cs` (FR-002/010/011, SC-002/005).

### Implementation for User Story 3

- [X] T025 [US3] Reuse the packaged catalog loader, validate contextual rule metadata and select eligible rules for the pinned version in `src/CodeInvestigationAssistant/Application/Features/Standards/StandardsCatalog.cs`; apply [data-model.md](data-model.md) `Catalog and finding.approved rule ID/version` and `Catalog and finding.applicability`. Keep proposed rules inactive until approved.
- [X] T026 [US3] Validate structured findings against eligible rules and evidence and display them in `src/CodeInvestigationAssistant/Application/Features/Standards/FindingsValidator.cs` and `src/CodeInvestigationAssistant/Components/Features/Reports/`; apply [data-model.md](data-model.md) `Catalog and finding.class`, `Catalog and finding.obligation`, `Catalog and finding.severity`, `Catalog and finding.evidence ranges`, `Catalog and finding.impact`, `Catalog and finding.recommendation` and `Catalog and finding.missing context`.
- [X] T027 [US3] Compose an immutable export and serve a bounded, no-store UTF-8 Markdown attachment through the authorized HTTP boundary in `src/CodeInvestigationAssistant/Application/Features/Reports/ExportReportHandler.cs` and `src/CodeInvestigationAssistant/Program.cs`; apply [data-model.md](data-model.md) `Accepted report.snapshot scope`, `Accepted report.validated initial answer and follow-ups`, `Accepted report.findings`, `Accepted report.limitations`, `Accepted report.standards version`, `Accepted report.run status` and `Accepted report.activity`.

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T028 Recheck dependency boundaries, C# conventions, safe operational logs, cleanup races and capacity using `src/CodeInvestigationAssistant/` and `tests/CodeInvestigationAssistant.Tests/`; capture results in `specs/002-investigate-source/validation.md`.
- [X] T029 Build and run the behavioral suites from `CodeInvestigationAssistant.slnx`, perform the browser scenarios and record actual commands, results and gaps in `specs/002-investigate-source/validation.md`.
- [ ] T030 Record the measured fixture footprint, five-reviewer export exercise, and actual or deferred synthetic Azure verification in `specs/002-investigate-source/validation.md` using `specs/002-investigate-source/quickstart.md`.

## Dependencies & Execution Order

### Phase Dependencies

Setup → foundational → US1 → US2 → US3 → cross-cutting validation. Complete consistency analysis before implementation. US1's MVP checkpoint uses a scripted provider. Azure integration needs a configured deployment and approved validation scope for the live synthetic check, while scripted work can proceed independently.

### User Story Dependencies

US2 reuses US1's snapshot, consent and bounded run capabilities. US3 consumes validated runs and actual activity. Each story's tests can establish earlier state directly using fixtures.

### Within Each User Story

Write the behavioral tests first. Implement the underlying use cases before their UI or transport integration, then validate the story at its checkpoint. Serialize edits to shared composition and UI files.

### Parallel Opportunities

After T002, T003–T005 can proceed together. After T006, the test-definition tasks within each story can be written together before implementing that story.

## Parallel Examples

| Story | Independent edits |
| --- | --- |
| US1 | T007 lifecycle tests, T008 upload tests and T009 initial analysis tests |
| US2 | T018 follow-up evidence tests and T019 run limit tests |
| US3 | T023 finding validation tests and T024 export tests |

## Implementation Strategy

### MVP First (User Story 1 Only)

Complete T001–T017 and demonstrate secure batch upload, ownership checks and grounded initial analysis against a scripted provider. Keep resource limits enabled during the demonstration.

### Incremental Delivery

Add follow-ups, activity and provider integration. Then add standards findings and export. Complete the cross-cutting acceptance checks before reporting baseline completion.

## Notes

The [constitution](../../.specify/memory/constitution.md) governs approval, safe data handling and truthful validation. Use capability names for code and test files. Record unavailable tenant or reviewer checks as deferred with reasons.
