namespace FileAuditor.Models.Settings;

/// <summary>
///     A file index table as it is written in a project file. Each member is named like its JSON key and is nullable, because a hand-edited or damaged file can hold
///     <see langword="null" /> for any of them or leave it out.
/// </summary>
public sealed record ProjectFileTable
{
    /// <summary>Gets the name of the optional ID column.</summary>
    public string? IdColumn { get; init; }

    /// <summary>Gets the name of the column holding file paths.</summary>
    public string? PathColumn { get; init; }

    /// <summary>Gets the table name, optionally schema-qualified.</summary>
    public string? Table { get; init; }
}
