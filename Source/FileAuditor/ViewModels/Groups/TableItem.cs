namespace FileAuditor.ViewModels.Groups;

/// <summary>A table in the SQL Setup tab's Tables list: its name and the columns that hold its file paths and, optionally, its IDs.</summary>
public sealed partial class TableItem : ObservableObject
{
    /// <summary>Initialises a new instance.</summary>
    /// <param name="table">The table name, optionally schema-qualified.</param>
    /// <param name="pathColumn">The name of the column holding file paths.</param>
    /// <param name="idColumn">The name of the optional ID column, empty when there is none.</param>
    public TableItem(string table, string pathColumn, string idColumn)
    {
        Table      = table;
        PathColumn = pathColumn;
        IdColumn   = idColumn;
    }

    /// <summary>Gets or sets the name of the optional ID column, empty when there is none.</summary>
    [ ObservableProperty ]
    public partial string IdColumn { get; set; }

    /// <summary>Gets or sets the name of the column holding file paths.</summary>
    [ ObservableProperty ]
    public partial string PathColumn { get; set; }

    /// <summary>Gets or sets the table name, optionally schema-qualified.</summary>
    [ ObservableProperty ]
    public partial string Table { get; set; }

    /// <summary>Copies this row into a settings record.</summary>
    /// <returns>The table's settings.</returns>
    public TableSettings ToSettings() => new(Table, PathColumn, IdColumn);
}
