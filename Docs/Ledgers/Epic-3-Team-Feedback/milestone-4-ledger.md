# Milestone 4 Ledger — The Results Table

**Date:** 2026-12-09

Ledger for [`Docs/Plans/Epic-3-Team-Feedback/milestone-4-results-table.md`](../../Plans/Epic-3-Team-Feedback/milestone-4-results-table.md), executed on branch
`feat/milestone-4-results-table`. It is the recovery map for the milestone: every ruling taken without the user and what it costs if wrong, how each task was verified, the
defects found in the plan, what is still outstanding and when to revisit it, and the incidents.

## Rulings

- **Task 1 — the rows of a table are sorted.** `ResultRows.Build` orders a table's problem files by outcome (the enum's order), then path (ordinal, ignoring case, then ordinal),
  then ID, because `AuditReport.Problems` is filled by parallel checks in no fixed order. The brief does not say. Cost if wrong: a one-`OrderBy` removal; the rows' order in the
  table is not otherwise used.
- **Task 1 — a database listed twice is one entry.** Tables whose server and database match (trimmed, ignoring case) are merged under the first spelling seen, even when other
  databases sit between them, so each database gets one transaction. `IndexTarget.All` yields them together today, so this only matters for a repeated database entry. Cost if
  wrong: none today.
- **Task 1 — the writer's cancellation test is the token alone.** Any exception raised while the token is cancelled becomes `OperationCanceledException`, including one from the
  commit, which is the one step not cancellable. Cost if wrong: a commit that fails at the instant of a Stop is reported as a Stop rather than a failure; the transaction is
  then rolled back or committed by SQL Server as it decides, and the next run's rows are added regardless.
- **Task 1 — `FileId` and `FilePath` of the columns are sent as `DBNull` for null, typed `string` in the `DataTable`.** `AuditedUtc` is a `DateTimeOffset` column. The column
  mappings are by name. Cost if wrong: a table of another shape fails the write with SQL Server's message, as the spec intends.
- **Task 1 fix — the writer takes the table lock in its preparation command.** The command that creates the schema and table ends with `SELECT TOP (1) 1 FROM
  [_DMS_].[FileAuditResults] WITH (TABLOCKX, HOLDLOCK);`, so the lock is held until the transaction ends. A command's cancellation interrupts a lock wait at once, but
  `SqlBulkCopy.WriteToServerAsync` only checks the token between rows, so a Stop would otherwise do nothing for up to 120 s while the copy waits on another session's lock.
  Cost if wrong: other sessions that read or write the results table wait for it while a run's rows are written; removing the statement restores the old behaviour.
- **Task 2 - the saving error is built in `MissingAuditRun`, not the window.** `RunOutcome.SaveError` holds the finished dialogue text (opening line, each failed database's
  `DisplayName` and the writer's whole message, closing line, one blank line between each). Cost if wrong: moving the text to the window is a small move.
- **Task 2 - `ResultRows.Build` is not guarded.** Only the writes catch their failures; if `Build` itself threw, the exception would reach `AuditRun.ExecuteAsync` and the run
  would read `Failed`. `Build` is pure over an in-memory report, so none is expected. Cost if wrong: a completed run shown as failed by a bug in `Build`.
- **Task 2 - the saving error is shown only when no Stop was requested.** It sits inside the existing `Completed && !stopRequested` branch, so a Stop that arrives after a
  database failed also drops that database's error. Cost if wrong: a failed database goes unreported when the user stops later in the same save.
- **Task 1 - the batch is 10,000 rows and the timeout 120 seconds.** The spec leaves both to the builder. A batch is one `DataTable`, so a very long list is never copied whole, and
  the same 120 seconds bounds the preparation command and each batch. Cost if wrong: a slower server could time out a batch and fail that database's write; both are one constant.
- **Task 2 - the run's clock keeps running through the saving.** The window's Elapsed and Files/second go on counting while `Saving results...` shows, and are not stopped at the
  report as the report's own are, so they can drift from the report, as they already did for `Writing report...`. Cost if wrong: a figure on screen a few seconds off the report's,
  or a small change to stop the clock when the report is written.

## Verification

All checks were run by the controller on 2026-12-09, with background control only (the `app_*` tools), against LocalDB, and all passed.

- **Step 6, first run.** The Audit group read 25,014 / 25,008 / 1 / 1 / 2 / 25,005 / 1 (4), as expected. `FileAuditorM4A` held 9 rows, `FileAuditorM4B` 25,000, and `FileAuditorM4C`
  had no `_DMS_` schema. Every `NULL` and blank ID, every `NULL` path, every outcome and every `NULL` stage was right. `AuditedUtc` equalled the report's *Started* in UTC, the same
  in both databases. The report was unchanged for the empty-path IDs.
- **Step 7, a second and a failed run.** A second run doubled both counts under two timestamps. A run that failed part-way (a divide by zero; the failing table was renamed in under
  IndexD's name rather than added to the project) left the counts unchanged and the report read `Failed`.
- **Step 8, failed writes.** One error dialogue listed both databases, then the finished dialogue followed; the status read `Completed`, and `FileAuditorM4B` had no `_DMS_` schema
  (rolled back). Once the cause was undone, the databases held 9 and 25,000 rows. SqlClient's message for a table with the wrong columns is `The given ColumnName '...' does not
  match up with any column in data source`, the whole list of columns in one name.
- **Step 9, Stop while saving.** The status read `Saving results...` while a second connection held `FileAuditorM4B`'s table. Stop took effect at once with the lock still held: the
  status read `Completed`, no dialogue appeared, `FileAuditorM4A` had that run's 9 rows and `FileAuditorM4B` none. Closing the window and answering *Yes* closed the app at once,
  with the same rows, and the report reads `Completed`.
- **Step 10, the audit stage.** `AuditStage` read `Interim`, through a temporary `U:` mapping (`subst`), since removed.
- **Not run.** The end-of-run sound and the taskbar flash were not observed, since background control cannot hear or see them.

## Plan defects

None.

## Outstanding

- **For the user, by hand.** Esc during a run is still unconfirmed from milestone 3 and needs a manual check: background control cannot send it. The sound and the flash at the end
  of a run (above) want a look at the same time.
- **Before the pull request (the final review's fix wave).** Three deferred review minors: the literal column name in `ResultsTableWriter.ToTable`; `ResultRows.Build` unguarded in
  `SaveResultsAsync`; and `SaveError` tested twice in `RunAuditAsync`.

## Incidents

None.