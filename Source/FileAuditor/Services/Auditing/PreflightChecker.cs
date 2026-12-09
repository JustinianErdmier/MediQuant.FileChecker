namespace FileAuditor.Services.Auditing;

/// <summary>
///     The checks that run when Start is pressed, before the run starts. They touch the database only for the one path column type lookup behind the varchar warning. Each failure
///     or declined confirmation is explained in a dialogue.
/// </summary>
/// <param name="dialogues">Shows the errors and confirmations.</param>
/// <param name="projectSettingsService">Remembers which warnings were answered Continue this session.</param>
public sealed class PreflightChecker(DialogueService dialogues, ProjectSettingsService projectSettingsService)
{
    /// <summary>The longest the varchar warning's type lookup may take; past it the warning is skipped and the run's own check decides.</summary>
    private static readonly TimeSpan VarcharLookupTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     Runs the checks in order: the database list (empty databases, missing names, identifiers), the two reports' custom names, the Unindexed direction's folders and file
    ///     types, custom file name, custom location form, report folder, existing report, then the varchar path column warning (last, and only for the columns not yet answered).
    /// </summary>
    /// <param name="settings">The settings to audit with.</param>
    /// <param name="direction">The audit direction, which decides the report file name.</param>
    /// <returns>
    ///     The resolved report path, with the path column type when the varchar check read it, when the run may start; <see langword="null" /> when a check failed or the user
    ///     declined (the user has been told).
    /// </returns>
    public async Task<PreflightResult?> RunAsync(AppSettings settings, AuditDirections direction)
    {
        string? listProblem = FindDatabaseListProblem(settings.Databases);

        if (listProblem is not null)
        {
            await dialogues.ShowErrorAsync(listProblem);

            return null;
        }

        switch (settings.UseCustomReportLocation)
        {
            case false when !ReportPathResolver.IsSingleFolderName(settings.ProjectFolder.Trim()):
                await dialogues.ShowErrorAsync("The project folder must be a single folder name, not a path, and must not contain characters that are not allowed:\n"
                                               + settings.ProjectFolder.Trim());

                return null;

            // Both tabs write into the one custom location, so equal names would have the reports overwrite each other.
            case true when string.Equals(settings.MissingCustomFileName.Trim(), settings.UnindexedCustomFileName.Trim(), StringComparison.OrdinalIgnoreCase):
            {
                string name = ReportPathResolver.Resolve(settings, direction)
                                                .FileName;

                await dialogues.ShowErrorAsync($"Both reports would have the same file name:\n{PathText.Breakable(name)}\n\nGive each tab's report its own name.");

                return null;
            }
        }

        if (direction is AuditDirections.Unindexed
            && !await CheckUnindexedInputsAsync(settings))
        {
            return null;
        }

        ReportPath report = ReportPathResolver.Resolve(settings, direction);

        if (report.IsCustom)
        {
            if (report.FileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                await dialogues.ShowErrorAsync($"The report file name contains characters that are not allowed:\n{report.FileName}");

                return null;
            }

            if (!Path.IsPathFullyQualified(report.Directory))
            {
                await dialogues.ShowErrorAsync("The report location must be a full path, such as C:\\Reports or \\\\server\\share\\Reports:\n"
                                               + PathText.Breakable(report.Directory));

                return null;
            }
        }

        // The report folder may be on a slow or disconnected drive, so none of these probes run on the UI thread.
        if (!await Task.Run(() => Directory.Exists(report.Directory)))
        {
            if (!report.IsCustom)
            {
                await dialogues.ShowErrorAsync($"The report folder does not exist:\n{PathText.Breakable(report.Directory)}");

                return null;
            }

            if (!await dialogues.ConfirmAsync($"The report folder does not exist:\n{PathText.Breakable(report.Directory)}\n\nDo you want to create it?",
                                              confirmText: "_Create Folder"))
            {
                return null;
            }

            string? failure = await Task.Run(() => TryCreateFolder(report.Directory));

            if (failure is not null)
            {
                await dialogues.ShowErrorAsync($"The report folder could not be created:\n{PathText.Breakable(report.Directory)}\n\n{failure}");

                return null;
            }
        }

        // Better to learn now that the folder is read-only than after the whole table has been checked.
        ErrorOr<Success> writable = await Task.Run(() => ProbeWritable(report));

        if (writable.IsError)
        {
            await dialogues.ShowErrorAsync(writable.FirstError.Description);

            return null;
        }

        if (await Task.Run(() => File.Exists(report.FullPath)))
        {
            // An existing read-only report would pass the folder probe but fail at the final move, after the whole table had been checked.
            if (await Task.Run(() => IsReadOnly(report.FullPath)))
            {
                await dialogues.ShowErrorAsync(ReportErrors.ReadOnly(report.FullPath)
                                                           .Description);

                return null;
            }

            if (!await dialogues.ConfirmAsync($"The report already exists:\n{PathText.Breakable(report.FullPath)}\n\nDo you want to overwrite it?", confirmText: "_Overwrite"))
            {
                return null;
            }
        }

        // Last, so a Start that would fail for another reason never reaches the database. The Unindexed run reads only its first table, so only that one is looked up for it.
        IReadOnlyList<IndexTarget> targets = direction is AuditDirections.Missing ? IndexTarget.All(settings) : [IndexTarget.First(settings)];

        (bool proceed, ErrorOr<(string TypeName, short MaxLength)?>?[] reads) = await ConfirmVarcharAsync(targets);

        return proceed ? new PreflightResult(report, reads) : null;
    }

