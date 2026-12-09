namespace FileAuditor.ViewModels.Main;

/// <summary>
///     One run of an audit in one direction, as the main window drives it: the window times the run and refreshes the Audit group on a timer, and the run supplies the
///     direction's progress, how it runs and how its outcome reads. It keeps the per-direction code out of <see cref="MainWindowViewModel" />.
/// </summary>
/// <param name="audit">The Audit group that shows this run.</param>
public abstract class AuditRun(AuditStatusBase audit)
{
    /// <summary>Gets the Audit group that shows this run.</summary>
    public AuditStatusBase Audit { get; } = audit;

    /// <summary>Gets the status-bar text for the phase the run is in.</summary>
    public abstract string Phase { get; }

    /// <summary>Gets the first line of the finished dialogue, which names the audit.</summary>
    public abstract string FinishedTitle { get; }

    /// <summary>Gets the figures line of the finished dialogue, as the Audit group shows the run's final figures.</summary>
    public abstract string FinishedFigures { get; }

    /// <summary>Refreshes the Audit group's statistics from the run's progress.</summary>
    /// <param name="elapsed">The time since the run started.</param>
    /// <param name="isFinished">Whether the run has ended.</param>
    public abstract void Update(TimeSpan elapsed, bool isFinished);

    /// <summary>Called once the Audit group has been reset and the run is about to start.</summary>
    public virtual void Begin()
    { }

    /// <summary>Runs the audit off the UI thread, so its continuations never queue behind the dispatcher.</summary>
    /// <param name="cancellationToken">Stops the run.</param>
    /// <returns>How the run ended: the final status for the status bar, an error message for a dialogue when the run failed, and any results-saving error.</returns>
    public async Task<RunOutcome> ExecuteAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(() => RunAsync(cancellationToken), CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return DescribeError(Error.Unexpected(code: "Audit.Unexpected", exception.Message));
        }
    }

    /// <summary>Runs the audit and describes how it ended.</summary>
    /// <param name="cancellationToken">Stops the run.</param>
    /// <returns>How the run ended, as <see cref="ExecuteAsync" /> returns it.</returns>
    protected abstract Task<RunOutcome> RunAsync(CancellationToken cancellationToken);

    /// <summary>Describes an audit that ended in an error.</summary>
    /// <param name="error">The first error returned.</param>
    /// <returns>The outcome: the final status and the message for the error dialogue (none when the user stopped the run before it began checking).</returns>
    protected static RunOutcome DescribeError(Error error)
    {
        if (error.Code is AuditErrors.StoppedBeforeCheckingCode)
        {
            return new RunOutcome("Stopped", null);
        }

        bool readFailed = error.Code is SqlErrors.QueryFailedCode or AuditErrors.ReadFailedCode;

        return new RunOutcome("Failed", readFailed ? $"The audit could not read the file index table:\n\n{error.Description}" : error.Description);
    }

    /// <summary>Describes an audit that wrote its report.</summary>
    /// <param name="result">How the run ended.</param>
    /// <param name="failureMessage">The failure message, used when the run failed part-way.</param>
    /// <returns>The outcome: the final status and the message for the error dialogue (none unless the run failed).</returns>
    protected static RunOutcome DescribeResult(AuditResultKinds result, string? failureMessage)
        => result switch
        {
            AuditResultKinds.Completed     => new RunOutcome("Completed", null),
            AuditResultKinds.StoppedByUser => new RunOutcome("Stopped", null),
            AuditResultKinds.Failed        => new RunOutcome("Failed", $"The audit failed part-way through:\n\n{failureMessage}\n\nThe report so far has been written."),
            var _                          => throw new UnreachableException()
        };
}
