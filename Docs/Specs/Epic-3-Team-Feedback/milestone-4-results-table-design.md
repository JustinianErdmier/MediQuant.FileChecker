# Milestone 4 — Results Table: Design

**Date:** 2026-12-09

The master SDD ([`1-file-auditor-master-design.md`](../1-file-auditor-master-design.md)) stays the contract; this document records what milestone 4 changes and why, and the
SDD is amended in the same milestone. It builds on milestone 2 ([`milestone-2-missing-audit-across-tables-design.md`](milestone-2-missing-audit-across-tables-design.md)), whose
per-table results it writes.

## 1. Intent

The report is the durable record of an audit, committed to the project's repository. The team also wants the **problem files in the database**, where the follow-up work happens:
after a Missing Files audit, every file the report lists as missing or unverified is added as a row to a results table in the database its index table lives in (the user's). The
report is still written and still carries the statistics; the table carries only the problem files, for follow-up (the user's).

## 2. Goals, non-goals, anti-goals

- **Goals:** a table `[_DMS_].[FileAuditResults]` in **each audited database**, holding the problem files of that database's tables (the user's); the table and its schema created
  by the app when they do not exist (the user's); rows only ever added, one run's rows sharing one timestamp (the user's); the columns of §4 (the user's, with *Outcome* proposed by
  Claude and accepted).
- **Non-goals:** the Unindexed Files audit's results (option A, the user's: milestone 5, a placeholder to brainstorm, decides where an unindexed file belongs); found files,
  duplicates or the statistics in the table (the report has them); deleting, updating or de-duplicating earlier rows; an option to turn the writing off (the user's: the app always
  assumes write access); a connection or permission test before the run.
- **Anti-goals:** a failed write that makes a valid audit look failed (the user's: the report is already written and the audit was valid, so the error is only shown); a run's rows
  that cannot be told apart from another run's; rows from a partial run that read as a complete list (§3).

## 3. When the rows are written

- **Only after a completed run** (Claude's). The table has no *Result* column, so rows from a stopped or failed run could not be told apart from a complete run's, and a follow-up
  that works from the latest timestamp would silently miss files. A stopped or failed run writes its report as today and nothing to the table.
- **After the report is written** and before the finished dialogue (SDD §6.4), under the status `Saving results...`. A report write failure (SDD §6.4) ends the run as today, and
  nothing is written to the table.
- **Database by database**, in list order, one connection and one transaction each, so a database gets all of its rows or none. A database whose tables have no problem files is
  not connected to at all (Claude's: nothing to add, and no table created just to stay empty).
- **The table is created at write time**, not in pre-flight (Claude's, following the user's rule that write access is assumed and a write failure only shows an error; a pre-flight
  check would instead stop a valid audit from starting): in the same transaction, before the rows, the schema and table are created when missing (§5).
- **Stop, or *Yes* to the close-mid-run question, while results are saved** cancels the databases not yet written; a database being written rolls back. The run's result stays
  *Completed*, its report stays as written, and no error is shown, since the user asked for the stop. (Claude's: saving is part of the run, so Stop stays enabled, as it is during
  `Writing report...`.)
- **A failed write** (connection, permission, an existing table of a different shape, a timeout) does not change the result or the report. When every database has been tried, one
  error dialogue lists each database that failed and SQL Server's message (the user's: "simply display the error message"):

  ```text
  The audit's results could not be saved to the results table of:

  KDCSQL16/BJC_Scans
  Cannot insert the value NULL into column 'FilePath' ...

  The audit report was written and is complete.
  ```

  The dialogue comes before the finished dialogue, which follows as usual. The end-of-run sound and flash (SDD §5) go with the first of the two dialogues, once (Claude's).

## 4. The table

```sql
CREATE TABLE [_DMS_].[FileAuditResults]
(
    [ResultId]       bigint IDENTITY (1, 1) NOT NULL CONSTRAINT [PK_FileAuditResults] PRIMARY KEY,
    [AuditedUtc]     datetimeoffset(0)      NOT NULL,
    [AuditDirection] nvarchar(20)           NOT NULL,
    [AuditStage]     nvarchar(20)           NULL,
    [SourceTable]    nvarchar(300)          NOT NULL,
    [FileId]         nvarchar(max)          NULL,
    [FilePath]       nvarchar(max)          NULL,
    [Outcome]        nvarchar(100)          NOT NULL
);
```

| Column           | Holds                                                                                                                       | Whose          |
|------------------|-----------------------------------------------------------------------------------------------------------------------------|----------------|
| `ResultId`       | A row number, so every row has a key                                                                                        | Claude's       |
| `AuditedUtc`     | The run's start, the report's *Started* time, in UTC with offset `+00:00`, to the second; the same for every row of one run | the user's     |
| `AuditDirection` | `Missing Files` (later `Unindexed Files`, milestone 5)                                                                      | the user's     |
| `AuditStage`     | `Interim` or `Final`, as the report's *Audit stage*; `NULL` with a custom report location, where the report has no stage    | the user's     |
| `SourceTable`    | The index table the row came from, as typed on the SQL Setup tab (the database is the one the results table is in)          | the user's     |
| `FileId`         | The row's ID, as read; `NULL` when its table has no ID column or the ID is `NULL`                                           | the user's     |
| `FilePath`       | The path, as read; `NULL` for a row whose path is empty                                                                     | the user's     |
| `Outcome`        | The report group, e.g. `Missing — Does not exist`, `Missing — Empty`, `Unverified — Permission denied`                      | Claude's, kept |

- **Types** (Claude's): `datetimeoffset(0)` because the report's *Started* is shown to the second, so a row's timestamp matches its report exactly; `nvarchar(max)` for the ID and
  the path, which are read as text of any length; `nvarchar(300)` holds the longest `schema.table` SQL Server allows. The user asked for `AuditedUtc` as a `datetimeoffset`.
- **Outcome** uses the outcome names of SDD §6.3, with an em dash (U+2014) between the two words as there. *Unverified — Other errors* carries no system message; the report has it.
- **Creation** (the user's: "created by the app if it doesn't exist"; the schema too, Claude's):

  ```sql
  IF SCHEMA_ID(N'_DMS_') IS NULL EXEC (N'CREATE SCHEMA [_DMS_];');
  IF OBJECT_ID(N'[_DMS_].[FileAuditResults]', N'U') IS NULL CREATE TABLE ... ;   -- as above
  ```

  An existing table is used as it is, never altered. One whose columns differ fails the write with SQL Server's message (§3).

## 5. Which rows

The table holds what the report lists, one row per line under *Missing Files* and *Unverified Files*, per table:

- **Missing and Unverified files**: one row per distinct key that was checked and not found (SDD §6.2), so a path with several IDs is one row per ID, as in the report.
- **Empty-path rows** (*Path is empty in the index table*): one row per row read, with its ID and a `NULL` path, when the table has an ID column. Without an ID column the report
  lists none of them, and neither does the table (Claude's: a row with neither an ID nor a path cannot be followed up).
- **Not** found files, duplicates or skip markers, which the report does not list either.

The rows are added with SQL Server's bulk copy (`SqlBulkCopy`, in `Microsoft.Data.SqlClient` already, so no package is added), because a run can produce tens of thousands of
problem files (Claude's).

## 6. Code shape

Claude's, within SDD §9 and §12: a static `ResultsTableWriter` in `Services/Sql/`, returning `ErrorOr` per database; the statements built in one place (as `QueryBuilder` builds the
audit's); a `ResultRow` model in `Models/Auditing/`. The run hands the writer the problems it already keeps for the report, grouped by table and database. The writing happens in
the run, after the report, so Stop and the status bar need nothing new.

## 7. The SDD

Amend in this milestone: §1 and §2 (the results table as a second output of the Missing Files audit; the app now writes to SQL Server), §6.2 (its "SQL does nothing else" is about
the audit's reads), §5.5 (`Saving results...`), §6.4 (the write after the report, its failure dialogue, Stop during it), §9 (the new types; *Storage*: the app now also writes to
the audited databases) and §10.

## 8. Left to the builder

The bulk copy's batch size and timeout, and the exact wording of the failure dialogue's lines beyond those shown. Everything else above is decided.
