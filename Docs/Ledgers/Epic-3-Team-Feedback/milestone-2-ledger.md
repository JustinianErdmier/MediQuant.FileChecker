# Milestone 2 Ledger — The Missing Files Audit Across Tables

**Date:** 2026-12-09

Ledger for [`Docs/Plans/Epic-3-Team-Feedback/milestone-2-missing-audit-across-tables.md`](../../Plans/Epic-3-Team-Feedback/milestone-2-missing-audit-across-tables.md), executed on
branch `feat/milestone-2-missing-audit-across-tables`. It is the recovery map for the milestone: every ruling taken without the user and what it costs if wrong, the defects found
in the plan, what is still outstanding and when to revisit it, and the incidents.

## Rulings

- **Task 1 — the Unindexed audit's errors take the new wording too.** `UnindexedAuditRunner` passes `target.DisplayName` to `PathColumnType.Check`, so a refused or misspelt path
  column reads `The path column '<column>' of '<server>/<database>.<table>' is <type>...` in both directions rather than the Unindexed audit keeping the old text. Cost if
  wrong: the Unindexed audit's two errors would name only the table as typed; one argument per call site reverts it.
- **Task 2 — the Unindexed audit takes the first element of the per-table types.** `UnindexedAuditRunner` reads `request.PathColumnTypes?.FirstOrDefault()`, which is pre-flight's
  read of the first table, the table it audits (`IndexTarget.First`). Cost if wrong: if pre-flight's list ever started with another table than `IndexTarget.First`, the Unindexed
  audit would use the wrong table's type; Task 3 passes `[IndexTarget.First]` for that direction so the two stay the same table.
- **Task 2 — a short or missing pre-flight list is tolerated.** The run uses `request.PathColumnTypes[i]` only when the list has an element *i* and it is not null; otherwise it
  reads that table's type itself. Cost if wrong: an extra connection per table when pre-flight's list is short, never a wrong answer.
- **Task 2 — an empty-path ID list is kept only for a table with an ID column.** `AuditedTable.EmptyPathIds` is null exactly when the table's query has no ID column, so the
  report's no-ID-column line follows the table's own settings. Cost if wrong: a table with a whitespace-only ID column name is treated as having none, as the old report did.
- **Task 2 — one table gets the `Tables:` block and the table-titled sections too.** The report's shape does not depend on how many tables the project has, as the spec says.
  Cost if wrong: a one-table report differs from the 2.0.0 form (`Server:` / `Database:` lines, untitled sections); reverting means a branch in the builder.
- **Task 2 — `ReportWriter` already writes UTF-8 without a BOM.** Checked, not changed: the middle dot in the headings survives.
- **Task 3 — the Unindexed direction stays on its first table.** Pre-flight passes `[IndexTarget.First(settings)]` for it, because its run reads only that table until milestone 3.
  Cost if wrong: a varchar column on a second table would warn on the Missing tab only; milestone 3 changes the one argument.
- **Task 3 — the several-column warning pads with spaces.** The dialogue's font is proportional, so the columns line up only roughly; the spaces are kept as the spec shows them.
  Cost if wrong: a ragged table in the dialogue, never a wrong answer; a monospaced text control would fix it.
- **Task 3 — a Cancel returns an all-null read list.** The Start is stopped, so the reads are unused; nothing depends on them.
  Cost if wrong: none.

## Verification

- **Task 2, Steps 5 and 6** (run by the controller against the LocalDB fixture): the totals were Total files 11, Distinct 8, Duplicates 1, Found 4, Missing 4, Unverified `0 (2)`.
  The report layout matches the design, the middle dot included. IndexD's `char(50)` path column and then a `NoSuchColumn` column each gave the right error naming the table,
  and no report was written.

## Plan defects

- **Task 2, the fixture command.** The plan's `sqlcmd ... -v Dir="$env:TEMP\FileAuditorM2" ...` does not work from PowerShell: the argument is split at the drive colon and sqlcmd
  reports `Invalid argument`, so no database is created. It works through `cmd /c "sqlcmd -S (localdb)\MSSQLLocalDB -E -v Dir=""<folder>"" -i ""<script>"""`. Later fixture
  runs (Task 3 and the final drop) should use that form.

## Outstanding

- **Before the milestone's PR:** drop the fixture databases `FileAuditorM2A` and `FileAuditorM2B` when verification ends (IndexD still exists in `FileAuditorM2A`).

## Incidents

None yet.
