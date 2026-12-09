# Milestone 2 Ledger — The Missing Files Audit Across Tables

**Date:** 2026-12-09

Ledger for [`Docs/Plans/Epic-3-Team-Feedback/milestone-2-missing-audit-across-tables.md`](../../Plans/Epic-3-Team-Feedback/milestone-2-missing-audit-across-tables.md), executed on
branch `feat/milestone-2-missing-audit-across-tables`. It is the recovery map for the milestone: every ruling taken without the user and what it costs if wrong, the defects found
in the plan, what is still outstanding and when to revisit it, and the incidents.

## Rulings

- **Task 1 — the Unindexed audit's errors take the new wording too.** `UnindexedAuditRunner` passes `target.DisplayName` to `PathColumnType.Check`, so a refused or misspelt path
  column reads `The path column '<column>' of '<server>/<database>.<table>' is <type>...` in both directions rather than the Unindexed audit keeping the old text. Cost if
  wrong: the Unindexed audit's two errors would name only the table as typed; one argument per call site reverts it.

## Plan defects

None yet.

## Outstanding

None yet.

## Incidents

None yet.
