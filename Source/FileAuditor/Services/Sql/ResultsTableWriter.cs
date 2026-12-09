namespace FileAuditor.Services.Sql;

/// <summary>Adds an audit's problem files to the results table of the database they came from, creating the schema and table first when they are missing.</summary>
public static class ResultsTableWriter
{
    /// <summary>How many rows go to SQL Server in one bulk copy.</summary>
    private const int BatchSize = 10_000;

    /// <summary>How long the preparation command and each batch may take, in seconds.</summary>
    private const int TimeoutSeconds = 120;

    /// <summary>The name of the column that holds when the audit ran, the only one that is not text.</summary>
    private const string AuditedUtcColumn = "AuditedUtc";

    /// <summary>The columns of the results table that the rows fill, in the order of a row's values; the row number is left to SQL Server.</summary>
    private static readonly string[] ColumnNames = [AuditedUtcColumn, "AuditDirection", "AuditStage", "SourceTable", "FileId", "FilePath", "Outcome"];

    /// <summary>
    ///     Creates the schema when it is missing, then the table when it is missing (an existing table is never altered), then takes an exclusive lock on the table until the
    ///     transaction ends. The lock is taken here because a command's cancellation interrupts a wait for it at once, whereas <see cref="SqlBulkCopy" /> only checks the token
    ///     between rows, so a Stop would otherwise not be noticed while the copy waits on another session's lock.
    /// </summary>
    private const string PrepareSql = """
                                     IF SCHEMA_ID(N'_DMS_') IS NULL EXEC (N'CREATE SCHEMA [_DMS_];');
                                     IF OBJECT_ID(N'[_DMS_].[FileAuditResults]', N'U') IS NULL
                                     CREATE TABLE [_DMS_].[FileAuditResults]
                                     (
                                         [ResultId]       bigint IDENTITY (1, 1) NOT NULL CONSTRAINT [PK_FileAuditResults] PRIMARY KEY,
                                         [AuditedUtc]     datetimeoffset(0)      NOT NULL,
                                         [AuditDirection] nvarchar(20)           NOT NULL,
                                         [AuditStage]     nvarchar(20)           NULL,
                                         [SourceTable]    nvarchar(300)          NOT NULL,
                                         [FileId]         nvarchar(max)          NULL,
                                         [FilePath]       nvarchar(max)          NULL,
                                         [Outcome]        nvarchar(100)          NOT NULL
                                     );
                                     SELECT TOP (1) 1 FROM [_DMS_].[FileAuditResults] WITH (TABLOCKX, HOLDLOCK);
                                     """;

    /// <summary>Writes one database's rows in one transaction, so the database gets all of them or none.</summary>
    /// <param name="results">The database and its rows.</param>
    /// <param name="cancellationToken">
    ///     Cancels the write, which rolls back; cancellation surfaces as <see cref="OperationCanceledException" />. The commit itself is not cancelled.
    /// </param>
    /// <returns>Success, or <c>Sql.QueryFailed</c> with the failure's message, for a SQL Server error or any other failure (a table of another shape included).</returns>
    public static async Task<ErrorOr<Success>> WriteAsync(DatabaseResults results, CancellationToken cancellationToken)
    {
        try
        {
            await using SqlConnection connection = new(ConnectionStrings.Build(results.Server, results.Database));

            await connection.OpenAsync(cancellationToken);

            // Disposed without a commit, the transaction rolls back.
            await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

            await using SqlCommand command = new(PrepareSql, connection, transaction)
            {
                CommandTimeout = TimeoutSeconds
            };

            await using (cancellationToken.Register(command.Cancel))
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            using SqlBulkCopy bulkCopy = new(connection, SqlBulkCopyOptions.Default, transaction)
            {
                DestinationTableName = "[_DMS_].[FileAuditResults]",
                BulkCopyTimeout      = TimeoutSeconds
            };

            foreach (string column in ColumnNames)
            {
                bulkCopy.ColumnMappings.Add(column, column);
            }

            for (int start = 0; start < results.Rows.Count; start += BatchSize)
            {
                // One batch at a time, so a very long list is never copied whole.
                using DataTable batch = ToTable(results.Rows, start, Math.Min(BatchSize, results.Rows.Count - start));

                await bulkCopy.WriteToServerAsync(batch, cancellationToken);
            }

            // A Stop during the last batch rolls back rather than commits.
            cancellationToken.ThrowIfCancellationRequested();

            // Not cancellable, so a Stop cannot leave the commit half asked for.
            await transaction.CommitAsync(CancellationToken.None);

            return Result.Success;
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            // Whatever SqlClient raised for the cancelled operation is the cancellation it is.
            throw new OperationCanceledException(cancellationToken);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return SqlErrors.QueryFailed(exception.Message);
        }
    }

    /// <summary>Copies a run of rows into a table shaped like the results table.</summary>
    /// <param name="rows">All of the database's rows.</param>
    /// <param name="start">The position of the first row to copy.</param>
    /// <param name="count">How many rows to copy.</param>
    /// <returns>The table, which the caller disposes.</returns>
    private static DataTable ToTable(IReadOnlyList<ResultRow> rows, int start, int count)
    {
        DataTable table = new();

        foreach (string column in ColumnNames)
        {
            table.Columns.Add(column, column == AuditedUtcColumn ? typeof(DateTimeOffset) : typeof(string));
        }

        for (int index = start; index < start + count; index++)
        {
            ResultRow row = rows[index];

            table.Rows.Add(row.AuditedUtc,
                           row.AuditDirection,
                           (object?)row.AuditStage ?? DBNull.Value,
                           row.SourceTable,
                           (object?)row.FileId ?? DBNull.Value,
                           (object?)row.FilePath ?? DBNull.Value,
                           row.Outcome);
        }

        return table;
    }
}