    /// <summary>
    ///     Warns once before <c>varchar</c> path columns are audited, listing every one whose warning was not already answered Continue. The types of the unanswered tables are
    ///     read here, together, the one place pre-flight touches the database. A failed read shows nothing here: it is handed to the run, which reports it.
    /// </summary>
    /// <param name="targets">The tables the run will read, in order.</param>
    /// <returns>
    ///     Whether to proceed (<see langword="false" /> only for Cancel), and per table (aligned with <paramref name="targets" />) the read's result for the run to use;
    ///     <see langword="null" /> where no read was made or it did not finish (cancelled, or an exception), so the run reads that type itself.
    /// </returns>
    private async Task<(bool Proceed, ErrorOr<(string TypeName, short MaxLength)?>?[] Reads)> ConfirmVarcharAsync(IReadOnlyList<IndexTarget> targets)
    {
        ErrorOr<(string TypeName, short MaxLength)?>?[] reads = new ErrorOr<(string TypeName, short MaxLength)?>?[targets.Count];

        // One timeout shared by every lookup, so tables on an unreachable server cost one wait together, not one each.
        using CancellationTokenSource timeout = new(VarcharLookupTimeout);

        Task[] lookups = new Task[targets.Count];

        for (int index = 0; index < targets.Count; index++)
        {
            int          slot   = index;
            IndexTarget  target = targets[index];

            lookups[slot] = projectSettingsService.VarcharConfirmed.Contains(VarcharKey(target))
                                ? Task.CompletedTask
                                : Task.Run(async () => reads[slot] = await TryReadTypeAsync(target, timeout.Token));
        }

        await Task.WhenAll(lookups);

        List<(IndexTarget Target, string Type)> warned = [];

        for (int index = 0; index < targets.Count; index++)
        {
            // A failed read (an unreachable server, say) or a missing column goes to the run, which reports it exactly as before without connecting again.
            if (reads[index] is not { IsError: false, Value: { } found })
            {
                continue;
            }

            ErrorOr<string?> typeCheck = PathColumnType.Check(targets[index].DisplayName, targets[index].PathColumn, found);

            // Null is nvarchar; an error is a refused type, which the run reports.
            if (!typeCheck.IsError
                && typeCheck.Value is not null)
            {
                warned.Add((targets[index], PathColumnType.Format(found.TypeName, found.MaxLength)));
            }
        }

        if (warned.Count is 0)
        {
            return (true, reads);
        }

        if (!await dialogues.ConfirmAsync(BuildVarcharMessage(warned), confirmText: "_Continue"))
        {
            return (false, new ErrorOr<(string TypeName, short MaxLength)?>?[targets.Count]);
        }

        foreach ((IndexTarget target, _) in warned)
        {
            projectSettingsService.VarcharConfirmed.Add(VarcharKey(target));
        }

        return (true, reads);
    }

