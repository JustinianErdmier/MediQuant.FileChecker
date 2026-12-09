# Milestone 2 — Missing Files Audit Across Tables: Design

**Date:** 2026-12-09

The master SDD ([`1-file-auditor-master-design.md`](../1-file-auditor-master-design.md)) stays the contract; this document records what milestone 2 changes and why, and the
SDD is amended in the same milestone. It builds on milestone 1 ([`milestone-1-sql-setup-tab-design.md`](milestone-1-sql-setup-tab-design.md)), which lets the user list several
databases and tables and, as a stopgap, audits only the first table.

## 1. Intent

Milestone 1 lets the user list every index table of a project. This milestone makes the Missing Files audit check **every listed table** in one run, and makes its report say,
table by table, which files are missing or unverified. The statistics on screen stay those of SDD §5.4, totalled over the tables, so the window does not change.

## 2. Goals, non-goals, anti-goals

- **Goals:** one run over every table of every database, in list order (approach 1, the user's); the report's header naming every table, and the Missing Files and Unverified
  Files sections repeated for each table with the table named in the heading (the user's); the varchar warning covering every table's path column.
- **Non-goals:** per-table statistics on screen; reading tables in parallel; matching a path across tables (a path listed in two tables is two rows to check and report, §4);
  any change to the Unindexed Files audit (milestone 3).
- **Anti-goals:** figures that stop adding up (SDD §6.2's sums must hold over the whole run); a report in which a problem file cannot be traced back to its table; an unreachable
  share probed again for every table.

## 3. Approach (approach 1, chosen with the user)

**One run that walks the tables in turn.** Every table is looked up and counted before any row is read, then each table is streamed through the one checking pipeline of SDD
§6.2–§6.3, in list order.

- **Type lookups first.** Under `Counting files...`, the path column type of every table is checked as SDD §6.2 describes, in list order, before any count. The first table
  whose column is refused or not found fails the run with SDD §6.2's errors, now naming the table: `The path column '<column>' of '<server>/<database>.<table>' is <type>. ...` and
  `The path column '<column>' was not found in '<server>/<database>.<table>'.`. No row is read and no report is written, as today. (Claude's: checking every table first means a bad
  third table fails in seconds, not after the first two tables have been checked.)
- **Counts next.** Still under `Counting files...`, `COUNT_BIG(*)` of every table. *Total files* (T) is their sum, fixed for the run, so the progress bar and *Remaining* cover the
  whole run from the start.
- **Then the rows**, table by table in list order, with the two statements of SDD §6.2 built from that table's names (its path column, and its ID column when it has one). The
  status reads `Checking files...` with one table and `Checking files (table <i> of <n>)...` with several (Claude's: a long run shows where it is).
- **One pipeline, one set of caches.** The checker's root cache and its cache of unreachable directories (SDD §6.3) are shared by every table, so a missing drive or a dead share is
  probed once for the whole run. The check of a file is unchanged.
- **De-duplication per table.** The key of SDD §6.2 (`PathKeySet`) gains the table: the table's position in the run is hashed ahead of the path and ID, so the same path in two
  tables is *Distinct* once in each and checked once for each, and a row is a *Duplicate* only of an earlier row of its own table. Within a table nothing changes.
- **Statistics** (SDD §5.4) are the run's totals: T is the sum of the counts; D, Dup, E, S, Found, Missing and U count across every table. Every sum of SDD §6.2 holds over the run,
  and `Not checked` is T − (Checked + Dup + E + S), never below zero, over the run.
- **Stop and failure** behave as SDD §6.4 says, for the run as a whole: Stop before the counts have all returned writes no report; a SQL failure while a later table streams writes
  a *Failed* report with everything read so far. A failure on any table ends the run; the remaining tables are not read.
- **The finished dialogue** is unchanged: its figures are the run's totals.

### Approaches considered

- **1 (chosen):** one run walking the tables in turn, as above.
- 2: a complete 2.0.0 audit per table, merged at the end. Reuses the most code, but the statistics, the progress and *Remaining* restart for each table, each table probes dead
  shares again, and Stop part-way through needs merging rules.
- 3: every table read at once. Faster only when the tables sit on different servers; it interleaves the rows and complicates Stop and the counts for a gain most projects will not
  see.

## 4. A path listed in two tables

Each table is audited on its own terms: a path in two tables is counted, checked and reported under each (Claude's, agreed in conversation as part of the playback). The two
checks share the caches of §3, so the second costs at most one file lookup. The report shows the file under both tables, which is the truth of both tables.

## 5. The report

The missing-files report keeps its title, its file name and SDD §7's rules, with three changes.

**The header** replaces the `Server:`, `Database:`, `Table:`, `Path column:` and `ID column:` lines with a `Tables:` block, one entry per table in list order, each entry's second
line indented two spaces past the value column:

```text
File Auditor Missing Report
===========================

Tables:          KDCSQL15/InterimBJC_Soarian_DocStorage._DMS_Generic_Index
                   Path column: MQ_FullPath   ID column: doc_id
                 KDCSQL15/InterimBJC_Soarian_DocStorage._DMS_Legacy_Index
                   Path column: FullPath      ID column: (none)
                 KDCSQL16/BJC_Scans.dbo._DMS_Scan_Index
                   Path column: ScanPath      ID column: scan_id
Empty files:     Reported as missing
Project folder:  D12345
...
```

**A table's name** is written `<server>/<database>.<table>`, with the table exactly as the user typed it (with or without a schema, without added brackets), so the name matches the
SQL Setup tab. (Claude's: the app does not look up a default schema; the user's example `server/database.schema.table` is what the report shows when the schema is typed.) The
path and ID columns in the second line are aligned across entries.

**The Summary** is unchanged: one block of the run's totals, mirroring the screen.

**The sections are repeated per table** (the user's), in list order. Each table gets a *Missing Files* section and an *Unverified Files* section, whose headings carry the table
after the count, separated by a middle dot (the user's form):

```text
Missing Files (200 · KDCSQL15/InterimBJC_Soarian_DocStorage._DMS_Generic_Index)
-------------------------------------------------------------------------------
[Empty (60)]
doc_id 10871   \\fs01\docs\2019\05\10871.tif
...

[Does not exist (140)]
...

Unverified Files (120 · KDCSQL15/InterimBJC_Soarian_DocStorage._DMS_Generic_Index)
----------------------------------------------------------------------------------
[Permission denied (100)]
...

Missing Files (0 · KDCSQL15/InterimBJC_Soarian_DocStorage._DMS_Legacy_Index)
----------------------------------------------------------------------------
No missing files.

Unverified Files (0 · KDCSQL15/InterimBJC_Soarian_DocStorage._DMS_Legacy_Index)
-------------------------------------------------------------------------------
No unverified files.
...
```

- Every table gets both sections, even with no problems, so each table visibly reads *No missing files.* / *No unverified files.* by SDD §7's rule (the user's: "the same logic
  for including either top-level group still applies"). The groups inside a section, their order and their omission when empty are as SDD §7 says.
- The heading's underline is as long as the heading. The heading is not wrapped in square brackets: square brackets mark the groups inside a section (the user's, confirmed
  after the design was written; their first example had wrapped the heading in them).
- The same form is used with one table, so a report's shape does not depend on how many tables a project has (Claude's).
- Each file line uses its own table's ID column (`<IdColumn> <IdValue>   <Path>`), or the path alone when its table has none.
- *[Path is empty in the index table]* is per table, built from that table's empty-path rows; a table without an ID column gets the line `Missing filepaths not listed because no
  ID column was specified` in its own section.
- A *Stopped* or *Failed* report lists every table: a table never reached reads *No missing files.* and *No unverified files.*, which, as in 2.0.0, means "none found in what was
  read"; the Summary's `Not checked:` line says how much was not read.

## 6. The varchar warning (SDD §6.1 step 4)

- Pre-flight looks up the path column type of every table whose column is not already remembered (the third point below). The lookups run concurrently, and the 30-second limit
  (`VarcharLookupTimeout`) applies to the whole set, so several tables on an unreachable server cost one wait, not one each (Claude's). A table whose lookup did not finish in time
  is left to the run, which reads its type itself, as today.
- With one `varchar` column the warning is today's, word for word. With several, it lists them (Claude's):

  ```text
  The path columns of these tables are varchar:
  KDCSQL15/InterimBJC_Soarian_DocStorage._DMS_Generic_Index   MQ_FullPath   varchar(400)
  KDCSQL16/BJC_Scans.dbo._DMS_Scan_Index                      ScanPath      varchar(max)

  The File Auditor prefers nvarchar columns. A varchar column may have changed some characters in its paths when they were stored. See "varchar Path Columns" in the user guide.

  Do you want to continue?
  ```

- *Continue* remembers every column listed, each by its own key (server, database, table and path column, trimmed, ignoring case), so a table added later is asked about on its own.
  *Cancel* stops the Start. The remembered answers are forgotten on *Close project*, *Open project...* and a fresh launch, as today.
- The lookups' results are handed to the run per table (`PreflightResult`, `AuditRequest`), so a table's type is not read twice; a table with no result is read by the run.

## 7. Code shape

Claude's, within SDD §9 and §12: `AuditRunner` takes the list of tables and runs §3's sequence; the types that carry one table's identity to the checks and the report (its index in
the run, its display name, its ID column) are the builder's to name. `CheckResult` and the empty-path IDs carry their table, so `ReportBuilder` can group by table. `RowCounts`
stays one set of totals. Milestone 1's stopgap (§7 there) is removed for this direction.

## 8. The SDD

Amend in this milestone: §5.4 (the totals), §5.5 (the `Checking files (table i of n)...` status), §6.1 step 4 (the warning over several columns), §6.2 (the sequence, the
key with its table, the errors naming the table), §6.4 (stop and failure over several tables), §7 (the header's `Tables:` block, the per-table sections, the table's display name)
and §10 (this milestone's decisions, the user's and Claude's marked apart).

## 9. Left to the builder

How the per-table statements share connections (one per database, or one per statement); the exact column alignment of the header's second lines and the warning's list. Everything
else above is decided.
