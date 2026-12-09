namespace FileAuditor.Models.Auditing;

/// <summary>What the pre-flight checks hand to the run when it may start.</summary>
/// <param name="ReportPath">Where the report is written.</param>
/// <param name="PathColumnTypes">
///     The path column type of each of the run's tables as pre-flight read it for the varchar warning (the lookup's own result, an error included), so the run need not connect for
///     it again; element <i>i</i> is for the run's table <i>i</i>, and is <see langword="null" /> when pre-flight did not read it (the warning already answered for that column) or
///     the read did not finish (cancelled, or an exception).
/// </param>
public sealed record PreflightResult(ReportPath ReportPath, IReadOnlyList<ErrorOr<(string TypeName, short MaxLength)?>?> PathColumnTypes);
