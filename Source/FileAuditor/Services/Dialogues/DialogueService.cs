namespace FileAuditor.Services.Dialogues;

/// <summary>Shows the application's modal message dialogues, owned by the main window and titled <c>File Auditor</c>.</summary>
/// <remarks>
///     When there is no owner window the dialogues silently do nothing and report <see langword="false" />. That happens only in the XAML designer, where the parameterless view
///     model is built with no main window.
/// </remarks>
/// <param name="ownerProvider">Supplies the owner window; evaluated each time a dialogue opens.</param>
public sealed class DialogueService(Func<Window?> ownerProvider)
{
    /// <summary>Shows an error with a single OK button.</summary>
    /// <param name="message">The message.</param>
    /// <returns>A task that completes when the dialogue closes.</returns>
    public async Task ShowErrorAsync(string message) => await ShowAsync(new MessageDialogueViewModel(message, DialogueIcons.Error, PrimaryText: "OK", SecondaryText: null));

    /// <summary>Shows the dialogue for a run that failed: the error dialogue, with the error sound and a flashing taskbar button when the application is not active.</summary>
    /// <param name="message">The message.</param>
    /// <returns>A task that completes when the dialogue closes.</returns>
    public async Task ShowRunFailedAsync(string message)
    {
        if (ownerProvider() is { } owner)
        {
            WindowAttention.Request(owner, DialogueIcons.Error);
        }

        await ShowErrorAsync(message);
    }

    /// <summary>Shows the dialogue for a run that finished, with the information sound and a flashing taskbar button when the application is not active.</summary>
    /// <param name="message">The message.</param>
    /// <param name="requestAttention">Whether to play the sound and flash the taskbar button; <see langword="false" /> when an earlier dialogue of the run already did.</param>
    /// <returns><see langword="true" /> when the user chose View Report; <see langword="false" /> for OK or closing the dialogue.</returns>
    public async Task<bool> ShowFinishedAsync(string message, bool requestAttention)
    {
        if (requestAttention && ownerProvider() is { } owner)
        {
            WindowAttention.Request(owner, DialogueIcons.Information);
        }

        return await ShowAsync(new MessageDialogueViewModel(message, DialogueIcons.Information, PrimaryText: "_View Report", SecondaryText: "OK")) is DialogueChoices.Primary;
    }

    /// <summary>Shows a warning with an action button and Cancel.</summary>
    /// <param name="message">The message.</param>
    /// <param name="confirmText">The action button's text; an underscore marks its access key.</param>
    /// <returns><see langword="true" /> when the user chose the action; <see langword="false" /> for Cancel or closing the dialogue.</returns>
    public async Task<bool> ConfirmAsync(string message, string confirmText)
        => await ShowAsync(new MessageDialogueViewModel(message, DialogueIcons.Warning, confirmText, SecondaryText: "Cancel")) is DialogueChoices.Primary;

    /// <summary>Asks a Yes/No question.</summary>
    /// <param name="message">The question.</param>
    /// <returns><see langword="true" /> for Yes; <see langword="false" /> for No or closing the dialogue.</returns>
    public async Task<bool> AskYesNoAsync(string message)
        => await ShowAsync(new MessageDialogueViewModel(message, DialogueIcons.Question, PrimaryText: "_Yes", SecondaryText: "_No")) is DialogueChoices.Primary;

    /// <summary>Shows a dialogue with two or three buttons.</summary>
    /// <param name="message">The message.</param>
    /// <param name="icon">The icon to show.</param>
    /// <param name="primaryText">The action button's text; an underscore marks its access key.</param>
    /// <param name="secondaryText">The second button's text.</param>
    /// <param name="tertiaryText">The third button's text, or <see langword="null" /> for a two-button dialogue.</param>
    /// <returns>The button chosen; the last visible button when the dialogue is closed with the title-bar close box.</returns>
    public Task<DialogueChoices> ChooseAsync(string message, DialogueIcons icon, string primaryText, string secondaryText, string? tertiaryText = null)
        => ShowAsync(new MessageDialogueViewModel(message, icon, primaryText, secondaryText, tertiaryText));

