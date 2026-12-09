namespace FileAuditor.ViewModels.Groups;

/// <summary>The Database group: the SQL Server instance and database to read the file index table from.</summary>
public sealed partial class DatabaseViewModel : ObservableObject
{
    /// <summary>Initialises a new instance with the default settings, for the XAML designer.</summary>
    public DatabaseViewModel()
        : this(AppSettings.Default)
    { }

    /// <summary>Initialises a new instance populated from the given settings.</summary>
    /// <param name="settings">The settings to load.</param>
    public DatabaseViewModel(AppSettings settings) => Load(settings);

    /// <summary>Gets or sets the database name.</summary>
    [ ObservableProperty ]
    public partial string Database { get; set; } = string.Empty;

    /// <summary>Gets or sets the SQL Server instance name.</summary>
    [ ObservableProperty ]
    public partial string Server { get; set; } = string.Empty;

    /// <summary>Copies this group's inputs into the given settings: the server and database of the first database that has a table.</summary>
    /// <param name="settings">The settings to start from.</param>
    /// <returns>A copy of <paramref name="settings" /> carrying this group's inputs.</returns>
    public AppSettings ApplyTo(AppSettings settings)
    {
        DatabaseSettings[] databases = [.. settings.Databases];
        int                index     = Array.FindIndex(databases, database => database.Tables.Length > 0);

        if (index < 0 && databases.Length > 0)
        {
            index = 0;
        }

        bool isBlank = string.IsNullOrEmpty(Server) && string.IsNullOrEmpty(Database);

        if (index < 0)
        {
            return isBlank ? settings : settings with { Databases = [new DatabaseSettings(Server, Database, [])] };
        }

        DatabaseSettings updated = databases[index] with
        {
            Server = Server,
            Database = Database
        };

        if (isBlank && updated.Tables.Length == 0)
        {
            return settings with { Databases = [.. databases.Where((_, position) => position != index)] };
        }

        databases[index] = updated;

        return settings with { Databases = databases };
    }

    /// <summary>Sets this group's inputs from the given settings.</summary>
    /// <param name="settings">The settings to load.</param>
    public void Load(AppSettings settings)
    {
        IndexTarget target = IndexTarget.First(settings);

        Server   = target.Server;
        Database = target.Database;
    }
}