    /// <summary>Reads one table's path column type. Its own failure or cancellation leaves it null, without touching the other tables' lookups.</summary>
    /// <param name="target">The table.</param>
    /// <param name="cancellationToken">The shared lookup timeout.</param>
    /// <returns>The read's result; <see langword="null" /> when the names do not quote, or the read did not finish, so the run reads the type itself.</returns>
    private static async Task<ErrorOr<(string TypeName, short MaxLength)?>?> TryReadTypeAsync(IndexTarget target, CancellationToken cancellationToken)
    {
        try
        {
            ErrorOr<(string QuotedTable, string QuotedPathColumn)> quoted = QueryBuilder.QuoteTarget(target.Table, target.PathColumn);

            if (quoted.IsError)
            {
                return null;
            }

            // Off the UI thread: opening a connection does some work synchronously (name resolution, authentication) before its first await, as the runs also allow for. The
            // lookup has no command timeout of its own, so a blocked one is cancelled by the timeout; the run then reads the type itself.
            return await Task.Run(() => IndexTableReader.ReadPathColumnTypeAsync(ConnectionStrings.Build(target.Server, target.Database),
                                                                                 quoted.Value.QuotedTable,
                                                                                 quoted.Value.QuotedPathColumn,
                                                                                 cancellationToken),
                                  cancellationToken);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The run reads the type itself and reports any failure. A bug in this block is hidden here too, by design: the warning is a courtesy and must never stop a Start.
            return null;
        }
    }

    /// <summary>Builds the varchar warning: today's text for one column, a table of columns for several.</summary>
    /// <param name="warned">The tables with a varchar path column, and the column's type text.</param>
    /// <returns>The message to confirm.</returns>
    private static string BuildVarcharMessage(IReadOnlyList<(IndexTarget Target, string Type)> warned)
    {
        const string advice = "The File Auditor prefers {0}. A varchar column may have changed some characters in its paths when they were stored. "
                              + "See \"varchar Path Columns\" in the user guide.";

        if (warned.Count is 1)
        {
            return $"The path column '{warned[0].Target.PathColumn.Trim()}' is {warned[0].Type}.\n" + string.Format(advice, "an nvarchar column") + "\n\nDo you want to continue?";
        }

        int nameWidth   = warned.Max(item => item.Target.DisplayName.Length);
        int columnWidth = warned.Max(item => item.Target.PathColumn.Trim().Length);

        // The dialogue's font is proportional, so the padding lines the columns up only roughly.
        IEnumerable<string> lines = warned.Select(item => item.Target.DisplayName.PadRight(nameWidth)
                                                          + ReportFormat.ColumnGap
                                                          + item.Target.PathColumn.Trim().PadRight(columnWidth)
                                                          + ReportFormat.ColumnGap
                                                          + item.Type);

        return "The path columns of these tables are varchar:\n" + string.Join(separator: '\n', lines) + "\n\n" + string.Format(advice, "nvarchar columns")
               + "\n\nDo you want to continue?";
    }

