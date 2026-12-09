namespace FileAuditor.Models.Auditing;

/// <summary>One problem file, as one row of the results table.</summary>
/// <param name="AuditedUtc">When the run started, in UTC, to the second; the same for every row of one run.</param>
/// <param name="AuditDirection">The audit's direction, such as <c>Missing Files</c>.</param>
/// <param name="AuditStage">The report's audit stage label; <see langword="null" /> when the report has no stage.</param>
/// <param name="SourceTable">The index table the row came from, as typed on the SQL Setup tab and trimmed.</param>
/// <param name="FileId">The row's ID, as read; <see langword="null" /> when the table has no ID column or the ID is <c>NULL</c>.</param>
/// <param name="FilePath">The path, as read; <see langword="null" /> for a row whose path is empty.</param>
/// <param name="Outcome">The report group the file is listed under, such as <c>Missing — Does not exist</c>.</param>
public sealed record ResultRow(DateTimeOffset AuditedUtc,
                               string         AuditDirection,
                               string?        AuditStage,
                               string         SourceTable,
                               string?        FileId,
                               string?        FilePath,
                               string         Outcome);