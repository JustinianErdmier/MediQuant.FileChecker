namespace FileAuditor.ViewModels.Groups;

/// <summary>
///     What the SQL Setup tab shows in the status bar while it is selected and no audit runs. The tab has no audit, so there is nothing to reset. It has no view of its own.
/// </summary>
public sealed class SetupStatus : AuditStatusBase
{
    /// <summary>Does nothing: the SQL Setup tab has no statistics to blank.</summary>
    public override void Reset()
    { }
}