    /// <summary>Gets the key a table's varchar answer is remembered by: server, database, table and path column, each trimmed, lower-cased.</summary>
    /// <param name="target">The table.</param>
    /// <returns>The key.</returns>
    private static string VarcharKey(IndexTarget target)
    {
        return string.Join(separator: '\n', target.Server.Trim(), target.Database.Trim(), target.Table.Trim(), target.PathColumn.Trim())
                     .ToLowerInvariant();
    }
    /// <summary>Checks the unindexed-files inputs: the folders first, then the two file type lists, then the three type warnings.</summary>
    /// <param name="settings">The settings to audit with.</param>
    /// <returns><see langword="true" /> when the audit may start; <see langword="false" /> when a check failed or the user declined (the user has been told).</returns>
    private async Task<bool> CheckUnindexedInputsAsync(AppSettings settings)
    {
        ScanFolder[] folders = settings.ScanFolders;

        if (folders.Length is 0)
        {
            await dialogues.ShowErrorAsync(message: "Add at least one folder to check.");

            return false;
        }

        // The folders may be on slow or disconnected shares, so they are probed off the UI thread.
        string? folderProblem = await Task.Run(() => FindFolderProblem(folders));

        if (folderProblem is not null)
        {
            await dialogues.ShowErrorAsync(folderProblem);

            return false;
        }

        // The Edit dialogues only accept valid entries, so an invalid one can come only from a project file edited by hand.
        ErrorOr<string[]> include = FileTypeList.Parse(string.Join(separator: ' ', settings.FileTypes));

        ErrorOr<string[]> exclude = FileTypeList.Parse(string.Join(separator: ' ', settings.ExcludeTypes));

        if (include.IsError
            || exclude.IsError)
        {
            await dialogues.ShowErrorAsync((include.IsError ? include : exclude).FirstError.Description);

            return false;
        }

        if (include.Value.Length is 0)
        {
            await dialogues.ShowErrorAsync(message: "Add at least one file type.");

            return false;
        }

        string? excludeEverything = exclude.Value.FirstOrDefault(entry => new FileTypePattern(entry).MatchesEverything);

        if (excludeEverything is null)
        {
            return await ConfirmTypeWarningsAsync(include.Value, exclude.Value);
        }

        await dialogues.ShowErrorAsync($"The Exclude list contains {excludeEverything}, which matches every file, so nothing would be checked. Remove it to run the audit.");

        return false;
    }

    /// <summary>Asks the user to confirm each type-list oddity that has not already been confirmed this session: a type that matches every file, and a type in both lists.</summary>
    /// <param name="include">The normalised File types entries.</param>
    /// <param name="exclude">The normalised Exclude entries.</param>
    /// <returns><see langword="true" /> when every needed confirmation was given; <see langword="false" /> when the user declined one.</returns>
    private async Task<bool> ConfirmTypeWarningsAsync(string[] include, string[] exclude)
    {
        string? matchAllEntry = include.FirstOrDefault(entry => new FileTypePattern(entry).MatchesEverything);

        if (matchAllEntry is not null
            && include.Length > 1
            && !projectSettingsService.RedundantTypesConfirmed)
        {
            if (!await dialogues.ConfirmAsync($"File types contains {matchAllEntry}, which matches every file, so the other file types are redundant.\n\nDo you want to continue?",
                                              confirmText: "_Continue"))
            {
                return false;
            }

            projectSettingsService.RedundantTypesConfirmed = true;
        }

        if (matchAllEntry is not null
            && exclude.Length > 0
            && !projectSettingsService.ExcludedTypesConfirmed)
        {
            if (!await
                     dialogues.ConfirmAsync($"File types contains {matchAllEntry}, which matches every file, so every file will be checked except the excluded types."
                                            + "\n\nDo you want to continue?",
                                            confirmText: "_Continue"))
            {
                return false;
            }

            projectSettingsService.ExcludedTypesConfirmed = true;
        }

        string[] inBothLists = [.. include.Intersect(exclude, StringComparer.Ordinal)];

        if (inBothLists.Length <= 0
            || projectSettingsService.OverlapConfirmed)
        {
            return true;
        }

        string entries = string.Join(separator: ' ', inBothLists);

        if (!await dialogues.ConfirmAsync($"These types are in both File types and Exclude, so they will not be checked:\n{entries}\n\nDo you want to continue?",
                                          confirmText: "_Continue"))
        {
            return false;
        }

        projectSettingsService.OverlapConfirmed = true;

        return true;
    }

