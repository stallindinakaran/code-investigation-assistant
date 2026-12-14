# Interaction and boundary contracts

| Boundary | Input and result | Enforcement |
| --- | --- | --- |
| Session and reconnect (FR-002) | Browser ownership proof plus session handle. Returns active state or a generic unavailable result. | Validate ownership at HTTP, circuit and application boundaries. Reconnect resolves proof from the authenticated browser context. |
| Upload (FR-001/002) | Same-origin multipart upload of individual files or ZIPs. Returns accepted snapshot and inventory or safe batch error. | Use antiforgery on state-changing HTTP requests and bounded streaming. Validate before publishing. Inspect ZIP content in memory. |
| Consent and run (FR-003/005/011/013) | Snapshot, consent for the displayed destination and optional follow-up question. Returns a run state and validated result when available. | Establish consent before any transmission. Recheck live ownership and budget before each call. Treat uploaded text and provider responses as data. |
| Activity (FR-006) | Active or completed run with actual actions and outcomes. | Read-only ownership check. Passive updates leave the idle deadline unchanged. |
| Export (FR-010/011) | Authorized download of an accepted report as UTF-8 Markdown. | Attachment with a server-selected safe filename and no-store response. Escape source-derived Markdown and raw HTML, render evidence as literal code, and sanitize browser rendering. |

## Model tool contracts (FR-004)

Bind the current snapshot and session on the server. Tool arguments never supply an owner, host path or alternate session.

| Operation | Inputs | Output |
| --- | --- | --- |
| List | Optional scoped continuation | Bounded logical paths and continuation or completion status. |
| Search | Non-empty literal text and optional scoped continuation | Bounded matches with path and one-based line range, plus truncation status and continuation when available. |
| Read | Logical path and one-based inclusive start and end | Exact lines from that snapshot within the range cap, or a safe validation error. |

An opaque continuation is scoped to both snapshot and query. Validate file identity, range, quoted content, pinned rule ID and contextual eligibility before publishing findings. The structured response distinguishes observations, inferences, missing context and suggestions. Unsupported claims are omitted or presented as insufficient context. Tool calls return bounded data and never execute uploaded source. Scope-limited results must not be represented as an exhaustive search.

## Outcomes

Normal work reports pending, running, succeeded, limited, failed or cancelled. Return recoverable user messages for invalid upload, missing consent, unavailable session, invalid tool arguments, budget limits, provider errors, invalid output and export failure. Preserve prior validated material on a failed follow-up. Keep diagnostic logs to safe event codes, timing, counts and correlation IDs.
