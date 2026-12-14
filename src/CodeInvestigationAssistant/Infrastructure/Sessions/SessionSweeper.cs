using CodeInvestigationAssistant.Application.Features.Sessions;

namespace CodeInvestigationAssistant.Infrastructure.Sessions;

internal sealed class SessionSweeper : BackgroundService
{
    #region Member Variables

    /// <summary>Represents the <see cref="ISessionStore"/> that owns session state.</summary>
    private readonly ISessionStore _sessions;

    #endregion

    #region Constructors

    /// <param name="sessions">The <see cref="ISessionStore"/> that represents the investigation store.</param>
    public SessionSweeper(ISessionStore sessions)
    {
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
    }

    #endregion

    #region Lifecycle Methods

    /// <summary>Represents the method that expires idle sessions and closes them at host shutdown.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                _sessions.Sweep();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutdown.
        }
        finally
        {
            _sessions.CloseAll();
        }
    }

    #endregion
}
