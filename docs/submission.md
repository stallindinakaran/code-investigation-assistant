# Code Investigation Assistant

## What the project does

The application helps a reviewer inspect a set of related source files and produce a report backed by file and line citations. The reviewer uploads UTF-8 files or a ZIP, requests an initial analysis, asks follow-up questions and exports a Markdown report. The report separates observations, inferences, missing context and standards findings.

## Design

The app uses .NET 10, ASP.NET Core and Blazor server interactivity. Each investigation is scoped to its originating browser session. Uploads produce immutable snapshots, and read-only tools can list, search and read only the active snapshot. The app displays actual tool activity and enforces limits on uploads, model calls and concurrent work.

Live analysis uses Azure OpenAI after the reviewer confirms that excerpts from the snapshot may be sent to the configured deployment. The scripted profile supports local fixture testing without sending source to a provider. Azure credentials are supplied at runtime through Azure CLI authentication or an environment variable.

The runtime loads the versioned standards catalog, checks rule eligibility, validates citations and reports supported deviations separately from technical severity. The catalog distinguishes C# conventions, language-neutral guidance and delivery-process requirements.

## Booking example

The sample contains `BookingPolicy.cs` and `BookingService.cs`. The reviewed excerpts show a rate of 20 per hour, a 10% member discount, and rejection of nonpositive hours or a blank customer name. `BookingService.Book` calls `repository.Save`. The repository implementation is absent from the sample, so persistence and transactions remain unknown.

The standards review cites missing XML method summaries, parameter descriptions and return descriptions for `CalculateCharge` and `Book`. The live report after the primary-constructor fix no longer treats `BookingService(...)` as a method. A later regression test covers the overview question that the exported report had marked as insufficient evidence.

## Verification and remaining scope

The most recent automated build and test run passed all 42 tests. A Chromium smoke test covered upload, consent, analysis, follow-up, evidence, export, isolation and deletion. The local capacity check accepted 40 MiB of source and rejected an additional byte. Reviewer-provided live Azure reports demonstrate analysis and standards review on the booking fixture.

The reviewer evaluates a supported subset of the full standards catalog. Build, test and runtime behavior of uploaded code require separate evidence. The five-reviewer export usability exercise remains open.

## Project references

- [Public submission repository](https://github.com/stallindinakaran/code-investigation-assistant-submission)
- [Feature specification and design](https://github.com/stallindinakaran/code-investigation-assistant-submission/tree/main/specs/002-investigate-source)
- [Local setup and validation guide](https://github.com/stallindinakaran/code-investigation-assistant-submission/blob/main/specs/002-investigate-source/quickstart.md)
- [Recorded validation results](https://github.com/stallindinakaran/code-investigation-assistant-submission/blob/main/specs/002-investigate-source/validation.md)
- [Standards catalog and applicability guide](https://github.com/stallindinakaran/code-investigation-assistant-submission/tree/main/standards)
