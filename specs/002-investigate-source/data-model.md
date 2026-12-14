# Data model

| Entity | Fields and relationships | Rules |
| --- | --- | --- |
| Browser ownership proof | Random opaque token in a secure browser-session cookie, with server-side association. | Separate from the investigation handle. Trusted only after verification. A new browser session has no prior ownership. |
| Session | Opaque ID, owner binding, last authorized reviewer action, closure state, snapshots and run slots. | Close on 60 minutes idle, deletion or shutdown. Passive polling and background work do not refresh the idle window. Reconnect re-verifies proof. |
| Upload batch | Request identity, candidate entries, measured input bytes and expanded bytes, reservation. | Stage with quotas. Publish the entire new snapshot atomically after validation. Reject duplicates within the batch and against existing paths. Prior snapshots remain immutable. |
| Source snapshot | Snapshot ID, session ID, unique logical paths, normalized UTF-8 text and line index. | Keep paths as data. Normalize newline sequences consistently. Reject ambiguous path aliases. Reuse unchanged immutable text across successive snapshots. |
| Provider consent | Owner binding, session ID, snapshot ID, provider destination identity, timestamp. | New snapshot or destination needs a new confirmation. Verify before every provider call. Dismissal leaves source local. |
| Investigation run | Run ID, snapshot ID, prior accepted answers for that snapshot, pinned catalog version, deadline, counters, status and cancellation. | One active run per session. Reserve global capacity before starting. Terminal states are succeeded, limited, failed or cancelled. Release capacity on every path. |
| Activity and evidence | Run ID, actual operation, status, bounded scope, truncation and evidence references made available to the model. | Record actual actions. A denied or failed call contributes no readable evidence. Keep source-derived metadata in session state rather than operational logs. |
| Catalog and finding | Approved rule ID/version, applicability, class, obligation, severity, evidence ranges, impact, recommendation and missing context. | Obligation comes from the rule. Exclude process rules and unapproved generalizations. Check excerpt and range against evidence shown to the run. |
| Accepted report | Snapshot scope, validated initial answer and follow-ups, findings, limitations, standards version, run status and activity. | Compose an immutable export view for each download. Failed follow-ups preserve previously validated content and have a visible terminal outcome. |

Session closure and result publication must share an ownership and liveness check so a late model result cannot recreate closed state. Cancellation flows to uploads, searches and provider calls. Clear references and release reservations as work unwinds. A completed download is the reviewer's copy.

Upload path identity uses slash-normalized relative paths with Unicode NFC and case-insensitive comparison for portable collision detection. Reject rooted paths, parent segments, empty segments, control characters and path aliases. Archive directory records may be ignored after path validation. Require regular text file entries, verify declared limits against actual bytes read, and publish no state until the full batch passes.
