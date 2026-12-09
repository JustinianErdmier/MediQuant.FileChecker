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

- **Final review — a path read's non-SQL failure names the table.** An exception from `ReadPathsAsync` that is not a SQL error (a dropped connection's
  `InvalidOperationException`, an `IOException`) becomes `Audit.ReadFailed`, and the table is named through `SqlErrors.WithTable` once, as `AuditRunner` does. A Stop that
  surfaces as an `OperationCanceledException` still returns `StoppedBeforeChecking`; any other exception arriving after a Stop escapes as before (unchanged behaviour). The
  type lookup is left as it was. Cost if wrong: a one-catch removal; without it such a failure escapes the runner unnamed.

## Verification

- **Task 1, Steps 1 to 5:** `dotnet build MediQuant.FileAuditor.slnx` finished with 0 warnings and 0 errors.
- **Task 1, Steps 6 to 8, and Task 2, Step 5:** run by the controller in the app, against the LocalDB fixture.
- **Unindexed run:** one varchar warning, for the one column `FullPath`; Total files 5, Excluded 1, Index paths 4, Indexed 4, Unindexed 1 (`none.txt`), Unverified 0; the report
  header's `Tables:` block listed the three tables with their path columns only. A Missing Files run after it showed no varchar warning, and its `Tables:` block kept its aligned
  `ID column:` parts.
- **Refused third table:** the `char(50)` error named `(localdb)\MSSQLLocalDB/FileAuditorM3A.dbo.IndexD`, *Index paths* read 0 and no report was written.
- **Table failing while loading:** the error read `Divide by zero error encountered.`, a blank line and `Table: (localdb)\MSSQLLocalDB/FileAuditorM3B.dbo.IndexE`; *Index paths*
  read 4 and no report was written.
- **IndexC locked:** the status read `Loading the index (table 3 of 3)...` and *Index paths* 3; the *Stop* button gave `Stopped`, with no dialogue and no report.
- **Fixture:** the fixture databases and folder were removed afterwards.
- **Task 3:** the SDD was amended and the Markdown wrap and encoding checked; `dotnet build MediQuant.FileAuditor.slnx` finished with 0 warnings and 0 errors after the two
  code-comment fixes.

## Plan defects

None.

## Outstanding

- **For a manual check:** an injected Esc did not stop a run, with the app in the foreground, as the Epic 1 and 2 ledgers also recorded; it is older than this milestone and needs a
  manual check.
- **For the user to judge:** a path stored with a leading space is *Indexed* by the Unindexed audit, which trims, but *Invalid characters in path* in the Missing Files audit, which
  does not (SDD §6.2, §6.5.2); an existing design difference between the two audits.
- **For milestone 6:** `Docs/UserGuide.md` still shows the old report headers; milestone 6 covers the guide.

## Incidents

None.
