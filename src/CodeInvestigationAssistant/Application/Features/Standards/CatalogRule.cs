namespace CodeInvestigationAssistant.Application.Features.Standards;

internal sealed record CatalogRule(string Id, string Description, string Applicability, string Exceptions, string Requirement,
    string Provenance, string Category);
