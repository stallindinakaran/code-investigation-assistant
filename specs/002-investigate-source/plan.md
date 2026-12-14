# Implementation Plan: Investigate Uploaded Source

**Feature identifier** — `002-investigate-source`  
**Date** — 2026-12-13  
**Input** — [Feature specification](spec.md) and [constitution](../../.specify/memory/constitution.md)

## Summary

Build a local, single-reviewer Blazor Web App. A reviewer submits a batch, approves sharing excerpts from the resulting snapshot, asks questions, verifies evidence and downloads a Markdown report. Use narrow application ports for session state, model calls and run evidence. Keep the Azure OpenAI adapter and browser transport at the boundary. Use a scripted model for repeatable behavioral tests.

## Technical Context

| Area | Decision |
| --- | --- |
| Language and platform | C# and .NET 10. macOS, VS Code and the .NET CLI. |
| Host | One ASP.NET Core Blazor Web App with server interactivity and loopback HTTPS. |
| Dependencies | ASP.NET Core shared framework, platform ZIP and text APIs, Azure OpenAI .NET client and Azure Identity. |
| Storage | Bounded process memory. Server-created session and immutable snapshots. |
| Testing | NUnit behavioral tests, ASP.NET Core test host for request boundaries, and a real-browser walkthrough for circuit and download behavior. Use synthetic fixtures and a controllable clock and provider. |
| Capacity and latency | One run per session, two active runs per process, and a 90-second run deadline. Other initial bounds are documented in [research](research.md). |
| End-to-end target | Validate all five spec outcomes. Record the four-of-five reviewer usability target separately from automated tests. |

## Constitution Check

| Gate | Before research | After design |
| --- | --- | --- |
| Traceability | FR-001–013 and SC-001–005 drive design. | Contracts and quickstart map to the spec. Tasks, consistency analysis and validation follow in order. |
| Dependency direction | Single host, explicit interface-based DI. | Components and endpoints call use cases. Use cases depend on local contracts. Host composition wires adapters. Add a dependency check for application references. |
| C# conventions | Constitution and approved catalog govern code. | Review file naming, regions, XML wording, nullable context, scoped changes, cancellation, resource lifetime and structured logging during implementation. |
| Isolation and bounds | Same-browser ownership, bounded tool access and provider consent are required. | Session ownership, atomic upload, run quotas, cancellation and closure invariants are documented in [data model](data-model.md) and [interfaces](contracts/interaction.md). |
| Standards and evidence | Only approved applicable rules and scoped evidence. | Catalog pinning and independent response validation are explicit. Semantic grounding uses fixture review and is distinct from citation checks. |
| Behavioral verification | Success is measured through observable scenarios and actual commands. | [Quickstart](quickstart.md) identifies deterministic tests, browser checks, and owner-approved Azure validation. |

## Project Structure

### Documentation (this feature)

```text
specs/002-investigate-source/
├── plan.md
├── research.md
├── data-model.md
├── contracts/
│   └── interaction.md
└── quickstart.md
```

### Source Code (repository root)

```text
CodeInvestigationAssistant.slnx
src/CodeInvestigationAssistant/
├── Application/Features/{Sessions,Uploads,Investigations,Standards,Reports}/
├── Components/Features/{Uploads,Investigations,Reports}/
├── Infrastructure/{Sessions,Model}/
└── Program.cs
tests/CodeInvestigationAssistant.Tests/
├── Sessions/
├── Uploads/
├── Investigations/
├── Standards/
└── Reports/
```

**Structure decision** — One production project and one test project. Keep application types independent of framework transport and provider types. Folder and namespace rules plus a dependency check provide the initial boundary. Session IDs, owner secrets and evidence validation stay in server-side paths.

## Delivery checkpoints

1. **Upload and session isolation** — Prove browser ownership, atomic batch acceptance, archive limits and cleanup without external calls. Review measured memory consumption with a maximum-size fixture.
2. **Analysis and follow-ups** — Prove consent, bounded runs, cancellation, activity and evidence with the scripted provider. After owner approval of deployment and terms, run the synthetic Azure check.
3. **Standards and export** — Prove rule eligibility, citation and evidence validation, status fidelity, safe download and the usability target. Record failed or deferred checks in validation.

## Complexity Tracking

No constitutional exceptions identified. ZIP support and the thin HTTP upload/download boundary implement explicit user requirements. Both reuse the same application use cases and browser ownership checks as the interactive UI.
