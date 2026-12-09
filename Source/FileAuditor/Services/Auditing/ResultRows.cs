namespace FileAuditor.Services.Auditing;

/// <summary>Turns a finished audit's report into the rows of the results table.</summary>
public static class ResultRows
{
    /// <summary>The direction every row of a Missing Files audit carries.</summary>
    private const string MissingFilesDirection = "Missing Files";

    /// <summary>The prefix of the outcome of a missing file, with an em dash (U+2014).</summary>
    private const string MissingPrefix = "Missing \u2014 ";

    /// <summary>The prefix of the outcome of an unverified file, with an em dash (U+2014).</summary>
    private const string UnverifiedPrefix = "Unverified \u2014 ";

    /// <summary>Builds the rows of every database that has a problem file.</summary>
    /// <param name="report">The finished audit.</param>
    /// <returns>
    ///     One entry per database with at least one row, databases in run order and each database's rows table by table in run order. Two tables are in the same database when
    ///     their server and database, trimmed, match ignoring case.
    /// </returns>
    public static IReadOnlyList<DatabaseResults> Build(AuditReport report)
    {
        // The run's start with offset zero and its fraction of a second cut off, as the report shows it; SQL Server would round the fraction.
        long           ticks     = report.StartedUtc.Ticks - report.StartedUtc.Ticks % TimeSpan.TicksPerSecond;
        DateTimeOffset auditedAt = new(ticks, TimeSpan.Zero);
        string?        stage     = report.Settings.UseCustomReportLocation ? null : ReportFormat.StageLabel(report.Settings.AuditStage);

        List<(string Server, string Database, List<ResultRow> Rows)> databases = [];

        for (int index = 0; index < report.Tables.Count; index++)
        {
            AuditedTable table  = report.Tables[index];
            IndexTarget  target = table.Target;
            string       server = target.Server.Trim();
            string       name   = target.Database.Trim();
            string       source = target.Table.Trim();

            List<ResultRow> rows = [];

            // Sorted as the report sorts a group, so the rows do not depend on the order the checks finished in.
            IEnumerable<CheckResult> problems = report.Problems.Where(result => result.TableIndex == index)
                                                      .OrderBy(result => result.Outcome)
                                                      .ThenBy(result => result.Row.Path, StringComparer.OrdinalIgnoreCase)
                                                      .ThenBy(result => result.Row.Path, StringComparer.Ordinal)
                                                      .ThenBy(result => result.Row.Id ?? string.Empty, StringComparer.Ordinal);

            foreach (CheckResult problem in problems)
            {
                rows.Add(new ResultRow(auditedAt, MissingFilesDirection, stage, source, problem.Row.Id, problem.Row.Path, OutcomeText(problem.Outcome)));
            }

            if (table.EmptyPathIds is not null)
            {
                foreach (string? id in table.EmptyPathIds)
                {
                    rows.Add(new ResultRow(auditedAt, MissingFilesDirection, stage, source, id, FilePath: null, OutcomeText(CheckOutcomes.UnverifiedPathEmpty)));
                }
            }

            if (rows.Count is 0)
            {
                continue;
            }

            int position = databases.FindIndex(database => string.Equals(database.Server, server, StringComparison.OrdinalIgnoreCase)
                                                           && string.Equals(database.Database, name, StringComparison.OrdinalIgnoreCase));

            if (position < 0)
            {
                databases.Add((server, name, rows));
            }
            else
            {
                databases[position].Rows.AddRange(rows);
            }
        }

        return [.. databases.Select(database => new DatabaseResults(database.Server, database.Database, database.Rows))];
    }

    /// <summary>Gets the text of an outcome: the report's group, headed by whether the file is missing or unverified.</summary>
    /// <param name="outcome">The outcome of a problem file.</param>
    /// <returns>The text, such as <c>Missing — Does not exist</c>.</returns>
    private static string OutcomeText(CheckOutcomes outcome)
    {
        string prefix = outcome is CheckOutcomes.MissingEmpty or CheckOutcomes.MissingDoesNotExist ? MissingPrefix : UnverifiedPrefix;

        return prefix + ReportBuilder.GroupTitle(outcome);
    }
}