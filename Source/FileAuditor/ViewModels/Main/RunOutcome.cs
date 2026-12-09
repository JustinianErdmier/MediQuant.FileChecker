namespace FileAuditor.ViewModels.Main;

/// <summary>How a run ended, as the main window shows it.</summary>
/// <param name="Status">The final status for the status bar.</param>
/// <param name="Error">The message for the error dialogue when the run failed; <see langword="null" /> otherwise.</param>
/// <param name="SaveError">
///     The message for the dialogue about results that could not be saved to the results table; <see langword="null" /> when they were saved, when there was nothing to save or
///     when saving was stopped. It never changes <paramref name="Status" />.
/// </param>
public sealed record RunOutcome(string Status, string? Error, string? SaveError = null);
