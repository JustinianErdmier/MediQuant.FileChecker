namespace FileAuditor.Models.Settings;

/// <summary>A file index table of a database, and the columns that hold its file paths.</summary>
/// <param name="Table">The table name, optionally schema-qualified.</param>
/// <param name="PathColumn">The name of the column holding file paths.</param>
/// <param name="IdColumn">The name of the optional ID column, empty when there is none.</param>
public sealed record TableSettings(string Table, string PathColumn, string IdColumn);
