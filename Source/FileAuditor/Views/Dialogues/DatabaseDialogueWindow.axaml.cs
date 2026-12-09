namespace FileAuditor.Views.Dialogues;

/// <summary>A modal Win9x editor for a database's server and name; <see cref="Result" /> holds the accepted entry.</summary>
public partial class DatabaseDialogueWindow : ClassicWindow
{
    /// <summary>Initialises a new instance for the XAML designer.</summary>
    public DatabaseDialogueWindow()
        : this(new DatabaseDialogueViewModel())
    { }

    /// <summary>Initialises a new instance showing the given content.</summary>
    /// <param name="viewModel">The content to show.</param>
    public DatabaseDialogueWindow(DatabaseDialogueViewModel viewModel)
    {
        InitializeComponent();

        Opened += (_, _) =>
                  {
                      this.HideMaximiseButton();

                      ServerBox.Focus();
                      ServerBox.SelectAll();
                  };

        DataContext = viewModel;
    }

    /// <summary>Gets the accepted server and database, or <see langword="null" /> when the dialogue was cancelled.</summary>
    public (string Server, string Database)? Result { get; private set; }

    /// <summary>Gets the content of the dialogue, which is its data context.</summary>
    private DatabaseDialogueViewModel ViewModel => (DatabaseDialogueViewModel)DataContext!;

    /// <summary>
    ///     Validates the entry when OK is clicked. A valid entry becomes <see cref="Result" /> and closes the dialogue; an invalid one is explained and the dialogue stays open.
    /// </summary>
    /// <param name="sender">The OK button.</param>
    /// <param name="eventArgs">The event data.</param>
    private async void OnOkClick(object? sender, RoutedEventArgs eventArgs)
    {
        try
        {
            ErrorOr<(string Server, string Database)> entry = ViewModel.Validate();

            if (entry.IsError)
            {
                MessageDialogueViewModel message = new(entry.FirstError.Description, DialogueIcons.Error, PrimaryText: "OK", SecondaryText: null);

                await new MessageDialogueWindow(message).ShowDialog(this);

                TextBox box = SetupErrors.FieldOf(entry.FirstError) switch
                {
                    SetupFields.Server   => ServerBox,
                    SetupFields.Database => DatabaseBox,
                    var _                => throw new UnreachableException()
                };

                box.Focus();
                box.SelectAll();

                return;
            }

            Result = entry.Value;

            Close();
        }
        catch (Exception exception)
        {
            UnexpectedErrorHandler.ReportRecoverable(exception);
        }
    }

    /// <summary>Closes the dialogue without a result when Cancel is clicked.</summary>
    /// <param name="sender">The Cancel button.</param>
    /// <param name="eventArgs">The event data.</param>
    private void OnCancelClick(object? sender, RoutedEventArgs eventArgs) => Close();
}
