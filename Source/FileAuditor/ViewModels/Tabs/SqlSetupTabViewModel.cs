namespace FileAuditor.ViewModels.Tabs;

/// <summary>The SQL Setup tab: the list of databases and, for the selected database, the list of its file index tables.</summary>
public sealed partial class SqlSetupTabViewModel : ObservableObject
{
    /// <summary>Shows the Database and Table dialogues and the removal question; <see langword="null" /> in the XAML designer.</summary>
    private readonly DialogueService? _dialogues;

    /// <summary>Initialises a new instance with the default settings, for the XAML designer.</summary>
    public SqlSetupTabViewModel()
        : this(dialogues: null)
    { }

    /// <summary>Initialises a new instance with empty lists.</summary>
    /// <param name="dialogues">Shows the Database and Table dialogues and the removal question; <see langword="null" /> in the XAML designer.</param>
    public SqlSetupTabViewModel(DialogueService? dialogues)
    {
        _dialogues = dialogues;

        Status = new SetupStatus();

        Databases.CollectionChanged += OnDatabasesChanged;

        Load(AppSettings.Default);
    }

    /// <summary>Gets the databases, in the order listed.</summary>
    public ObservableCollection<DatabaseItem> Databases { get; } = [];

    /// <summary>Gets a value indicating whether at least one database has at least one table, which is what lets an audit start.</summary>
    public bool HasAnyTable => Databases.Any(database => database.Tables.Count > 0);

