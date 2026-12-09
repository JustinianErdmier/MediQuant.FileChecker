namespace FileAuditor.ViewModels.Groups;

/// <summary>A database in the SQL Setup tab's Databases list: its server and name, and the tables listed under it.</summary>
public sealed partial class DatabaseItem : ObservableObject
{
    /// <summary>Initialises a new instance with no tables.</summary>
    /// <param name="server">The SQL Server instance name.</param>
    /// <param name="database">The database name.</param>
    public DatabaseItem(string server, string database)
    {
        Server   = server;
        Database = database;
    }

    /// <summary>Gets or sets the database name.</summary>
    [ ObservableProperty ]
    [ NotifyPropertyChangedFor(nameof(DisplayName)) ]
    public partial string Database { get; set; }

    /// <summary>Gets the name the database goes by in headers and messages: the server and the database, separated by a slash.</summary>
    public string DisplayName => $"{Server}/{Database}";

    /// <summary>Gets or sets the SQL Server instance name.</summary>
    [ ObservableProperty ]
    [ NotifyPropertyChangedFor(nameof(DisplayName)) ]
    public partial string Server { get; set; }

    /// <summary>Gets the tables of the database, in the order listed.</summary>
    public ObservableCollection<TableItem> Tables { get; } = [];

    /// <summary>Copies this row and its tables into a settings record.</summary>
    /// <returns>The database's settings.</returns>
    public DatabaseSettings ToSettings() => new(Server, Database, [.. Tables.Select(table => table.ToSettings())]);
}
