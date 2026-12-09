# Milestone 1 Ledger — SQL Setup Tab

**Date:** 2026-12-09

Ledger for [`Docs/Plans/Epic-3-Team-Feedback/milestone-1-sql-setup-tab.md`](../../Plans/Epic-3-Team-Feedback/milestone-1-sql-setup-tab.md), executed on branch
`feat/milestone-1-sql-setup-tab`.

## Rulings

- **Task 1 — a project file that holds `Databases` ignores the flat keys entirely.** Cost if wrong: a hand-merged file carrying both shapes loses its flat values on open.
- **Task 1 — the old groups' ApplyTo edits the first table's database in place** (the first database that has a table, else the first) and keeps every other
  database and table, instead of collapsing the list to one entry; it adds no entry while every field is blank and drops one the user blanks again. Cost if wrong: none for a
  one-table project; a hand-edited multi-table file keeps its extra entries rather than losing them.

## Plan defects

None found so far.

## Outstanding

None so far.

## Incidents

None.
