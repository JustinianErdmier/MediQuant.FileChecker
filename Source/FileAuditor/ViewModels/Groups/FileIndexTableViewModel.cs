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

    /// <summary>Copies this group's inputs into the given settings: the table of the single database, which is created when absent.</summary>
    /// <param name="settings">The settings to start from.</param>
    /// <returns>A copy of <paramref name="settings" /> carrying this group's inputs.</returns>
    public AppSettings ApplyTo(AppSettings settings)
    {
        DatabaseSettings current = settings.Databases.Length > 0 ? settings.Databases[0] : new DatabaseSettings(Server: "", Database: "", []);

        return settings with { Databases = [current with { Tables = [new TableSettings(Table, PathColumn, IdColumn)] }] };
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
