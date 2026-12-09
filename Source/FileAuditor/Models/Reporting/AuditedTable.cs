namespace FileAuditor.Models.Reporting;

/// <summary>One table of a run, as the report needs it: where it is and which of its rows had an empty path.</summary>
/// <param name="Target">The table, with its path and ID columns.</param>
/// <param name="EmptyPaths">How many of the table's rows read before the run ended had an empty path; 0 for a table never reached.</param>
/// <param name="EmptyPathIds">
///     The IDs of those rows (for a stopped or failed run, those read so far), each <see langword="null" /> when the row's ID is <c>NULL</c>; <see langword="null" /> when the
///     table has no ID column, which the report notes in place of the IDs.
/// </param>
public sealed record AuditedTable(IndexTarget Target, long EmptyPaths, IReadOnlyList<string?>? EmptyPathIds);
