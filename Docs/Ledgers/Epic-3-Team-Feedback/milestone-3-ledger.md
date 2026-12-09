# Milestone 3 Ledger — The Unindexed Files Audit Across Tables

**Date:** 2026-12-09

Ledger for
[`Docs/Plans/Epic-3-Team-Feedback/milestone-3-unindexed-audit-across-tables.md`](../../Plans/Epic-3-Team-Feedback/milestone-3-unindexed-audit-across-tables.md),
executed on branch `feat/milestone-3-unindexed-audit-across-tables`. It is the recovery map for the milestone: every ruling taken without the user and what it costs if
wrong, the defects found in the plan, what is still outstanding and when to revisit it, and the incidents.

## Rulings

- **Task 1 — a SQL error while a table loads names the table.** `UnindexedAuditRunner` returns the type lookup's and the path read's errors through `SqlErrors.WithTable`, so they
  read `<message>`, a blank line and `Table: <display name>`, as the Missing Files audit's do. The spec does not say so for this direction. Cost if wrong: a one-line copy change
  per call site.
- **Task 1 — the status while the column types are checked stays `Loading the index...`.** It carries no table number until the paths are read, one table at a time, when it
  becomes `Loading the index (table <i> of <n>)...`. Cost if wrong: a status line that is briefly less specific; no behaviour depends on it.
- **Task 1 — the app checks of Tasks 1 and 2 run together after Task 2.** Steps 6 to 8 are left unticked until then, because the report change of Task 2 is needed to read the
  results. Cost if wrong: a Task 1 defect is found one commit later than it could have been.
- **Task 1 — `SqlErrors.WithTable` keeps the old behaviour.** It is `AuditRunner`'s private method moved and made public: `Error.Failure` with the same code, so a validation error
  passed through it becomes a failure, as it did. Cost if wrong: none for the errors that reach it today (query and read errors).
- **Task 1 — a cancellation checked after the load loop is kept.** The token is tested once more after the last table is read, as before, so a stop that arrives as the last read
  finishes still returns `StoppedBeforeChecking`. Cost if wrong: none.
- **Task 2 — the Unindexed report's second line is the path column alone.** Without ID columns Path column: <column> is indented two spaces past the value column with no padding,
  as the brief says. Cost if wrong: a header line a few characters different from what the spec's example shows.

## Verification

- **Task 1, Steps 1 to 5:** `dotnet build MediQuant.FileAuditor.slnx` finished with 0 warnings and 0 errors. Steps 6 to 8 are the controller's, after Task 2.

## Plan defects

None yet.

## Outstanding

- **After Task 2:** run Task 1, Steps 6 to 8, against the LocalDB fixture, together with Task 2's checks.

## Incidents

None.
