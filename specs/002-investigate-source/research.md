# Planning research

## Hosting and browser ownership

**Decision** — Use one loopback HTTPS Blazor Web App. Establish a random, server-validated owner token in a Secure, HttpOnly, SameSite session cookie during an HTTP bootstrap. Bind verified ownership to the circuit at establishment and revalidate ownership and session lifetime at each application operation. Verify the cookie again on a new circuit or HTTP request. Use antiforgery for state-changing upload requests.

**Rationale** — The HTTP boundary can issue cookies, while interactive components cannot safely depend on an ambient HTTP context. Explicit ownership and lifetime checks work across interaction, reconnect and downloads.

**Alternatives considered** — Account sign-in adds multi-reviewer scope. Circuit-only identity would not support a fresh circuit after reconnect. [Blazor HTTP context guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/httpcontext?view=aspnetcore-10.0) · [Blazor security guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/?view=aspnetcore-10.0)

## Upload, ZIP and capacity

**Decision** — Use bounded request streaming with capped in-memory staging and the platform ZIP reader. Stage entries as logical source only. Measure bytes as read, and enforce actual expanded bytes, counts and text decoding before publishing.

**Rationale** — Stable snapshots support evidence and atomic rejection. Enforcing limits independently of client metadata keeps upload behavior predictable on a local host.

**Alternatives considered** — Disk extraction increases the lifecycle and filesystem surface. Unbounded buffering is incompatible with simultaneous staging and existing snapshots. [Blazor file upload guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/file-uploads?view=aspnetcore-10.0)

These are initial configurable defaults for the local pilot. Use binary MiB for byte limits.

| Boundary | Default |
| --- | --- |
| Upload batch | 10 MiB submitted file bytes, 20 MiB decoded input bytes across individual files and expanded archive content, 500 entries including directory records, 1 MiB per text file |
| Session and process retention | 40 MiB unique source bytes and 5 MiB derived-output bytes per session, 4 living sessions, 128 MiB combined charged payload across staging, retained state and active operations; one upload in progress per session |
| Lifecycle | 60 minutes idle; on app shutdown or explicit deletion; check expiry inline and sweep idle sessions for cleanup |
| Execution | One run per session, two global runs, 90 seconds total; 6 model requests and 16 tool attempts including rejected calls |
| Context and output | 12,000 estimated input tokens per request and 48,000 cumulative per run; maximum 2,000 output tokens per request and 8,000 cumulative. Reserve output before dispatch; count tool schemas, history, source and catalog context. Use JSON-escaped UTF-8 payload bytes plus 2,048 units for the fixed instruction and request envelope as a conservative input charge. Reject dispatch when either cap is exceeded and choose a deployment with headroom. |
| Tool output | List up to 100 paths per page; search up to 50 matches per page; read up to 150 lines. Cap each result at 16 KiB of serialized UTF-8 and disclose clipping. |
| Report | Stream on demand within the 5 MiB per-session report data allowance. Reject further result growth with a safe limit outcome while retaining previously accepted content. |

Reserve against the process cap before accepting staged or live data and charge retained data while it remains reachable. Separately bound metadata and output counts. The payload cap is a planning limit, independent of process resident memory. Measure real memory and provider latency with acceptance fixtures before tuning.

## Azure OpenAI and transfer policy

**Decision** — Use the Azure OpenAI .NET client behind an application-owned model port. Use explicit Azure CLI developer credentials via Azure Identity for the local pilot and a configured endpoint and deployment. Send stateless chat requests using only the needed excerpts after snapshot consent. Disable automatic retries for model calls in the baseline so wire requests share the same run budget. Keep deployment, identity and SDK details in the adapter.

**Rationale** — The adapter isolates provider behavior and makes offline behavioral tests possible. Explicit credentials avoid silently selecting a different account. Local cleanup and provider handling are separate.

**Alternatives considered** — Embedded keys add secret handling. Persistent provider-side conversation state adds retention and cleanup dependencies. Before using real source, verify the selected deployment region, capability and processing terms, including applicable abuse-monitoring and retention settings. Consent identifies the destination and discloses that local deletion applies to server-owned app data. [Azure OpenAI .NET SDK](https://learn.microsoft.com/en-us/dotnet/api/overview/azure/ai.openai-readme?view=azure-dotnet) · [Azure OpenAI data privacy](https://learn.microsoft.com/en-us/azure/foundry/responsible-ai/openai/data-privacy?view=foundry)

## Evidence, tests and export

**Decision** — Use NUnit in one test project, an ASP.NET Core test host for HTTP boundaries, deterministic model responses and a controllable clock. Pin an explicitly approved catalog version. Inspect rule eligibility and citations in application validation, then evaluate semantic grounding with known fixtures. Export UTF-8 Markdown with safe, literal rendering of source-derived content.

**Rationale** — Scripted responses make cancellations, scoped access, invalid evidence and failure recovery reproducible. Markdown is readable locally and diffable. Human evaluation checks meaning and usability beyond mechanical validation.

**Alternatives considered** — Live-only tests depend on provider variability. PDF would add renderer complexity to the first release. A raw model dump would bypass validation and expose unsupported claims.