    /// <summary>
    ///     Finds the first problem with the database list: a database with no tables, one with no server or database name, then a table whose identifiers are refused.
    /// </summary>
    /// <param name="databases">The databases and tables to audit.</param>
    /// <returns>The message to show, or <see langword="null" /> when every database and table is usable.</returns>
    private static string? FindDatabaseListProblem(DatabaseSettings[] databases)
    {
        if (databases.Length is 0)
        {
            return "Add a database and a table on the SQL Setup tab.";
        }

        foreach (DatabaseSettings database in databases)
        {
            if (database.Tables.Length is 0)
            {
                return $"The database '{TrimmedName(database)}' has no tables. Add a table to it or remove it.";
            }
        }

        foreach (DatabaseSettings database in databases)
        {
            if (database.Server.Trim().Length is 0
                || database.Database.Trim().Length is 0)
            {
                return $"A database in the list has no server or no database name: '{TrimmedName(database)}'.";
            }
        }

        foreach (DatabaseSettings database in databases)
        {
            foreach (TableSettings table in database.Tables)
            {
                ErrorOr<AuditQuery> query = QueryBuilder.Build(table.Table, table.PathColumn, table.IdColumn);

                if (query.IsError)
                {
                    return $"{query.FirstError.Description}\n\nDatabase: {TrimmedName(database)}\nTable: {table.Table.Trim()}";
                }
            }
        }

        return null;
    }

    /// <summary>Gets a database's server and name, trimmed, separated by a slash. It trims because hand-edited values may carry spaces.</summary>
    /// <param name="database">The database.</param>
    /// <returns>The text to show in a message.</returns>
    private static string TrimmedName(DatabaseSettings database)
    {
        return $"{database.Server.Trim()}/{database.Database.Trim()}";
    }

    /// <summary>Finds the first problem with the folder list.</summary>
    /// <param name="folders">The folders the unindexed-files audit checks.</param>
    /// <returns>The message to show, or <see langword="null" /> when every folder is a full path that exists and none is listed twice.</returns>
    private static string? FindFolderProblem(IReadOnlyList<ScanFolder> folders)
    {
        foreach (ScanFolder folder in folders)
        {
            if (!Path.IsPathFullyQualified(folder.Path))
            {
                return $"This folder is not a full path:\n{PathText.Breakable(folder.Path)}";
            }

            if (!Directory.Exists(folder.Path))
            {
                return $"This folder does not exist:\n{PathText.Breakable(folder.Path)}";
            }
        }

        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

        return (from folder in folders
                where !seen.Add(FolderWalker.NormaliseFolder(folder.Path))
                select $"This folder is listed twice:\n{PathText.Breakable(folder.Path)}").FirstOrDefault();
    }

    /// <summary>Creates and immediately removes the temporary file that <see cref="ReportWriter" /> uses, so the probe leaves nothing behind.</summary>
    /// <param name="report">The report whose folder is probed.</param>
    /// <returns>Success, or the error that says the folder cannot be written to.</returns>
    private static ErrorOr<Success> ProbeWritable(ReportPath report)
    {
        try
        {
            using FileStream probe = new(report.FullPath + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);

            return Result.Success;
        }
        catch (Exception exception) when (exception is IOException
                                                       or UnauthorizedAccessException
                                                       or ArgumentException
                                                       or NotSupportedException)
        {
            return ReportErrors.FolderNotWritable(report.Directory, exception.Message);
        }
    }

    /// <summary>Determines whether a file is marked read-only.</summary>
    /// <param name="path">The full path of the file.</param>
    /// <returns><see langword="true" /> when the file is read-only; <see langword="false" /> when it is not or its attributes cannot be read.</returns>
    private static bool IsReadOnly(string path)
    {
        try
        {
            return File.GetAttributes(path)
                       .HasFlag(FileAttributes.ReadOnly);
        }
        catch (Exception exception) when (exception is IOException
                                                       or UnauthorizedAccessException
                                                       or ArgumentException
                                                       or NotSupportedException)
        {
            // Unreadable attributes are not proof of a read-only file; the write operation itself will report any real failure.
            return false;
        }
    }

    /// <summary>Creates a folder, and any missing folders above it.</summary>
    /// <param name="folder">The full path of the folder.</param>
    /// <returns><see langword="null" /> when the folder was created; otherwise what went wrong.</returns>
    private static string? TryCreateFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);

            return null;
        }
        catch (Exception exception) when (exception is IOException
                                                       or UnauthorizedAccessException
                                                       or ArgumentException
                                                       or NotSupportedException)
        {
            return exception.Message;
        }
    }
}
