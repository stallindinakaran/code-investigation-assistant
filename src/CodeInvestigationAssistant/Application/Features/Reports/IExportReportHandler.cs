namespace CodeInvestigationAssistant.Application.Features.Reports;

internal interface IExportReportHandler
{
    byte[] Export(string owner, Guid sessionId, Guid snapshotId);
}
