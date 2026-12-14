using System.Runtime.CompilerServices;
using System.Security.Claims;
using CodeInvestigationAssistant.Application.Features.Reports;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Application.Features.Uploads;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace CodeInvestigationAssistant.Infrastructure.Sessions;

internal static class BrowserEndpoints
{
    #region Endpoint Methods

    /// <summary>Represents the method that accepts a streamed multipart upload for the authenticated browser.</summary>
    public static async Task<IResult> UploadAsync(HttpContext context, Guid sessionId, IAcceptUploadBatchHandler handler,
        IAntiforgery antiforgery, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        var owner = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (owner is null)
            return Results.NotFound();

        try
        {
            // A header token keeps antiforgery validation from buffering the multipart form.
            if (!context.Request.Headers.ContainsKey("RequestVerificationToken"))
                return Results.BadRequest("Upload authorization could not be verified.");
            await antiforgery.ValidateRequestAsync(context);
            if (!MediaTypeHeaderValue.TryParse(context.Request.ContentType, out var media) ||
                !string.Equals(media.MediaType.Value, "multipart/form-data", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest("Submit a multipart upload.");
            var boundary = HeaderUtilities.RemoveQuotes(media.Boundary).Value;
            if (string.IsNullOrWhiteSpace(boundary) || boundary.Length > 128)
                return Results.BadRequest("Invalid multipart upload.");

            var reader = new MultipartReader(boundary, context.Request.Body) { BodyLengthLimit = InvestigationLimits.SubmittedBytes };
            var snapshot = await handler.AcceptAsync(owner, sessionId, ReadPartsAsync(reader, cancellationToken), cancellationToken);
            return Results.Json(new { snapshotId = snapshot.Id });
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest("Upload authorization could not be verified.");
        }
        catch (InvestigationException exception)
        {
            return Results.BadRequest(exception.Message);
        }
        catch (OperationCanceledException)
        {
            return Results.BadRequest("Upload was cancelled.");
        }
    }

    /// <summary>Represents the method that downloads an authorized report as a private attachment.</summary>
    public static IResult Export(HttpContext context, Guid sessionId, Guid snapshotId, IExportReportHandler handler)
    {
        context.Response.Headers.CacheControl = "no-store";
        var owner = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (owner is null)
            return Results.NotFound();
        try
        {
            return Results.File(handler.Export(owner, sessionId, snapshotId), "text/markdown; charset=utf-8", "investigation.md");
        }
        catch (InvestigationException exception)
        {
            return Results.NotFound(exception.Message);
        }
    }

    /// <summary>Represents the method that enumerates multipart file streams without buffering form data to disk.</summary>
    private static async IAsyncEnumerable<UploadPart> ReadPartsAsync(MultipartReader reader,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (await reader.ReadNextSectionAsync(cancellationToken) is { } section)
        {
            if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition) ||
                !string.Equals(disposition.DispositionType.Value, "form-data", StringComparison.OrdinalIgnoreCase))
                throw new InvestigationException("Invalid multipart source entry.");
            var filename = HeaderUtilities.RemoveQuotes(disposition.FileNameStar.HasValue ? disposition.FileNameStar : disposition.FileName).Value;
            if (string.IsNullOrWhiteSpace(filename))
                throw new InvestigationException("Each upload entry must be a named file.");
            yield return new UploadPart(filename, section.Body);
        }
    }

    #endregion
}
