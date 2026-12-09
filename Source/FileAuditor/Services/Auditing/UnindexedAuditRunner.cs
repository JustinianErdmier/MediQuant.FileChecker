namespace FileAuditor.Services.Auditing;

/// <summary>Runs one unindexed-files audit: loads the index paths as hashes, walks the folders checking each file as it is found, then writes the report.</summary>
public static class UnindexedAuditRunner
{
    /// <summary>Runs the audit.</summary>
    /// <param name="request">The settings and report path.</param>
    /// <param name="progress">Receives the live statistics.</param>
    /// <param name="cancellationToken">Stops the run; once the walk has started, whatever was found is reported.</param>
    /// <returns>
    ///     The report that was written for a completed or stopped audit; a <c>Sql.PathColumnNotFound</c> or <c>Sql.PathColumnUnsupported</c> error when the path column is
    ///     missing or is neither <c>nvarchar</c> nor <c>varchar</c>; a SQL error when loading the index failed; <see cref="AuditErrors.StoppedBeforeChecking" /> when
    ///     stopped while the index was loading; or <c>Report.Unwritable</c> when the report could not be written.
    /// </returns>
    public static async Task<ErrorOr<UnindexedReport>> RunAsync(AuditRequest request, UnindexedProgress progress, CancellationToken cancellationToken)
    {
        AppSettings settings   = request.Settings;
        DateTime    startedUtc = DateTime.UtcNow;
        IndexTarget target     = IndexTarget.First(settings);

        // Each folder is made canonical once, and the same list goes to the index query and to the walk, so both see the same prefixes whatever the user typed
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

        ErrorOr<(string QuotedTable, string QuotedPathColumn)> quoted = QueryBuilder.QuoteTarget(target.Table, target.PathColumn);

        if (quoted.IsError)
        {
            return quoted.Errors;
        }

        progress.Phase = "Loading the index...";

        IndexPathSet     paths = new();
        ErrorOr<Success> loaded;

        try
        {
            string connectionString = ConnectionStrings.Build(target.Server, target.Database);

            // Pre-flight's read, when it made one, so an unreachable server is not waited for twice.
            ErrorOr<(string TypeName, short MaxLength)?> columnType = request.PathColumnTypes?.FirstOrDefault()
                                                                      ?? await IndexTableReader.ReadPathColumnTypeAsync(connectionString,
                                                                                                                        quoted.Value.QuotedTable,
                                                                                                                        quoted.Value.QuotedPathColumn,
                                                                                                                        cancellationToken);

            if (columnType.IsError)
            {
                return columnType.Errors;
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

            loaded = await IndexTableReader.ReadPathsAsync(connectionString, built.Value,
                                                          path =>
                                                          {
                                                              if (paths.Add(path))
                                                              {
                                                                  progress.RecordIndexPath();
                                                              }
                                                          },
                                                          cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return AuditErrors.StoppedBeforeChecking;
        }

        if (loaded.IsError)
        {
            return loaded.Errors;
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
