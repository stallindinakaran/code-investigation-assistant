# Code Investigation Assistant

Follow the [project constitution](.specify/memory/constitution.md) and apply
the [canonical standards catalog](standards/rules.json) to development. Its
[reader guide](standards/README.md) defines applicability and provenance.
Check C# documentation conventions against the catalog and constitution.
Use the [source mapping](docs/standards-source-mapping.md) when interpreting
a rule. Proposed generalizations require owner review before runtime activation.

Use the installed Spec Kit skills in order. Invoke `$speckit-specify`,
`$speckit-clarify`, `$speckit-plan`, `$speckit-tasks` and `$speckit-analyze`
before `$speckit-implement`. Record validation evidence after implementation.
Relevant behavioral tests must appear in feature acceptance criteria and tasks.

The earlier draft under `specs/001-code-investigation/` is preserved for reference.
Create the active specification through Spec Kit after the foundation review.
