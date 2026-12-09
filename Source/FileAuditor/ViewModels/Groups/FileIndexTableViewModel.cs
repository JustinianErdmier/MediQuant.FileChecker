namespace FileAuditor.ViewModels.Groups;

/// <summary>The File Index Table group: which table and columns hold the file paths.</summary>
public sealed partial class FileIndexTableViewModel : ObservableObject
{
    /// <summary>Initialises a new instance with the default settings, for the XAML designer.</summary>
    public FileIndexTableViewModel()
        : this(AppSettings.Default)
    { }

    /// <summary>Initialises a new instance populated from the given settings.</summary>
    /// <param name="settings">The settings to load.</param>
    public FileIndexTableViewModel(AppSettings settings) => Load(settings);

    /// <summary>Gets or sets the name of the optional ID column.</summary>
    [ ObservableProperty ]
    public partial string IdColumn { get; set; } = string.Empty;

    /// <summary>Gets or sets the name of the column holding file paths.</summary>
    [ ObservableProperty ]
    public partial string PathColumn { get; set; } = string.Empty;

    /// <summary>Gets or sets the table name, optionally schema-qualified.</summary>
    [ ObservableProperty ]
    public partial string Table { get; set; } = string.Empty;

    /// <summary>Copies this group's inputs into the given settings: the first table of the first database that has a table.</summary>
    /// <param name="settings">The settings to start from.</param>
    /// <returns>A copy of <paramref name="settings" /> carrying this group's inputs.</returns>
    public AppSettings ApplyTo(AppSettings settings)
    {
        DatabaseSettings[] databases = [.. settings.Databases];
        TableSettings      table     = new(Table, PathColumn, IdColumn);
        bool               isBlank   = string.IsNullOrEmpty(Table) && string.IsNullOrEmpty(PathColumn) && string.IsNullOrEmpty(IdColumn);
        int                index     = Array.FindIndex(databases, database => database.Tables.Length > 0);

        if (index < 0 && databases.Length > 0)
        {
            index = 0;
        }

        if (index < 0)
        {
            return isBlank ? settings : settings with { Databases = [new DatabaseSettings(Server: "", Database: "", [table])] };
        }

        DatabaseSettings current = databases[index];
        TableSettings[]  tables  = [.. current.Tables];

        if (tables.Length == 0)
        {
            tables = isBlank ? [] : [table];
        }
        else if (isBlank)
        {
            tables = [.. tables.Skip(1)];
        }
        else
        {
            tables[0] = table;
        }

        if (tables.Length == 0 && current.Server.Length == 0 && current.Database.Length == 0)
        {
            return settings with { Databases = [.. databases.Where((_, position) => position != index)] };
        }

        databases[index] = current with { Tables = tables };

        return settings with { Databases = databases };
    }

    /// <summary>Sets this group's inputs from the given settings.</summary>
    /// <param name="settings">The settings to load.</param>
    public void Load(AppSettings settings)
    {
        IndexTarget target = IndexTarget.First(settings);

        Table      = target.Table;
        PathColumn = target.PathColumn;
        IdColumn   = target.IdColumn;
    }
}