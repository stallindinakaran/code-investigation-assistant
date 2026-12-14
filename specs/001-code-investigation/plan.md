# Implementation plan

Status — proposed for owner review.

## Architecture

Use .NET 10 and C# on macOS with VS Code and the .NET CLI. Start with one ASP.NET Core Blazor Web App using server interactivity and a test project. Organize production folders by capability and keep application use cases and their ports independent of Blazor, Azure SDK types and storage implementations. Keep implementation types and registrations explicit in the server composition root.

Blazor components call application use cases directly in process. Application orchestration depends on narrow interfaces for session snapshots, model calls and activity recording. Uploaded-file tools work through a snapshot-scoped reader. An Azure OpenAI adapter owns provider messages and response translation. A report validator checks structured results against run evidence and the pinned standards selection before UI or export gets the result. Keep snapshot, citation and finding invariants in plain application types.

Use feature folders for upload, investigation, standards and reports, with request, validation and handler types together where useful. Use dedicated commands for state changes and queries for reads. Initial analysis and follow-ups are commands because they record runs and results. Session listing, evidence lookup and validated report retrieval are queries. Explicit DI replaces dispatcher discovery. Start with dedicated interfaces and handlers without generic handler pipelines, MediatR, AutoMapper, generic repositories, an agent framework or a database.

A single host keeps deployment and in-process calls simple. Folder and namespace boundaries require dependency checks and review because they have less isolation than separate assemblies. A volatile session store makes retention straightforward but limits capacity and loses sessions on restart. Reserve a project split or durable storage for demonstrated isolation or operational needs. Use a scripted model adapter for repeatable tests and evaluate real model behavior separately.

## Milestones

1. **Upload and session isolation.** Accept a valid batch, expose bounded list/search/read over its snapshot and release it on expiry or deletion. Test atomic rejection, limits, traversal, stable line ranges, truncation, cancellation and isolation across sessions.
2. **Analysis and follow-ups.** Run the controlled tool loop through a scripted model and show actual tool activity. Add Azure OpenAI through the same port after provider decisions. Test cancellation, stale sessions, cap exhaustion, provider failures, concurrent requests and continuation within the same snapshot.
3. **Standards and citations.** Load the approved catalog, select eligible rules and validate reports. Test version pinning, language applicability, unsupported citations, embedded instructions, independent severity and honest uncertainty.
4. **Report export and evaluation.** Export the validated report from the owning session. Test content parity, safe rendering, expired downloads and invalid reports. Run fixture-based quality evaluation and capture actual results.

Use capability names in code and test fixtures. Record build commands, relevant test results, manual evaluation and remaining limitations in validation.md once implementation runs.
