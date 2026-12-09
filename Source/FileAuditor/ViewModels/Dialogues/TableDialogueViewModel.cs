namespace FileAuditor.ViewModels.Dialogues;

/// <summary>The content of the Add Table and Edit Table dialogues: the table and its path and ID columns.</summary>
public sealed partial class TableDialogueViewModel : ObservableObject
{
    /// <summary>The other tables of the database, which this one must not repeat.</summary>
    private readonly IReadOnlyList<TableSettings> _others;

    /// <summary>Initialises a new instance with placeholder content, for the XAML designer.</summary>
    public TableDialogueViewModel()
        : this(title: "Add Table", databaseName: "KDCSQL15/InterimBJC_Soarian_DocStorage", current: null, others: [])
    { }

    /// <summary>Initialises a new instance.</summary>
    /// <param name="title">The window title.</param>
    /// <param name="databaseName">The name of the database the table belongs to, shown as the heading of the group.</param>
    /// <param name="current">The table being edited, or <see langword="null" /> when one is being added.</param>
    /// <param name="others">The other tables of the database, never the one being edited.</param>
    public TableDialogueViewModel(string title, string databaseName, TableSettings? current, IReadOnlyList<TableSettings> others)
    {
        Title        = title;
        DatabaseName = databaseName;
        Table        = current?.Table ?? string.Empty;
        PathColumn   = current?.PathColumn ?? string.Empty;
        IdColumn     = current?.IdColumn ?? string.Empty;

        _others = others;
    }

    /// <summary>Gets the window title.</summary>
    public string Title { get; }

    /// <summary>Gets the name of the database the table belongs to.</summary>
    public string DatabaseName { get; }

    /// <summary>Gets or sets the table name, optionally schema-qualified.</summary>
    [ ObservableProperty ]
    public partial string Table { get; set; }

    /// <summary>Gets or sets the name of the column holding file paths.</summary>
    [ ObservableProperty ]
    public partial string PathColumn { get; set; }

    /// <summary>Gets or sets the name of the optional ID column.</summary>
    [ ObservableProperty ]
    public partial string IdColumn { get; set; }

    /// <summary>Checks the entry: the required fields filled, every name well formed, and the table not already in the database.</summary>
    /// <returns>The trimmed table, or the first check that failed.</returns>
    public ErrorOr<TableSettings> Validate()
    {
        string table      = Table.Trim();
        string pathColumn = PathColumn.Trim();
        string idColumn   = IdColumn.Trim();

        if (table is [])
        {
            return SetupErrors.Required(SetupFields.Table, label: "Table:");
        }

        if (pathColumn is [])
        {
            return SetupErrors.Required(SetupFields.PathColumn, label: "Path column:");
        }

        ErrorOr<AuditQuery> query = QueryBuilder.Build(table, pathColumn, idColumn);

        if (query.IsError)
        {
            return SetupErrors.ForField(query.FirstError, WrongField(table, pathColumn));
        }

        string key = DuplicateKey(table);

        return _others.Any(other => DuplicateKey(other.Table) == key) ? SetupErrors.DuplicateTable() : new TableSettings(table, pathColumn, idColumn);
    }

    /// <summary>Finds which name <see cref="QueryBuilder.Build" /> refused: the table, then the path column, and otherwise the ID column.</summary>
    /// <param name="table">The trimmed table name.</param>
    /// <param name="pathColumn">The trimmed path column name.</param>
    /// <returns>The field to focus.</returns>
    private static SetupFields WrongField(string table, string pathColumn)
    {
        if (SqlIdentifier.ParseMultipart(table, maxParts: 2).IsError)
        {
            return SetupFields.Table;
        }

        return SqlIdentifier.ParseMultipart(pathColumn, maxParts: 1).IsError ? SetupFields.PathColumn : SetupFields.IdColumn;
    }

    /// <summary>Builds the key two table names are compared by: their unquoted parts joined by a dot, in lower case, so that <c>[dbo].[X]</c> and <c>dbo.x</c> match.</summary>
    /// <param name="table">The table name.</param>
    /// <returns>The key; the trimmed lower-case name itself when it is malformed.</returns>
    private static string DuplicateKey(string table)
    {
        ErrorOr<IReadOnlyList<string>> parts = SqlIdentifier.ParseMultipart(table, maxParts: 2);

        return (parts.IsError ? table.Trim() : string.Join(separator: '.', parts.Value)).ToLowerInvariant();
    }
}
