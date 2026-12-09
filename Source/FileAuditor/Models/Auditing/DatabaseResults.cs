namespace FileAuditor.Models.Auditing;

/// <summary>The rows of one audited database, to be written to the results table in that database.</summary>
/// <param name="Server">The SQL Server instance name.</param>
/// <param name="Database">The database name.</param>
/// <param name="Rows">The rows, table by table in run order.</param>
public sealed record DatabaseResults(string Server, string Database, IReadOnlyList<ResultRow> Rows)
{
    /// <summary>Gets the database's display name, <c>&lt;server&gt;/&lt;database&gt;</c>, each part trimmed, for errors.</summary>
    public string DisplayName => $"{Server.Trim()}/{Database.Trim()}";
}