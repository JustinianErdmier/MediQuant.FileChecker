namespace FileAuditor.Models.Settings;

/// <summary>
///     A database as it is written in a project file. Each member is named like its JSON key and is nullable, because a hand-edited or damaged file can hold
///     <see langword="null" /> for any of them or leave it out.
/// </summary>
public sealed record ProjectFileDatabase
{
    /// <summary>Gets the database name.</summary>
    public string? Database { get; init; }

    /// <summary>Gets the SQL Server instance name.</summary>
    public string? Server { get; init; }

    /// <summary>Gets the file index tables of the database.</summary>
    public ProjectFileTable?[]? Tables { get; init; }
}
