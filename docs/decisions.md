# Architecture decisions

All entries are proposals for owner review.

| Decision | Reason and tradeoff |
| --- | --- |
| One Blazor server host plus a test project | Direct use-case calls and a single deployment keep the first version small. Use namespace checks and review to maintain separation within the assembly. |
| Feature-led use cases and explicit composition | Commands handle writes and queries handle reads. Purpose-built service ports keep model, storage and UI details outside orchestration. |
| Volatile server-owned session snapshots | Stable evidence and simple cleanup fit the initial scope. Restart loses sessions and capacity is bounded by host resources. |
| Server-owned tool loop and report validation | A finite loop and scoped tools make access and activity observable. Semantic accuracy still needs evaluation. |
| Versioned catalog and Markdown report | Catalog pinning enables reproducible rule selection. Markdown gives owners a portable review artifact and needs safe rendering of untrusted text. |

## Open decisions

- Session identity, reconnect and deployment access policy.
- Supported languages and text encodings, upload and resource caps, session retention and export limits.
- Azure deployment, authentication, provider data handling and allowed source classification.
- Approval of generalized rules and evaluation thresholds for grounded answers and findings.
- Confirmation of Markdown and selection of the test framework.

## Spec Kit foundation review

The constitution is the governing project artifact. Earlier feature drafts are
retained as historical input pending the first Spec Kit specification. Confirm
session and storage ownership, component and project boundaries, concurrency
limits, provider setup, test framework and review evaluation criteria at the
appropriate specification or planning checkpoint. Generalized catalog rules
and constitutional ratification remain pending owner review.
