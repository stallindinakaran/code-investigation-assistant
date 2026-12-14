# Development log

## 2026-12-13

Created the standards and specification foundation for owner review. Used the supplied private Copilot Instructions as the primary source and recorded unavailable references in the standards guide. Adapted the prototype's dependency direction and feature organization to a single-host design. Proposed language-neutral extensions are marked in the catalog. The first implementation milestone is upload and session isolation.

Foundation validation covers the catalog structure, document inventory and local Markdown links. Application build and tests apply after implementation begins.

## 2026-12-13 — Spec Kit foundation

Observed Git 2.50.1, system Python 3.9.6, .NET SDK 10.0.102 and Codex CLI
0.174.0. The workspace had no Git metadata. uv and Specify were absent from PATH.
The sandbox initially blocked DNS. With approved network access, installed
uv 0.13.15 with `UV_UNMANAGED_INSTALL=/private/tmp/code-investigation-spec-kit/bin`
and used `uv tool install --python 3.12 --from git+https://github.com/github/spec-kit.git@v1.5.0 specify-cli`
with task-local uv directories. Specify reported 1.5.0 on Python 3.12.16.
The tag resolved to commit `5e688358d1b016b4ea9ff0c06d463e0a526bdecf`.

Ran `specify init --here --integration codex --integration-options="--skills" --script sh --non-interactive`.
In the workspace, the CLI refused to merge into a nonempty directory.
Declined the interactive merge warning and ran the same noninteractive command
successfully in empty staging. Installed the generated .specify and .agents trees
without overwriting files. The protected .agents write used approved escalation.
The temporary CLI installation is available at
`/private/tmp/code-investigation-spec-kit/bin/specify`.

Read the installed constitution skill and resolved the scaffold with
`.specify/scripts/bash/resolve-template.sh constitution-template --json`.
No extension hook configuration was present. Applied the template and compared
the constitution with the generated spec, plan and tasks templates. The plan
has a Constitution Check. Future specs must explicitly require relevant
behavioral tests to satisfy the tasks template's test selection rule.
Preserved the earlier feature drafts. No application build or tests ran.

Codex discovers project skills from `.agents/skills`. Start a new Codex
session from the project root to load newly installed skills if the current
session's skill list is stale. The next feature command is `$speckit-specify`.

The public submission preserves standards provenance while the original attachment remains private.
