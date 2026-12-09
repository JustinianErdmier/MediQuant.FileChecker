namespace FileAuditor.Models.Auditing;

/// <summary>What an audit needs to run: the validated settings, the resolved report path and, when pre-flight read them, the path column types of the tables.</summary>
/// <param name="Settings">The settings the audit uses.</param>
/// <param name="ReportPath">Where the report is written.</param>
/// <param name="PathColumnTypes">
///     The path column type of each of the run's tables as pre-flight read it, element <i>i</i> for table <i>i</i> (an error included), used instead of reading it again, so an
///     unreachable server is waited for once; an element is <see langword="null" /> when pre-flight did not read that table's, and the list is <see langword="null" /> when it
///     read none, so the run reads them itself.
/// </param>
public sealed record AuditRequest(AppSettings Settings, ReportPath ReportPath, IReadOnlyList<ErrorOr<(string TypeName, short MaxLength)?>?>? PathColumnTypes = null);
