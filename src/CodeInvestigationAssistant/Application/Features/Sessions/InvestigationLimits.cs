namespace CodeInvestigationAssistant.Application.Features.Sessions;

internal static class InvestigationLimits
{
    public const int MiB = 1024 * 1024;
    public const int SubmittedBytes = 10 * MiB;
    public const int ExpandedBytes = 20 * MiB;
    public const int FileBytes = MiB;
    public const int Entries = 500;
    public const int SessionSourceBytes = 40 * MiB;
    public const int SessionReportBytes = 5 * MiB;
    public const int ProcessBytes = 128 * MiB;
    public const int SessionCount = 4;
    public const int ConcurrentRuns = 2;
    public const int ModelRequests = 6;
    public const int ToolAttempts = 16;
    public const int ToolBytes = 16 * 1024;
    public const int ContextPerRequest = 12000;
    public const int ContextPerRun = 48000;
    public const int OutputPerRequest = 2000;
    public const int OutputPerRun = 8000;
    public static TimeSpan IdleTimeout { get; } = TimeSpan.FromHours(1);
    public static TimeSpan RunTimeout { get; } = TimeSpan.FromSeconds(90);
}
