namespace FileAuditor.Models.Auditing;

/// <summary>The one file index table a run audits: where it is and which columns to read.</summary>
/// <param name="Server">The SQL Server instance name.</param>
/// <param name="Database">The database name.</param>
/// <param name="Table">The table name, optionally schema-qualified.</param>
/// <param name="PathColumn">The name of the column holding file paths.</param>
/// <param name="IdColumn">The name of the optional ID column, empty when there is none.</param>
public sealed record IndexTarget(string Server, string Database, string Table, string PathColumn, string IdColumn)
{
    /// <summary>Gets the name the table goes by in messages: the server, the database and the table.</summary>
    public string DisplayName => $"{Server}/{Database}.{Table}";

    /// <summary>Gets the first table of the first database that has a table.</summary>
    /// <param name="settings">The settings to read.</param>
    /// <returns>The target, or one of five empty strings when no database has a table.</returns>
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