    /// <summary>Shows the file types editor.</summary>
    /// <param name="title">The window title.</param>
    /// <param name="entries">The entries to start with.</param>
    /// <param name="canReset">Whether the editor offers Reset, which restores the built-in file types.</param>
    /// <returns>
    ///     The accepted entries in normal form, or <see langword="null" /> when the editor was cancelled; an empty array means it was accepted with every entry removed, which the
    ///     Exclude list allows.
    /// </returns>
    public async Task<string[]?> EditFileTypesAsync(string title, IReadOnlyList<string> entries, bool canReset)
    {
        Window? owner = ownerProvider();

        if (owner is null)
        {
            return null;
        }

        FileTypesDialogueWindow window = new(new FileTypesDialogueViewModel(title, entries, canReset));

        await window.ShowDialog(owner);

        return window.Result;
    }

    /// <summary>Shows the Add Database or Edit Database dialogue.</summary>
    /// <param name="title">The window title.</param>
    /// <param name="current">The database being edited, or <see langword="null" /> when one is being added.</param>
    /// <param name="others">The other databases of the list, excluding the one being edited.</param>
    /// <returns>The accepted, trimmed server and database, or <see langword="null" /> when the dialogue was cancelled.</returns>
    public async Task<(string Server, string Database)?> EditDatabaseAsync(string title, DatabaseSettings? current, IReadOnlyList<DatabaseSettings> others)
    {
        Window? owner = ownerProvider();

        if (owner is null)
        {
            return null;
        }

        DatabaseDialogueWindow window = new(new DatabaseDialogueViewModel(title, current, others));

        await window.ShowDialog(owner);

        return window.Result;
    }

    /// <summary>Shows the Add Table or Edit Table dialogue.</summary>
    /// <param name="title">The window title.</param>
    /// <param name="databaseName">The name of the database the table belongs to.</param>
    /// <param name="current">The table being edited, or <see langword="null" /> when one is being added.</param>
    /// <param name="others">The other tables of the database, excluding the one being edited.</param>
    /// <returns>The accepted table, or <see langword="null" /> when the dialogue was cancelled.</returns>
    public async Task<TableSettings?> EditTableAsync(string title, string databaseName, TableSettings? current, IReadOnlyList<TableSettings> others)
    {
        Window? owner = ownerProvider();

        if (owner is null)
        {
            return null;
        }

        TableDialogueWindow window = new(new TableDialogueViewModel(title, databaseName, current, others));

        await window.ShowDialog(owner);

        return window.Result;
    }

    /// <summary>Shows the Open Project file picker.</summary>
    /// <param name="startFolder">The folder to start in; ignored when it does not exist.</param>
    /// <returns>
    ///     <see langword="null" /> when the picker was cancelled; otherwise the chosen file, whose <see cref="ProjectFilePick.LocalPath" /> is <see langword="null" /> when it is not
    ///     a file on a local or network drive.
    /// </returns>
    public async Task<ProjectFilePick?> PickProjectFileAsync(string startFolder)
    {
        Window? owner = ownerProvider();

        if (owner is null)
        {
            return null;
        }

        IReadOnlyList<IStorageFile> files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title                  = "Open Project",
            AllowMultiple          = false,
            SuggestedStartLocation = await owner.StorageProvider.TryGetFolderFromPathAsync(startFolder),
            FileTypeFilter =
            [
                new FilePickerFileType(name: "File Auditor project (FileAuditorSettings.json)")
                {
                    Patterns = ["FileAuditorSettings.json"]
                },
                new FilePickerFileType(name: "JSON files (*.json)")
                {
                    Patterns = ["*.json"]
                }
            ]
        });

        return files.Count is 0
                   ? null
                   : new ProjectFilePick(files[index: 0].Name,
                                         files[index: 0]
                                             .TryGetLocalPath());
    }

    /// <summary>Shows a message dialogue over the owner window and waits for it to close.</summary>
    /// <param name="viewModel">What the dialogue shows.</param>
    /// <returns>The button the user chose; <see cref="DialogueChoices.Secondary" /> when there is no window to show it over.</returns>
    private async Task<DialogueChoices> ShowAsync(MessageDialogueViewModel viewModel)
    {
        Window? owner = ownerProvider();

        if (owner is null)
        {
            return DialogueChoices.Secondary;
        }

        MessageDialogueWindow window = new(viewModel);

        await window.ShowDialog(owner);

        return window.Choice;
    }
}
