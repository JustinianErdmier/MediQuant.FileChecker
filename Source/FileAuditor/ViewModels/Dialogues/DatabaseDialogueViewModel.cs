namespace FileAuditor.ViewModels.Dialogues;

/// <summary>The content of the Add Database and Edit Database dialogues: the server and the database name.</summary>
public sealed partial class DatabaseDialogueViewModel : ObservableObject
{
    /// <summary>The other databases of the list, which this one must not repeat.</summary>
    private readonly IReadOnlyList<DatabaseSettings> _others;

    /// <summary>Initialises a new instance with placeholder content, for the XAML designer.</summary>
    public DatabaseDialogueViewModel()
        : this(title: "Add Database", current: null, AppSettings.Default.Databases)
    { }

    /// <summary>Initialises a new instance.</summary>
    /// <param name="title">The window title.</param>
    /// <param name="current">The database being edited, or <see langword="null" /> when one is being added.</param>
    /// <param name="others">The other databases of the list, never the one being edited.</param>
    public DatabaseDialogueViewModel(string title, DatabaseSettings? current, IReadOnlyList<DatabaseSettings> others)
    {
        Title    = title;
        Server   = current?.Server ?? string.Empty;
        Database = current?.Database ?? string.Empty;

        _others = others;
    }

    /// <summary>Gets the window title.</summary>
    public string Title { get; }

    /// <summary>Gets or sets the server.</summary>
    [ ObservableProperty ]
    public partial string Server { get; set; }

    /// <summary>Gets or sets the database name.</summary>
    [ ObservableProperty ]
    public partial string Database { get; set; }

    /// <summary>Checks the entry: both fields filled, and the database not already in the list.</summary>
    /// <returns>The trimmed server and database, or the first check that failed.</returns>
    public ErrorOr<(string Server, string Database)> Validate()
    {
        string server   = Server.Trim();
        string database = Database.Trim();

        if (server is [])
        {
            return SetupErrors.Required(SetupFields.Server, label: "Server:");
        }

        if (database is [])
        {
            return SetupErrors.Required(SetupFields.Database, label: "Database:");
        }

        bool isDuplicate = _others.Any(other => string.Equals(other.Server.Trim(), server, StringComparison.OrdinalIgnoreCase)
                                                && string.Equals(other.Database.Trim(), database, StringComparison.OrdinalIgnoreCase));

        return isDuplicate ? SetupErrors.DuplicateDatabase() : (server, database);
    }
}
