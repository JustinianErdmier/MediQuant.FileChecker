namespace FileAuditor.Models.Auditing;

/// <summary>One file index table a run audits: where it is and which columns to read.</summary>
/// <param name="Server">The SQL Server instance name.</param>
/// <param name="Database">The database name.</param>
/// <param name="Table">The table name, optionally schema-qualified.</param>
/// <param name="PathColumn">The name of the column holding file paths.</param>
/// <param name="IdColumn">The name of the optional ID column, empty when there is none.</param>
public sealed record IndexTarget(string Server, string Database, string Table, string PathColumn, string IdColumn)
{
    /// <summary>Gets the table's display name, <c>&lt;server&gt;/&lt;database&gt;.&lt;table&gt;</c>, each part trimmed, for reports, statuses and errors.</summary>
    public string DisplayName => $"{Server.Trim()}/{Database.Trim()}.{Table.Trim()}";

    /// <summary>Gets every table of every database, databases in list order and each database's tables in list order.</summary>
    /// <param name="settings">The settings to read.</param>
    /// <returns>One target per table; empty when no database has a table.</returns>
    public static IReadOnlyList<IndexTarget> All(AppSettings settings)
    {
        List<IndexTarget> targets = [];

        foreach (DatabaseSettings database in settings.Databases)
        {
            foreach (TableSettings table in database.Tables)
            {
                targets.Add(new IndexTarget(database.Server, database.Database, table.Table, table.PathColumn, table.IdColumn));
            }
        }

        return targets;
    }

    /// <summary>Gets the first table of the first database that has a table.</summary>
    /// <param name="settings">The settings to read.</param>
    /// <returns>The target, or a target of five empty strings when no database has a table.</returns>
    public static IndexTarget First(AppSettings settings)
    {
        foreach (DatabaseSettings database in settings.Databases)
        {
            if (database.Tables.Length > 0)
            {
                TableSettings table = database.Tables[0];

                return new IndexTarget(database.Server, database.Database, table.Table, table.PathColumn, table.IdColumn);
            }
        }

        return new IndexTarget(Server: "", Database: "", Table: "", PathColumn: "", IdColumn: "");
    }
}
