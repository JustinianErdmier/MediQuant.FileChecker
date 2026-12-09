namespace FileAuditor.Services.Auditing;

/// <summary>Runs one audit: counts the rows of every table, streams them through a bounded channel to parallel file checks, then builds and writes the report.</summary>
public static class AuditRunner
{
    /// <summary>How many index rows can wait between the reader and the file checks before the reader pauses.</summary>
    private const int ChannelCapacity = 10_000;

    /// <summary>The most file checks that run at the same time.</summary>
    private const int MaxParallelism = 32;

    /// <summary>Runs the audit.</summary>
    /// <param name="request">The settings and report path.</param>
    /// <param name="progress">Receives the live statistics.</param>
    /// <param name="cancellationToken">Stops the run; whatever was checked is reported.</param>
    /// <returns>
    ///     The report that was written for a completed, stopped or mid-run failed audit; <c>Sql.PathColumnNotFound</c> or <c>Sql.PathColumnUnsupported</c> when the path column is
    ///     missing or is neither <c>nvarchar</c> nor <c>varchar</c> in any table (checked for every table before any row is read); a <c>Sql.QueryFailed</c> error when SQL Server
    ///     failed before any row was processed; <c>Audit.ReadFailed</c> when the row stream failed for another reason before any row was processed (both name the table);
    ///     <see cref="AuditErrors.StoppedBeforeChecking" /> when stopped while counting; or <c>Report.Unwritable</c> when the report could not be written.
    /// </returns>
    public static async Task<ErrorOr<AuditReport>> RunAsync(AuditRequest request, AuditProgress progress, CancellationToken cancellationToken)
    {
        AppSettings                settings   = request.Settings;
        DateTime                   startedUtc = DateTime.UtcNow;
        IReadOnlyList<IndexTarget> targets    = IndexTarget.All(settings);

        List<(string QuotedTable, string QuotedPathColumn)> quotedTargets = [];

        foreach (IndexTarget target in targets)
        {
            ErrorOr<(string QuotedTable, string QuotedPathColumn)> quoted = QueryBuilder.QuoteTarget(target.Table, target.PathColumn);

            if (quoted.IsError)
            {
                return quoted.Errors;
            }

            quotedTargets.Add(quoted.Value);
        }

        string[] connectionStrings = [.. targets.Select(target => ConnectionStrings.Build(target.Server, target.Database))];

        progress.Phase = "Counting files...";

        AuditQuery[] queries = new AuditQuery[targets.Count];
        long         total   = 0;

        try
        {
            // Every table's column type is settled before any row is counted, so a bad later table fails the run at once.
            for (int index = 0; index < targets.Count; index++)
            {
                IndexTarget target = targets[index];

                // Pre-flight's read, when it made one, so an unreachable server is not waited for twice.
                ErrorOr<(string TypeName, short MaxLength)?>? preflightRead = request.PathColumnTypes is { } reads && index < reads.Count ? reads[index] : null;

                ErrorOr<(string TypeName, short MaxLength)?> columnType = preflightRead
                                                                          ?? await IndexTableReader.ReadPathColumnTypeAsync(connectionStrings[index],
                                                                                                                            quotedTargets[index].QuotedTable,
                                                                                                                            quotedTargets[index].QuotedPathColumn,
                                                                                                                            cancellationToken);

                if (columnType.IsError)
                {
                    return WithTable(columnType.FirstError, target);
                }

                // The type check only; the Missing Files audit converts nothing.
                ErrorOr<string?> typeCheck = PathColumnType.Check(target.DisplayName, target.PathColumn, columnType.Value);

                if (typeCheck.IsError)
                {
                    return typeCheck.Errors;
                }

                ErrorOr<AuditQuery> built = QueryBuilder.Build(target.Table, target.PathColumn, target.IdColumn);

                if (built.IsError)
                {
                    return built.Errors;
                }

                queries[index] = built.Value;
            }

            for (int index = 0; index < targets.Count; index++)
            {
                ErrorOr<long> counted = await IndexTableReader.CountRowsAsync(connectionStrings[index], queries[index], cancellationToken);

                if (counted.IsError)
                {
                    return WithTable(counted.FirstError, targets[index]);
                }

                total += counted.Value;
            }
        }
        catch (OperationCanceledException)
        {
            return AuditErrors.StoppedBeforeChecking;
        }

        progress.SetTotal(total);

        FileChecker checker = new(settings.ReportEmptyFiles);

        ConcurrentBag<CheckResult> problems = [];

        // Written by the reader only (one thread); read after the reader has finished. A table without an ID column has no list of IDs.
        PathKeySet      seen            = new();
        long[]          emptyPathCounts = new long[targets.Count];
        List<string>?[] emptyPathIds    = [.. queries.Select(query => query.HasIdColumn ? new List<string>() : null)];

        Channel<(int TableIndex, IndexRow Row)> channel = Channel.CreateBounded<(int TableIndex, IndexRow Row)>(new BoundedChannelOptions(ChannelCapacity)
        {
            SingleWriter = true,
            FullMode     = BoundedChannelFullMode.Wait
        });

        // Cancelled by the caller's token, and by this method when the consumer dies, so the reader is never left blocked on a full channel.
        using CancellationTokenSource linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        ErrorOr<Success> readResult = Result.Success;

        // The table the reader is on, so a failure that is not a SQL error can still name it; written by the reader only, read after it has finished.
        int readingTable = 0;

        Task producer = Task.Run(async () =>
                                 {
                                     try
                                     {
                                         // ReSharper disable AccessToDisposedClosure
                                         for (int index = 0; index < targets.Count; index++)
                                         {
                                             int tableIndex = index;

                                             readingTable = index;

                                             progress.Phase = targets.Count is 1 ? "Checking files..." : $"Checking files (table {index + 1} of {targets.Count})...";

                                             ErrorOr<Success> tableResult = await IndexTableReader.ReadAsync(connectionStrings[index],
                                                                                                             queries[index],
                                                                                                             row => Classify(tableIndex,
                                                                                                                             row,
                                                                                                                             queries[tableIndex].HasIdColumn,
                                                                                                                             seen,
                                                                                                                             emptyPathCounts,
                                                                                                                             emptyPathIds,
                                                                                                                             progress,
                                                                                                                             channel.Writer,
                                                                                                                             linkedSource.Token),
                                                                                                             linkedSource.Token);

                                             // The first table that fails ends the run; the tables after it are not read.
                                             if (tableResult.IsError)
                                             {
                                                 readResult = WithTable(tableResult.FirstError, targets[tableIndex]);

                                                 break;
                                             }
                                         }

                                         // ReSharper restore AccessToDisposedClosure
                                     }
                                     finally
                                     {
                                         channel.Writer.TryComplete();
                                     }
                                 },
                                 CancellationToken.None);

        bool stopped = false;

        try
        {
            await Parallel.ForEachAsync(channel.Reader.ReadAllAsync(linkedSource.Token),
                                        new ParallelOptions
                                        {
                                            MaxDegreeOfParallelism = MaxParallelism,
                                            CancellationToken      = linkedSource.Token
                                        },
                                        (item, _) =>
                                        {
                                            // The reader has already excluded skip markers with the same SkipMarker test the checker uses, so a Skipped outcome cannot arrive.
                                            CheckResult result = checker.Check(item.Row) with { TableIndex = item.TableIndex };

                                            if (result.Outcome is not CheckOutcomes.Found)
                                            {
                                                problems.Add(result);
                                            }

                                            progress.Record(result.Outcome);

                                            return ValueTask.CompletedTask;
                                        });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            stopped = true;
        }
        catch
        {
            await linkedSource.CancelAsync();

            await Task.WhenAny(producer);

            throw;
        }

        try
        {
            await producer;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            stopped = true;
        }
        catch (Exception exception)
        {
            // Anything but a user stop, or a SQL error: report it like a mid-run SQL failure, keeping what was checked.
            readResult = WithTable(AuditErrors.ReadFailed(exception.Message), targets[readingTable]);
        }

        AuditResultKinds result         = AuditResultKinds.Completed;
        string?          failureMessage = null;

        if (stopped)
        {
            result = AuditResultKinds.StoppedByUser;
        }
        else if (readResult.IsError)
        {
            // Nothing read before the failure: report it as a plain error rather than as an empty run.
            if (progress.Distinct is 0
                && progress.RowsHandled is 0)
            {
                return readResult.Errors;
            }

            result         = AuditResultKinds.Failed;
            failureMessage = readResult.FirstError.Description;
        }

        progress.Phase = "Writing report...";

        // The reader and the checks have all ended, so the counters are final and agree with one another.
        RowCounts counts = new(progress.TotalRows, progress.Distinct, progress.Duplicates, progress.Skipped, progress.EmptyPaths);

        AuditedTable[] tables = [.. targets.Select((target, index) => new AuditedTable(target, emptyPathCounts[index], emptyPathIds[index]))];

        AuditReport report = new(settings,
                                 startedUtc,
                                 DateTime.UtcNow,
                                 result,
                                 failureMessage,
                                 counts,
                                 progress.Found,
                                 problems.ToArray(),
                                 tables);

        ErrorOr<Success> written = ReportWriter.Write(request.ReportPath.FullPath, ReportBuilder.Build(report));

        if (written.IsError)
        {
            return written.Errors;
        }

        return report;
    }

