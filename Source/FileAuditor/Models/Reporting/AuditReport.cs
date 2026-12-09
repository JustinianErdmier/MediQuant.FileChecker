namespace FileAuditor.Models.Reporting;

/// <summary>Everything the report builder needs to write the plain-text report.</summary>
/// <param name="Settings">The settings the run used.</param>
/// <param name="StartedUtc">When the run started, in UTC.</param>
/// <param name="FinishedUtc">When the run finished, in UTC.</param>
/// <param name="Result">How the run ended.</param>
/// <param name="FailureMessage">The failure message; used only when <paramref name="Result" /> is <see cref="AuditResultKinds.Failed" />.</param>
/// <param name="Counts">How the run's rows over every table divided into distinct real paths, duplicates, skip markers and empty paths, as read by the time the run ended.</param>
/// <param name="FoundCount">How many files were found.</param>
/// <param name="Problems">
///     The Missing and Unverified results only, so a very large run need not keep every Found row in memory. Files checked = <paramref name="FoundCount" /> plus
///     the number of problems.
/// </param>
/// <param name="Tables">One entry per table of the run, in run order, tables never reached included.</param>
public sealed record AuditReport(AppSettings                 Settings,
                                 DateTime                    StartedUtc,
                                 DateTime                    FinishedUtc,
                                 AuditResultKinds            Result,
                                 string?                     FailureMessage,
                                 RowCounts                   Counts,
                                 long                        FoundCount,
                                 IReadOnlyList<CheckResult>  Problems,
                                 IReadOnlyList<AuditedTable> Tables);
