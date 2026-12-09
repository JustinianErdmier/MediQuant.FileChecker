namespace FileAuditor.ViewModels.Main;

/// <summary>A run of the missing-files audit.</summary>
/// <param name="audit">The Missing Files tab's Audit group.</param>
/// <param name="request">The settings and report path.</param>
public sealed class MissingAuditRun(AuditViewModel audit, AuditRequest request) : AuditRun(audit)
{
    /// <summary>The live counters of this run.</summary>
    private readonly AuditProgress _progress = new()
    {
        Phase = "Counting files..."
    };

    /// <inheritdoc />
    public override string Phase => _progress.Phase;

    /// <inheritdoc />
    public override string FinishedTitle => "The Missing Files audit has finished.";

    /// <inheritdoc />
    public override string FinishedFigures => $"Missing: {audit.Missing}    Unverified: {audit.Unverified}";

    /// <inheritdoc />
    public override void Update(TimeSpan elapsed, bool isFinished) => audit.Update(_progress, elapsed, isFinished);

    /// <inheritdoc />
    protected override async Task<RunOutcome> RunAsync(CancellationToken cancellationToken)
    {
        ErrorOr<AuditReport> outcome = await AuditRunner.RunAsync(request, _progress, cancellationToken);

        if (outcome.IsError)
        {
            return DescribeError(outcome.FirstError);
        }

        AuditReport report    = outcome.Value;
        RunOutcome  described = DescribeResult(report.Result, report.FailureMessage);

        // Only a completed run saves: the results table has no column to tell a part-way run's rows from a complete run's.
        if (report.Result is not AuditResultKinds.Completed)
        {
            return described;
        }

        return described with
        {
            SaveError = await SaveResultsAsync(report, cancellationToken)
        };
    }

    /// <summary>Adds the report's problem files to the results table of each database they came from, trying every database even when one fails.</summary>
    /// <param name="report">The completed audit.</param>
    /// <param name="cancellationToken">Stops the saving; the database being written rolls back and the ones not yet written are skipped.</param>
    /// <returns>
    ///     The message for the dialogue naming the databases that could not be saved; <see langword="null" /> when all were saved, when there was nothing to save or when the
    ///     saving was stopped.
    /// </returns>
    private async Task<string?> SaveResultsAsync(AuditReport report, CancellationToken cancellationToken)
    {
        IReadOnlyList<DatabaseResults> databases;

        try
        {
            databases = ResultRows.Build(report);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The report is written and the run is complete; a failure to build the rows is a failure to save, not of the run.
            return $"The audit's results could not be saved:\n\n{exception.Message}\n\nThe audit report was written and is complete.";
        }

        if (databases.Count is 0)
        {
            return null;
        }

        _progress.Phase = "Saving results...";

        List<string> failures = [];

        try
        {
            foreach (DatabaseResults results in databases)
            {
                ErrorOr<Success> written = await ResultsTableWriter.WriteAsync(results, cancellationToken);

                if (written.IsError)
                {
                    failures.Add($"{results.DisplayName}\n{written.FirstError.Description}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The user asked for the stop, so a failure before it is not worth a dialogue.
            return null;
        }

        if (failures.Count is 0)
        {
            return null;
        }

        return $"The audit's results could not be saved to the results table of:\n\n{string.Join(separator: "\n\n", failures)}\n\nThe audit report was written and is complete.";
    }
}
