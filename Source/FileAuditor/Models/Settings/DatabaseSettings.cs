namespace FileAuditor.Models.Settings;

/// <summary>A SQL Server database and the file index tables to audit in it.</summary>
/// <param name="Server">The SQL Server instance name.</param>
/// <param name="Database">The database name.</param>
/// <param name="Tables">The file index tables of the database.</param>
public sealed record DatabaseSettings(string Server, string Database, TableSettings[] Tables);
