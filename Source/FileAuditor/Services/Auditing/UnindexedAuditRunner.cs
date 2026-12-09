namespace FileAuditor.Services.Auditing;

/// <summary>
///     Runs one unindexed-files audit: loads the index paths of every listed table into one set of hashes, walks the folders checking each file as it is found, then writes
///     the report. A file is unindexed only when no table holds its path.
/// </summary>
public static class UnindexedAuditRunner
{
    /// <summary>Runs the audit.</summary>
    /// <param name="request">The settings and report path.</param>
    /// <param name="progress">Receives the live statistics.</param>
    /// <param name="cancellationToken">Stops the run; once the walk has started, whatever was found is reported.</param>
    /// <returns>
    ///     The report that was written for a completed or stopped audit; a <c>Sql.PathColumnNotFound</c> or <c>Sql.PathColumnUnsupported</c> error when the path column of any
    ///     table is missing or is neither <c>nvarchar</c> nor <c>varchar</c> (checked for every table before any path is read); a SQL error naming the table when reading its
    ///     column type or its paths failed, after which the tables that follow are not read; <c>Audit.ReadFailed</c> naming the table when reading its paths failed for a reason
    ///     that is not a SQL error (a dropped connection, an I/O fault); <see cref="AuditErrors.StoppedBeforeChecking" /> when stopped while the index was loading; or
    ///     <c>Report.Unwritable</c> when the report could not be written.
    /// </returns>
    public static async Task<ErrorOr<UnindexedReport>> RunAsync(AuditRequest request, UnindexedProgress progress, CancellationToken cancellationToken)
    {
        AppSettings                settings   = request.Settings;
        DateTime                   startedUtc = DateTime.UtcNow;
        IReadOnlyList<IndexTarget> targets    = IndexTarget.All(settings);

        // Each folder is made canonical once, and the same list goes to the index queries and to the walk, so both see the same prefixes whatever the user typed
        // (`U:/A/./B`, a trailing separator, other letter case). The report still names each folder as it was entered.
        ScanFolder[] folders =
        [
            .. settings.ScanFolders.Select(folder => folder with
            {
                Path = FolderWalker.NormaliseFolder(folder.Path)
            })
        ];

        Dictionary<string, string> entered = new(StringComparer.OrdinalIgnoreCase);

        foreach (ScanFolder folder in settings.ScanFolders)
        {
            entered.TryAdd(FolderWalker.NormaliseFolder(folder.Path), folder.Path);
        }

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

        progress.Phase = "Loading the index...";

        PathQuery[]  queries = new PathQuery[targets.Count];
        IndexPathSet paths   = new();

        try
        {
            // Every table's column type is settled and its query built before any path is read, so a bad later table fails the run at once.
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
                    return SqlErrors.WithTable(columnType.FirstError, target);
                }

                ErrorOr<string?> convertTo = PathColumnType.Check(target.DisplayName, target.PathColumn, columnType.Value);

                if (convertTo.IsError)
                {
                    return convertTo.Errors;
                }

                ErrorOr<PathQuery> built = QueryBuilder.BuildPaths(target.Table,
                                                                   target.PathColumn,
                                                                   [.. folders.Select(folder => folder.Path)],
                                                                   convertTo.Value);

                if (built.IsError)
                {
                    return built.Errors;
                }

                queries[index] = built.Value;
            }

            for (int index = 0; index < targets.Count; index++)
            {
                progress.Phase = targets.Count is 1 ? "Loading the index..." : $"Loading the index (table {index + 1} of {targets.Count})...";

                ErrorOr<Success> loaded;

                try
                {
                    loaded = await IndexTableReader.ReadPathsAsync(connectionStrings[index],
                                                                   queries[index],
                                                                   path =>
                                                                   {
                                                                       if (paths.Add(path))
                                                                       {
                                                                           progress.RecordIndexPath();
                                                                       }
                                                                   },
                                                                   cancellationToken);
                }
                catch (Exception exception) when (exception is not OutOfMemoryException && !cancellationToken.IsCancellationRequested)
                {
                    // A failure that is not a SQL error (a dropped connection, an I/O fault): reported like one, naming the table, as the indexed audit does.
                    loaded = SqlErrors.WithTable(AuditErrors.ReadFailed(exception.Message), targets[index]);
                }

                // The first table that fails ends the run; the tables after it are not read.
                if (loaded.IsError)
                {
                    return SqlErrors.WithTable(loaded.FirstError, targets[index]);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return AuditErrors.StoppedBeforeChecking;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return AuditErrors.StoppedBeforeChecking;
        }

        progress.Phase = "Checking files...";

        progress.StartScan();

        FileTypeFilter filter = new(settings.FileTypes, settings.ExcludeTypes);

        ConcurrentBag<ScannedFile> unindexed = [];

        ConcurrentBag<UnverifiedFolder> unverified = [];

        // The walker returns normally when stopped, so a stop is told apart by the token afterwards. An exception from a callback is a bug and surfaces as one.
        await FolderWalker.WalkAsync(folders,
                                     filter,
                                     walked =>
                                     {
                                         ScannedFile file = walked with
                                         {
                                             InputFolder = entered.GetValueOrDefault(walked.InputFolder, walked.InputFolder)
                                         };

                                         if (paths.Contains(file.Path))
                                         {
                                             progress.Record(indexed: true);
                                         }
                                         else
                                         {
                                             unindexed.Add(file);
                                             progress.Record(indexed: false);
                                         }
                                     },
                                     folder =>
                                     {
                                         unverified.Add(folder);
                                         progress.RecordUnverified();
                                     },
                                     progress.RecordExcluded,
                                     cancellationToken);

        progress.StopScan();

        AuditResultKinds result = cancellationToken.IsCancellationRequested
                                      ? AuditResultKinds.StoppedByUser
                                      : AuditResultKinds.Completed;

        progress.Phase = "Writing report...";

        UnindexedReport report = new(settings,
                                     startedUtc,
                                     DateTime.UtcNow,
                                     result,
                                     [.. unindexed],
                                     [.. unverified],
                                     progress.TotalFiles,
                                     progress.Indexed,
                                     progress.Excluded,
                                     progress.IndexPaths);

        ErrorOr<Success> written = ReportWriter.Write(request.ReportPath.FullPath, UnindexedReportBuilder.Build(report));

        if (written.IsError)
        {
            return written.Errors;
        }

        return report;
    }
}