    /// <summary>Adds the table to an error, so a run over several tables says which one failed.</summary>
    /// <param name="error">The error; its code is kept.</param>
    /// <param name="target">The table that failed.</param>
    /// <returns>A failure with the same code and the message followed by a blank line and the table's full name.</returns>
    private static Error WithTable(Error error, IndexTarget target) => Error.Failure(error.Code, $"{error.Description}\n\nTable: {target.DisplayName}");

    /// <summary>Classifies one row as it is read and passes a new real path on to be checked.</summary>
    /// <remarks>
    ///     In this order: a skip marker is counted as Skipped; an empty path is counted for its table (and its ID kept when the table has an ID column); any other path is looked
    ///     up in <paramref name="seen" />, where a key of the same table seen before is a Duplicate and a new key is Distinct and written to the channel. Only the reader calls
    ///     this, one row at a time.
    /// </remarks>
    /// <param name="tableIndex">The position of the row's table in the run.</param>
    /// <param name="row">The row as read.</param>
    /// <param name="hasIdColumn">Whether the row's table has an ID column.</param>
    /// <param name="seen">The keys of the real paths seen so far, each hashed with its table.</param>
    /// <param name="emptyPathCounts">Receives the count of empty-path rows, one per table.</param>
    /// <param name="emptyPathIds">Receives the ID of each empty-path row, one list per table; <see langword="null" /> for a table with no ID column.</param>
    /// <param name="progress">Receives the counts.</param>
    /// <param name="writer">The channel that feeds the file checks.</param>
    /// <param name="cancellationToken">Stops the wait for room in the channel.</param>
    /// <returns>A task that ends when the row has been handled, which for a new real path is when it has a place in the channel.</returns>
    private static ValueTask Classify(int                                           tableIndex,
                                      IndexRow                                      row,
                                      bool                                          hasIdColumn,
                                      PathKeySet                                    seen,
                                      long[]                                        emptyPathCounts,
                                      List<string>?[]                               emptyPathIds,
                                      AuditProgress                                 progress,
                                      ChannelWriter<(int TableIndex, IndexRow Row)> writer,
                                      CancellationToken                             cancellationToken)
    {
        if (SkipMarker.IsSkipped(row.Path))
        {
            progress.AddSkipped();

            return ValueTask.CompletedTask;
        }

        if (string.IsNullOrWhiteSpace(row.Path))
        {
            emptyPathCounts[tableIndex]++;

            emptyPathIds[tableIndex]
                ?.Add(row.Id ?? string.Empty);

            progress.AddEmptyPath();

            return ValueTask.CompletedTask;
        }

        if (!seen.Add(tableIndex, row.Path, row.Id, hasIdColumn))
        {
            progress.AddDuplicate();

            return ValueTask.CompletedTask;
        }

        progress.AddDistinct();

        return writer.WriteAsync((tableIndex, row), cancellationToken);
    }
}
