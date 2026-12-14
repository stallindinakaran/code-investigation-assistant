# Implementation validation

## Commands and results

| Check | Result |
| --- | --- |
| `dotnet restore CodeInvestigationAssistant.slnx` | Succeeded with a temporary NuGet cache. |
| `dotnet build --no-restore -m:1 -p:UseSharedCompilation=false CodeInvestigationAssistant.slnx` | Succeeded with zero warnings and zero errors. |
| `dotnet test --no-build --no-restore -m:1 CodeInvestigationAssistant.slnx` | 17 passed, zero failed, zero skipped. |
| `dotnet run --no-build --project src/CodeInvestigationAssistant --launch-profile scripted --urls https://localhost:7189` | Started on HTTPS loopback. Chromium smoke passed with a temporary profile and the local test certificate accepted for the run. |

The standard sandbox denied MSBuild local sockets. Restore, build, test and browser smoke were rerun with authorized local socket access. The earlier browser probe initially matched the upload JavaScript request; the corrected probe matched the multipart POST and passed.

## Behavioral evidence

- Browser smoke verified individual and ZIP upload, consent decline, consent renewal on a new snapshot, four analysis topics including a deliberately absent dependency, follow-up, actual activity, Markdown download, a separate browser profile denied access, and deletion invalidating an old report link.
- The automated suite covers atomic batch rejection, archive entry validation, stable line indexing, idle expiry, passive reads, cancellation and run-slot recovery, serialized input budgets, tool rejection and scoped continuations, catalog eligibility, citation validation, failure logging and export safety.
- The runtime loads the catalog before investigations start. Baseline review selects approved rules with implemented evidence checks. Checked categories include method and line length, synchronous waiting, console logging, and visible method XML documentation. The generic method-focus heuristic was removed because it produced unsupported findings. Other catalog rules require additional runtime verifiers or contextual evidence. Model interpretations remain labeled as inferences and require reviewer judgment. The validator checks model-quoted observations against the cited source and generates a limited set of facts directly from verified excerpts.
- The prototype limits are centralized in code. The scripted provider reproduces local fixture evidence and makes no external calls.

## Capacity measurement

A Chromium upload of four 10 MiB batches populated one session with 40 MiB of synthetic source. The server rejected an additional byte and preserved the 40-file snapshot. Process RSS measured 166,800 KiB before the load and 389,328 KiB after it. This is a single-host sample, and RSS includes runtime, UI and indexing overhead beyond the source payload.

## Follow-up regression verification

- The latest `dotnet test --no-restore -m:1 -p:UseSharedCompilation=false CodeInvestigationAssistant.slnx` run built both projects and passed all 42 tests. This includes tests for the snapshot overview fallback, the booking rules, documentation findings and the C# primary-constructor false positive.
- The reviewer supplied live Azure reports showing that their deployment returned accepted results for the booking fixture. The reviewer then supplied a fresh live booking report after the primary-constructor fix. Its initial analysis cites behavior and dependencies. The successful standards follow-up contains six documentation findings, three for CalculateCharge and three for Book, with no primary-constructor method finding or spurious multiple-method region finding. The same report includes a separate follow-up that returned insufficient evidence. The exported report identifies that question as “What are these files about?” A subsequent local regression test verified the overview fallback against cited source facts.

## Pending acceptance

- A separate provider data-handling verification was not performed as part of local tests.
- The five-reviewer report usability exercise remains pending. T030 stays open.
