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

## Verification

## Plan defects

None so far.

## Outstanding

None so far.

## Incidents

None.