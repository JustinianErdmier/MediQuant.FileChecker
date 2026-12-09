namespace FileAuditor.Views.Tabs;

/// <summary>The SQL Setup tab page.</summary>
public partial class SqlSetupTabView : UserControl
{
    /// <summary>Initialises a new instance of the <see cref="SqlSetupTabView" /> class.</summary>
    public SqlSetupTabView() => InitializeComponent();

    /// <summary>Edits the database that was double-clicked.</summary>
    /// <param name="sender">The Databases list.</param>
    /// <param name="eventArgs">The event data.</param>
    private void OnDatabaseDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        try
        {
            if (DataContext is SqlSetupTabViewModel viewModel
                && IsOnRow(eventArgs))
            {
                viewModel.EditDatabaseCommand.Execute(parameter: null);
            }
        }
        catch (Exception exception)
        {
            UnexpectedErrorHandler.ReportRecoverable(exception);
        }
    }

    /// <summary>Edits the table that was double-clicked.</summary>
    /// <param name="sender">The Tables list.</param>
    /// <param name="eventArgs">The event data.</param>
    private void OnTableDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        try
        {
            if (DataContext is SqlSetupTabViewModel viewModel
                && IsOnRow(eventArgs))
            {
                viewModel.EditTableCommand.Execute(parameter: null);
            }
        }
        catch (Exception exception)
        {
            UnexpectedErrorHandler.ReportRecoverable(exception);
        }
    }

    /// <summary>Determines whether a tap landed on a row rather than on the list's empty space or its scroll bar.</summary>
    /// <param name="eventArgs">The event data.</param>
    /// <returns><see langword="true" /> when the tap was on a row.</returns>
    private static bool IsOnRow(TappedEventArgs eventArgs) => eventArgs.Source is Visual visual && visual.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null;
}