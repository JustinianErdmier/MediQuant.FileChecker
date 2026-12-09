namespace FileAuditor.Common.Errors;

/// <summary>The expected failures of talking to SQL Server.</summary>
public static class SqlErrors
{
    /// <summary>The code of the error returned by <see cref="QueryFailed" />.</summary>
    public const string QueryFailedCode = "Sql.QueryFailed";

    /// <summary>The code of the error returned by <see cref="PathColumnUnsupported" />.</summary>
    public const string PathColumnUnsupportedCode = "Sql.PathColumnUnsupported";

    /// <summary>The code of the error returned by <see cref="PathColumnNotFound" />.</summary>
    public const string PathColumnNotFoundCode = "Sql.PathColumnNotFound";

    /// <summary>Creates the error for a query that SQL Server could not run or that failed part-way.</summary>
    /// <param name="message">The message reported by SQL Server.</param>
    /// <returns>A failure error with code <c>Sql.QueryFailed</c>.</returns>
    public static Error QueryFailed(string message) => Error.Failure(QueryFailedCode, message);

    /// <summary>Creates the error for a path column whose type is neither <c>nvarchar</c> nor <c>varchar</c>.</summary>
    /// <param name="column">The path column, as the user typed it.</param>
    /// <param name="table">The table's display name, <c>&lt;server&gt;/&lt;database&gt;.&lt;table&gt;</c>.</param>
    /// <param name="type">The column's type, formatted for display (for example <c>char(10)</c>).</param>
    /// <returns>A validation error with code <c>Sql.PathColumnUnsupported</c>.</returns>
    public static Error PathColumnUnsupported(string column, string table, string type)
        => Error.Validation(PathColumnUnsupportedCode, $"The path column '{column}' of '{table}' is {type}. The File Auditor expects an nvarchar or varchar column.");

    /// <summary>Creates the error for a path column that cannot be found in the table (or a table that cannot be found).</summary>
    /// <param name="column">The path column, as the user typed it.</param>
    /// <param name="table">The table's display name, <c>&lt;server&gt;/&lt;database&gt;.&lt;table&gt;</c>.</param>
    /// <returns>A validation error with code <c>Sql.PathColumnNotFound</c>.</returns>
    public static Error PathColumnNotFound(string column, string table)
        => Error.Validation(PathColumnNotFoundCode, $"The path column '{column}' was not found in '{table}'.");
}
