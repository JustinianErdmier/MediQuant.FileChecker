# Milestone 3 — Unindexed Files Audit Across Tables: Design

**Date:** 2026-12-09

The master SDD ([`1-file-auditor-master-design.md`](../1-file-auditor-master-design.md)) stays the contract; this document records what milestone 3 changes and why, and the
SDD is amended in the same milestone. It builds on milestones 1 and 2 ([`milestone-1-sql-setup-tab-design.md`](milestone-1-sql-setup-tab-design.md),
[`milestone-2-missing-audit-across-tables-design.md`](milestone-2-missing-audit-across-tables-design.md)).

## 1. Intent

The Unindexed Files audit asks the reverse of the Missing Files audit: is every file on disk in the index? With several index tables, the user's answer is that the two audits must
stay **exact mirrors** of each other. A file on disk is *indexed* when at least one table, in any listed database, holds its path, and *unindexed* only when none does. Every
folder is checked against every table; the user does not choose which tables a folder is checked against, because that would break the symmetry of the two audits and defeat
their purpose (the user's). The report works as it does today.

## 2. Goals, non-goals, anti-goals

- **Goals:** the index loaded from every table of every database into the one index set; the folder walk, the matching and the statistics unchanged; the report's header naming
  every table.
- **Non-goals:** mapping folders to tables; saying in the report which table indexes a file (an indexed file is not reported at all); recording unindexed files in a results
  table (milestone 5, a placeholder).
- **Anti-goals:** a file reported unindexed when any table holds its path (SDD §2's anti-goal, now across tables); a folder filter that drops a row one table needs.

## 3. Loading the index

Status `Loading the index...` with one table, `Loading the index (table <i> of <n>)...` with several (Claude's, as milestone 2's `Checking files` status).

- **Type lookups first**, for every table in list order, before any path is loaded, with SDD §6.2's errors naming the table as milestone 2 words them (§3 there). A refused or
  missing column fails the run before anything loads, so no report, as today.
- **Then each table in list order** is read with SDD §6.5.2's statement, built from that table's names, with the same prefix filter (the same canonical folder list, the same
  white-space clause, the same `varchar` conversion inside the filter, decided per table from that table's column type). Each path goes into the **one** `IndexPathSet`, trimmed,
  upper-cased and hashed as today.
- **Index paths** (SDD §5.4a) is the number of distinct keys in that one set, so a path held by two tables counts once. It counts up live across the tables.
- **Stop or failure while loading** (any table) behaves as SDD §6.5.4 says for the load: no report, the partial *Index paths* left on screen.
- Then the walk runs exactly as today (SDD §6.5.3): a file is indexed when its key is in the set, whichever table put it there.

No approaches were weighed: one set filled from every table is the only design that keeps the audit a mirror of the Missing Files audit and leaves the walk untouched.

## 4. The varchar warning

The same as milestone 2 (§6 there): one lookup per table not yet remembered, run concurrently under one 30-second limit; today's text for one `varchar` column, the list for
several; each column remembered on its own; the results handed to the run per table. The Unindexed tab and the Missing Files tab share the remembered answers, as today.

## 5. The report

Title, file name, Summary and sections as SDD §7.1 says. The header's `Server:`, `Database:`, `Table:` and `Path column:` lines become a `Tables:` block, one entry per table in
list order, its table named as milestone 2 names it, with its path column (there is no ID column line, as today):

```text
File Auditor Unindexed Report
=============================

Tables:          KDCSQL15/InterimBJC_Soarian_DocStorage._DMS_Generic_Index
                   Path column: MQ_FullPath
                 KDCSQL16/BJC_Scans.dbo._DMS_Scan_Index
                   Path column: ScanPath
Folders:         U:\Projects\D12345\Images (with subfolders)
...
```

`Index paths:` in the Summary is the distinct paths across every table, as on screen.

## 6. Code shape

Claude's: `UnindexedAuditRunner` loads each table into the one set in turn; `IndexTableReader`'s path-only read is called once per table. The milestone 1 stopgap is removed for
this direction, so after this milestone nothing audits only the first table.

## 7. The SDD

Amend in this milestone: §1 (the two directions over several tables), §5.4a (*Index paths* across tables), §5.5 (the loading status), §6.5.2 (one set from every table, the
filter per table), §6.5.4 (stop and failure while any table loads), §7.1 (the header's `Tables:` block) and §10.

## 8. Left to the builder

Nothing beyond the builder's usual calls (SDD §11).