    /// <summary>Gets or sets the selected row of the Databases list.</summary>
    [ ObservableProperty ]
    [ NotifyCanExecuteChangedFor(nameof(EditDatabaseCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(RemoveDatabaseCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(AddTableCommand)) ]
    public partial DatabaseItem? SelectedDatabase { get; set; }

    /// <summary>Gets or sets the selected row of the Tables list.</summary>
    [ ObservableProperty ]
    [ NotifyCanExecuteChangedFor(nameof(EditTableCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(RemoveTableCommand)) ]
    public partial TableItem? SelectedTable { get; set; }

    /// <summary>Gets the status-bar values shown while this tab is selected and no audit runs.</summary>
    public SetupStatus Status { get; }

    /// <summary>Gets the size of the whole list: the databases and the tables, however many are shown.</summary>
    public string SummaryText
    {
        get
        {
            if (Databases.Count == 0)
            {
                return "No databases.";
            }

            int tables = Databases.Sum(database => database.Tables.Count);

            return $"{Count(Databases.Count, "database")}, {Count(tables, "table")}.";
        }
    }

    /// <summary>Gets the tables of the selected database, or none while no database is selected.</summary>
    public IEnumerable<TableItem> Tables => SelectedDatabase?.Tables ?? Enumerable.Empty<TableItem>();

    /// <summary>Gets the header of the Tables group: it names the selected database, if any.</summary>
    public string TablesHeader => SelectedDatabase is { } database ? $"Tables in {database.DisplayName}" : "Tables";

    /// <summary>Copies this tab's inputs into the given settings.</summary>
    /// <param name="settings">The settings to start from.</param>
    /// <returns>A copy of <paramref name="settings" /> carrying this tab's inputs.</returns>
    public AppSettings ApplyTo(AppSettings settings) => settings with
    {
        Databases = [.. Databases.Select(database => database.ToSettings())]
    };

    /// <summary>Sets this tab's inputs from the given settings and selects the first database, if there is one.</summary>
    /// <param name="settings">The settings to load.</param>
    public void Load(AppSettings settings)
    {
        SelectedTable    = null;
        SelectedDatabase = null;

        foreach (DatabaseItem database in Databases)
        {
            Detach(database);
        }

        Databases.Clear();

        foreach (DatabaseSettings database in settings.Databases)
        {
            DatabaseItem item = new(database.Server, database.Database);

            foreach (TableSettings table in database.Tables)
            {
                item.Tables.Add(new TableItem(table.Table, table.PathColumn, table.IdColumn));
            }

            Databases.Add(item);
        }

        SelectedDatabase = Databases.FirstOrDefault();
    }

    /// <summary>Asks for a new database and adds it, selected, unless it is already listed.</summary>
    /// <returns>A task that completes when the dialogue has closed.</returns>
    [ RelayCommand ]
    private async Task AddDatabaseAsync()
    {
        DatabaseSettings[] existing = [.. Databases.Select(database => database.ToSettings())];

        (string Server, string Database)? added = _dialogues is null ? null : await _dialogues.EditDatabaseAsync(title: "Add Database", current: null, existing);

        if (added is not var (server, database))
        {
            return;
        }

        DatabaseItem item = new(server, database);

        Databases.Add(item);

        SelectedDatabase = item;
    }

    /// <summary>Asks for new values for the selected database and applies them. The dialogue compares them with every other database, not with this one.</summary>
    /// <returns>A task that completes when the dialogue has closed.</returns>
    [ RelayCommand(CanExecute = nameof(CanEditDatabase)) ]
    private async Task EditDatabaseAsync()
    {
        if (_dialogues is null
            || SelectedDatabase is not { } selected)
        {
            return;
        }

        DatabaseSettings[] others = [.. Databases.Where(database => database != selected).Select(database => database.ToSettings())];

        (string Server, string Database)? edited = await _dialogues.EditDatabaseAsync(title: "Edit Database", selected.ToSettings(), others);

        if (edited is not var (server, database))
        {
            return;
        }

        selected.Server   = server;
        selected.Database = database;
    }

    /// <summary>Removes the selected database and its tables, after asking when it has tables.</summary>
    /// <returns>A task that completes when the database has been removed or the user has declined.</returns>
    [ RelayCommand(CanExecute = nameof(CanEditDatabase)) ]
    private async Task RemoveDatabaseAsync()
    {
        if (SelectedDatabase is not { } selected)
        {
            return;
        }

        int tables = selected.Tables.Count;

        if (tables > 0)
        {
            string message = $"Remove the database '{selected.DisplayName}' and its {Count(tables, "table")}?";

            if (_dialogues is null
                || !await _dialogues.ConfirmAsync(message, confirmText: "_Remove"))
            {
                return;
            }
        }

        SelectedTable    = null;
        SelectedDatabase = null;

        Detach(selected);

        Databases.Remove(selected);
    }

    /// <summary>Asks for a new table and adds it to the selected database, selected, unless it is already there.</summary>
    /// <returns>A task that completes when the dialogue has closed.</returns>
    [ RelayCommand(CanExecute = nameof(CanEditDatabase)) ]
    private async Task AddTableAsync()
    {
        if (SelectedDatabase is not { } selected)
        {
            return;
        }

        TableSettings[] existing = [.. selected.Tables.Select(table => table.ToSettings())];

        TableSettings? added = _dialogues is null ? null : await _dialogues.EditTableAsync(title: "Add Table", selected.DisplayName, current: null, existing);

        if (added is null)
        {
            return;
        }

        TableItem item = new(added.Table, added.PathColumn, added.IdColumn);

        selected.Tables.Add(item);

        SelectedTable = item;
    }

    /// <summary>Asks for new values for the selected table and applies them. The dialogue compares them with every other table of the database, not with this one.</summary>
    /// <returns>A task that completes when the dialogue has closed.</returns>
    [ RelayCommand(CanExecute = nameof(CanEditTable)) ]
    private async Task EditTableAsync()
    {
        if (_dialogues is null
            || SelectedDatabase is not { } database
            || SelectedTable is not { } selected)
        {
            return;
        }

        TableSettings[] others = [.. database.Tables.Where(table => table != selected).Select(table => table.ToSettings())];

        TableSettings? edited = await _dialogues.EditTableAsync(title: "Edit Table", database.DisplayName, selected.ToSettings(), others);

        if (edited is null)
        {
            return;
        }

        selected.Table      = edited.Table;
        selected.PathColumn = edited.PathColumn;
        selected.IdColumn   = edited.IdColumn;
    }

    /// <summary>Removes the selected table from the selected database, without asking.</summary>
    [ RelayCommand(CanExecute = nameof(CanEditTable)) ]
    private void RemoveTable()
    {
        if (SelectedDatabase is { } database
            && SelectedTable is { } selected)
        {
            SelectedTable = null;

            database.Tables.Remove(selected);
        }
    }

    /// <summary>Determines whether a database is selected, so Edit, Remove and Add table can run.</summary>
    /// <returns><see langword="true" /> when a row of the Databases list is selected.</returns>
    private bool CanEditDatabase() => SelectedDatabase is not null;

    /// <summary>Determines whether a table is selected, so Edit and Remove can run.</summary>
    /// <returns><see langword="true" /> when a row of the Tables list is selected.</returns>
    private bool CanEditTable() => SelectedDatabase is not null && SelectedTable is not null;

    // ReSharper disable once UnusedParameterInPartialMethod
    /// <summary>Shows the new database's tables and header, and clears the table selection, which belonged to the old one.</summary>
    /// <param name="value">The newly selected database.</param>
    partial void OnSelectedDatabaseChanged(DatabaseItem? value)
    {
        SelectedTable = null;

        OnPropertyChanged(nameof(Tables));
        OnPropertyChanged(nameof(TablesHeader));
    }

    /// <summary>Starts or stops watching each row for changes, and treats the change to the list as an input change.</summary>
    /// <param name="sender">The database list.</param>
    /// <param name="eventArgs">The rows added and removed.</param>
    private void OnDatabasesChanged(object? sender, NotifyCollectionChangedEventArgs eventArgs)
    {
        foreach (DatabaseItem database in eventArgs.NewItems?.OfType<DatabaseItem>() ?? [])
        {
            Attach(database);
        }

        OnListChanged();
    }

    /// <summary>Starts watching a database row, its table list and its table rows.</summary>
    /// <param name="database">The row to watch.</param>
    private void Attach(DatabaseItem database)
    {
        database.PropertyChanged           += OnRowChanged;
        database.Tables.CollectionChanged  += OnTablesChanged;

        foreach (TableItem table in database.Tables)
        {
            table.PropertyChanged += OnRowChanged;
        }
    }

    /// <summary>Stops watching a database row, its table list and its table rows.</summary>
    /// <param name="database">The row to stop watching.</param>
    private void Detach(DatabaseItem database)
    {
        database.PropertyChanged          -= OnRowChanged;
        database.Tables.CollectionChanged -= OnTablesChanged;

        foreach (TableItem table in database.Tables)
        {
            table.PropertyChanged -= OnRowChanged;
        }
    }

    /// <summary>Starts or stops watching each table row, and treats the change to a table list as an input change.</summary>
    /// <param name="sender">The table list that changed.</param>
    /// <param name="eventArgs">The rows added and removed.</param>
    private void OnTablesChanged(object? sender, NotifyCollectionChangedEventArgs eventArgs)
    {
        foreach (TableItem table in eventArgs.OldItems?.OfType<TableItem>() ?? [])
        {
            table.PropertyChanged -= OnRowChanged;
        }

        foreach (TableItem table in eventArgs.NewItems?.OfType<TableItem>() ?? [])
        {
            table.PropertyChanged += OnRowChanged;
        }

        OnListChanged();
    }

    /// <summary>Treats a change to a row's value as an input change, like a change to a list.</summary>
    /// <param name="sender">The row that changed.</param>
    /// <param name="eventArgs">The name of the property that changed.</param>
    private void OnRowChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(DatabaseItem.DisplayName))
        {
            OnPropertyChanged(nameof(TablesHeader));
        }

        OnListChanged();
    }

    /// <summary>Raises the change of the lists, which the main window treats as an input change, and of what is worked out from them.</summary>
    private void OnListChanged()
    {
        OnPropertyChanged(nameof(Databases));
        OnPropertyChanged(nameof(HasAnyTable));
        OnPropertyChanged(nameof(SummaryText));
    }

    /// <summary>Formats a count with its noun, in the plural unless the count is one.</summary>
    /// <param name="count">The count.</param>
    /// <param name="noun">The singular noun.</param>
    /// <returns>For example <c>1 table</c> or <c>3 tables</c>.</returns>
    private static string Count(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";
}
