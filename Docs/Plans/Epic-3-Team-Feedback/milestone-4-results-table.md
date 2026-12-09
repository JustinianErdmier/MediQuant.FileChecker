# Milestone 4 — Results Table Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps
> use checkbox (`- [ ]`) syntax for tracking.

**Goal:** After a completed Missing Files audit, add every file its report lists to the table `[_DMS_].[FileAuditResults]` in the database the file's index table lives in.

**Architecture:** `ResultRows` turns a finished `AuditReport` into rows grouped by database. `ResultsTableWriter` writes one database's rows in one transaction, creating the schema
and table first when they are missing. `MissingAuditRun` calls both once `AuditRunner` has returned a completed run, whose report is already on disk, so `AuditRunner`'s flow does
not change. A failed write travels back beside the run's status, never as its error.

**Tech Stack:** .NET 10, Avalonia 11.3 + Classic.Avalonia, CommunityToolkit.Mvvm, ErrorOr, Microsoft.Data.SqlClient (`SqlBulkCopy`).

**Spec:** [`Docs/Specs/Epic-3-Team-Feedback/milestone-4-results-table-design.md`](../../Specs/Epic-3-Team-Feedback/milestone-4-results-table-design.md), amending the SDD
[`Docs/Specs/1-file-auditor-master-design.md`](../../Specs/1-file-auditor-master-design.md).

## Global Constraints

- Branch `feat/milestone-4-results-table`.
- No package is added. No test project and no automated tests: a task is verified by a clean build and by running the app against the LocalDB fixture below. The controller drives
  the app; implementers leave those steps unticked and touch no database.
- The controller drives the app with **background** control only (the `app_*` tools), never full-screen control, which hides the user's other windows. Background clicks cannot open
  the menus, so enter the project through the on-screen buttons and boxes. A check that cannot be done this way is recorded in the ledger as not run.
- Build: `dotnet build MediQuant.FileAuditor.slnx` must finish with 0 errors and no new warnings. Final validation: `dotnet clean MediQuant.FileAuditor.slnx; dotnet build
  MediQuant.FileAuditor.slnx`. Shell commands run in PowerShell.
- Code conventions of SDD §12, in full: one type per file in a folder mirroring its namespace; usings only in `Common/GlobalUsings.cs`; file-scoped namespaces; British English;
  XML doc comments on every type and member at every access level; no comment cites the SDD, a spec, a milestone or a section; lines ≤ 180 characters; every `if` braced; the switch
  convention (`default` throws `UnreachableException`). Do not add `[ UsedImplicitly ]`.
- Commits: `type(emoji): subject`, gitmoji map `feat`→✨, `fix`→🐛, `refactor`→♻️, `docs`→📝, `chore`→🔧; stage only the task's files; end each message with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Commit each task as it completes, without waiting for review. Commits are GPG-signed; never bypass signing.
- Every file is UTF-8 without a BOM. Markdown is hard-wrapped at 180 characters, measured with PowerShell `[string].Length`. Every new file under `Docs/` is registered in
  `MediQuant.FileAuditor.slnx`, in milestone order, in the same commit.
- Write the ledger `Docs/Ledgers/Epic-3-Team-Feedback/milestone-4-ledger.md` while executing: every ruling taken without the user and its cost if wrong, defects found in this
  plan, verification results, outstanding items by when to revisit, incidents.
- No background commands and no filesystem-wide searches in a subagent.
- Both reports' text must not change by a character.
- Fixed by the spec, verbatim:
  - The table's columns and types, and the two `IF … IS NULL` creation statements, are the spec's §4. An existing table is never altered.
  - `AuditDirection` is `Missing Files`. `Outcome` is `Missing — <group>` or `Unverified — <group>`, with an em dash (U+2014) and the group's heading in the report, e.g.
    `Missing — Does not exist`, `Unverified — Path is empty in the index table`.
  - Status while writing: `Saving results...`
  - The failure dialogue is the spec's §3 text: the opening line, then for each failed database its `<server>/<database>` on one line and the message under it, then the closing
    line, with one blank line between each of these.

## Review Focus

1. An empty-path row whose ID is `NULL` → `FileId` is `NULL`, not blank text, and the report still lists it as before. The audit keeps these IDs as blank text today (Task 1, Step
   2; Task 2, Step 6).
2. A run that started at 10:00:00.700 → every row says 10:00:00, as the report's *Started* does. SQL Server would round it up to 10:00:01 (Task 1, Step 3; Task 2, Step 6).
3. A problem list larger than one batch → every row arrives, and either all of a database's rows are kept or none (Task 2, Steps 6 and 8).
4. A write that fails for a reason that is not a SQL error (a table of another shape makes `SqlBulkCopy` throw `InvalidOperationException`) → the run still reads `Completed` and
   the other databases are still written (Task 2, Step 8).
5. *Stop* while a database is being written → that database keeps nothing from this run, the databases already written keep theirs, the status reads `Completed` and no dialogue
   appears (Task 2, Step 9).

## The LocalDB fixture

LocalDB is installed on the development machine (`(localdb)\MSSQLLocalDB`). Create `$env:TEMP\FileAuditorM4\Files` holding a one-byte `found.txt` and a zero-byte `empty.txt`. Save
this script to the session's scratchpad as `m4-fixture.sql` (never in the repository), and run it through `cmd`, because PowerShell splits the `-v` argument:
`cmd /c "sqlcmd -S (localdb)\MSSQLLocalDB -E -v Dir=""$env:TEMP\FileAuditorM4\Files"" -i ""<scratchpad>\m4-fixture.sql"""`.

```sql
IF DB_ID('FileAuditorM4A') IS NOT NULL DROP DATABASE FileAuditorM4A;
IF DB_ID('FileAuditorM4B') IS NOT NULL DROP DATABASE FileAuditorM4B;
IF DB_ID('FileAuditorM4C') IS NOT NULL DROP DATABASE FileAuditorM4C;
CREATE DATABASE FileAuditorM4A;
CREATE DATABASE FileAuditorM4B;
CREATE DATABASE FileAuditorM4C;
GO
USE FileAuditorM4A;
CREATE TABLE dbo.IndexA (doc_id nvarchar(20) NULL, FilePath nvarchar(400) NULL);
INSERT dbo.IndexA VALUES
    (N'1', N'$(Dir)\found.txt'), (N'2', N'$(Dir)\gone.txt'), (N'3', N'$(Dir)\gone.txt'), (N'2', N'$(Dir)\gone.txt'), (N'4', N'$(Dir)\empty.txt'),
    (N'5', NULL), (NULL, NULL), (N'', N'   '), (N'6', N'SKIP'), (N'8', N'C:\bad?name.txt'), (NULL, N'$(Dir)\nullid.txt');
CREATE TABLE dbo.IndexB (FilePath nvarchar(400) NULL);
INSERT dbo.IndexB VALUES (NULL), (N'$(Dir)\gone2.txt');
GO
USE FileAuditorM4B;
CREATE TABLE dbo.IndexC (FilePath nvarchar(400) NULL);
INSERT dbo.IndexC SELECT TOP (25000) CONCAT(N'$(Dir)\big\', ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), N'.txt') FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b;
GO
USE FileAuditorM4C;
CREATE TABLE dbo.IndexD (FilePath nvarchar(400) NULL);
INSERT dbo.IndexD VALUES (N'$(Dir)\found.txt');
CREATE TABLE dbo.IndexE (Zero int NULL, FilePath AS CONVERT(nvarchar(400), 1 / Zero));
INSERT dbo.IndexE VALUES (0);
GO
```

The project for the runs, with path column `FilePath` throughout: `FileAuditorM4A` with `dbo.IndexA` (ID `doc_id`) and `dbo.IndexB` (no ID), `FileAuditorM4B` with `dbo.IndexC` (no
ID), `FileAuditorM4C` with `dbo.IndexD` (no ID); *Report empty files* ticked; a custom report location of `$env:TEMP\FileAuditorM4`.

Expected on screen: Total files 25,014, Distinct 25,008, Duplicates 1, Skipped 1, Found 2, Missing 25,005, Unverified `1 (4)`. Expected rows: 9 in `FileAuditorM4A`, 25,000 in
`FileAuditorM4B`, and no `_DMS_` schema in `FileAuditorM4C`. Drop the databases and delete the folder when the milestone's verification ends.

---

### Task 1: The rows and the writer

**Files:**
- Create: `Docs/Ledgers/Epic-3-Team-Feedback/milestone-4-ledger.md`, and under `Source/FileAuditor/`: `Models/Auditing/ResultRow.cs`, `Models/Auditing/DatabaseResults.cs`,
  `Services/Auditing/ResultRows.cs`, `Services/Sql/ResultsTableWriter.cs`
- Modify: `MediQuant.FileAuditor.slnx`, and under `Source/FileAuditor/`: `Models/Reporting/AuditedTable.cs`, `Services/Auditing/AuditRunner.cs`,
  `Services/Reporting/ReportBuilder.cs`, `Services/Reporting/ReportFormat.cs`

**Interfaces:**
- Consumes: `AuditReport`, `AuditedTable`, `CheckResult` (`Row`, `Outcome`, `TableIndex`), `ConnectionStrings.Build(server, database)`, `SqlErrors.QueryFailed(message)`.
- Produces:
  - `sealed record ResultRow(DateTimeOffset AuditedUtc, string AuditDirection, string? AuditStage, string SourceTable, string? FileId, string? FilePath, string Outcome)`.
  - `sealed record DatabaseResults(string Server, string Database, IReadOnlyList<ResultRow> Rows)` with `string DisplayName`, `<server>/<database>`, each part trimmed.
  - `static IReadOnlyList<DatabaseResults> ResultRows.Build(AuditReport report)`.
  - `static Task<ErrorOr<Success>> ResultsTableWriter.WriteAsync(DatabaseResults results, CancellationToken cancellationToken)`.

- [x] **Step 1: Create the ledger** with the headings Rulings, Verification, Plan defects, Outstanding and Incidents, and register it in the `.slnx` after the milestone 3 ledger.
- [x] **Step 2: Keep a `NULL` ID as `NULL`.** `AuditedTable.EmptyPathIds` becomes `IReadOnlyList<string?>?`, and `AuditRunner` collects `row.Id` as it is. `ReportBuilder` treats a
  null as `string.Empty` where it sorts and writes the IDs, so the report does not change.
- [x] **Step 3: Build the rows in `ResultRows.Build`.**
  1. One `DatabaseResults` per database with at least one row, databases in run order, and each database's rows table by table in run order. Two entries are the same database when
     their server and database, trimmed, match ignoring case.
  2. For each table: one row per `report.Problems` entry of that table; then, when `EmptyPathIds` is not null, one row per ID in it, with a null `FilePath` and the outcome
     `CheckOutcomes.UnverifiedPathEmpty`.
  3. `AuditedUtc` is `report.StartedUtc` with offset zero, its fraction of a second **cut off** before it reaches SQL Server, which would round it.
  4. `AuditStage` is null when `report.Settings.UseCustomReportLocation`, else the report's own label: make `ReportFormat.StageLabel(AuditStages)` public.
  5. `Outcome` takes its group from `ReportBuilder.GroupTitle`, made public: `Missing — ` before the two Missing outcomes, `Unverified — ` before the rest.
  6. `SourceTable` is the target's table name, trimmed. `FileId` and `FilePath` are the values as read, with no flattening.
- [x] **Step 4: Write them in `ResultsTableWriter.WriteAsync`.** One connection and one transaction:
  1. The spec's two creation statements, as one command in the transaction.
  2. The rows through one `SqlBulkCopy` in the same transaction, every column mapped by name and `ResultId` left to SQL Server. Send them as `DataTable`s of at most 10,000 rows,
     built one at a time so a very long list is never copied whole. The command and each batch time out after 120 seconds.
  3. `CommitAsync(CancellationToken.None)`, so a Stop cannot leave a commit half asked for. Anything before it that fails or is cancelled rolls back.

  When the token is cancelled, throw `OperationCanceledException`, as `IndexTableReader` does, whatever exception SqlClient raised. Otherwise every exception but
  `OutOfMemoryException` returns `SqlErrors.QueryFailed(exception.Message)`: a results table of another shape surfaces as an `InvalidOperationException`.
- [x] **Step 5: Build clean and commit.** `feat(✨): write an audit's problem files to a results table`

### Task 2: Save after the run, and show what failed

**Files:**
- Create: `Source/FileAuditor/ViewModels/Main/RunOutcome.cs`
- Modify: `Source/FileAuditor/ViewModels/Main/AuditRun.cs`, `MissingAuditRun.cs`, `UnindexedAuditRun.cs` and `MainWindowViewModel.cs` (same folder),
  `Source/FileAuditor/Services/Dialogues/DialogueService.cs`

**Interfaces:**
- Consumes: Task 1's `ResultRows.Build` and `ResultsTableWriter.WriteAsync`; `AuditProgress.Phase`.
- Produces:
  - `sealed record RunOutcome(string Status, string? Error, string? SaveError = null)`, replacing the `(string Status, string? Error)` tuple everywhere `AuditRun` and its
    subclasses return it.
  - `DialogueService.ShowFinishedAsync(string message, bool requestAttention)`.

- [x] **Step 1: Replace the tuple with `RunOutcome`.** No behaviour changes; the Unindexed run never sets `SaveError`.
- [x] **Step 2: Save in `MissingAuditRun.RunAsync`**, only when the report's `Result` is `Completed`. With no `DatabaseResults`, do nothing. Otherwise set the phase `Saving
  results...` and write each database in turn, trying the rest when one fails. `OperationCanceledException` ends the saving with no `SaveError`, dropping any failure before it.
  Otherwise, when any failed, `SaveError` is the dialogue text from Global Constraints. The status is `Completed` in every case.
- [x] **Step 3: Show it in `MainWindowViewModel.RunAuditAsync`.** In the branch that shows the finished dialogue (status `Completed`, no Stop requested), first show `SaveError`,
  when there is one, with `ShowRunFailedAsync`. The finished dialogue follows as usual, with `requestAttention` false when the error dialogue came first, so the sound and flash
  happen once.
- [x] **Step 4: Build clean and commit.** `feat(✨): save the missing files audit's results to each database`
- [ ] **Step 5: Create the fixture and enter the project** (controller).
- [ ] **Step 6: Verify a run** (controller). The expected figures and rows above. In `FileAuditorM4A`: both IDs of `gone.txt`; `Missing — Empty` for `4`; `Unverified — Invalid
  characters in path` for `8`; three empty-path rows with a `NULL` path and the IDs `5`, `NULL` and blank; `nullid.txt` and `gone2.txt` with a `NULL` ID; `AuditStage` `NULL`. Both
  databases hold one `AuditedUtc`, the report's *Started* in UTC. The report lists the empty-path IDs as milestone 3's would.
- [ ] **Step 7: Verify a second run and a failed run** (controller). A second run doubles both counts, under two `AuditedUtc` values. Then add `dbo.IndexE` under `FileAuditorM4C`
  and run: the divide-by-zero error appears, the report reads `Failed`, and neither count changes. Remove `dbo.IndexE`.
- [ ] **Step 8: Verify failed writes** (controller). In `FileAuditorM4A` replace the table with one holding only `ResultId int`. In `FileAuditorM4B` drop the table and the schema
  and add `CREATE TRIGGER NoTables ON DATABASE FOR CREATE_TABLE AS THROW 50000, 'No tables here.', 1;`. Run: one error dialogue lists both databases in order with their messages,
  then the finished dialogue; the status reads `Completed`, the report is written, and `FileAuditorM4B` still has no `_DMS_` schema. Drop the trigger and the `FileAuditorM4A`
  table, and run again: 9 rows and 25,000 rows, with no error.
- [ ] **Step 9: Verify Stop while saving** (controller). Hold an exclusive lock on `FileAuditorM4B`'s results table from a second connection for a minute (`BEGIN TRAN; SELECT TOP 1
  1 FROM [_DMS_].[FileAuditResults] WITH (TABLOCKX, HOLDLOCK); WAITFOR DELAY '00:01:00'; ROLLBACK`), then run: the status reads `Saving results...`. Stop: the status reads
  `Completed` at once, with no dialogue; the report is written, `FileAuditorM4A` has this run's 9 rows and `FileAuditorM4B` none. Repeat, closing the window and answering *Yes*
  instead: the app exits, with the same rows.
- [ ] **Step 10: Verify the audit stage** (controller), only if no `U:` drive is mapped: `subst U: $env:TEMP\FileAuditorM4`, untick Custom, set a project folder, and run;
  `AuditStage` reads `Interim`. Then `subst U: /D`. **If `U:` is mapped, do not run this**: it would write into the team's project share; record it as not run.

### Task 3: The SDD

**Files:**
- Modify: `Docs/Specs/1-file-auditor-master-design.md`, `Docs/Ledgers/Epic-3-Team-Feedback/milestone-4-ledger.md`, this plan (ticks)

- [ ] **Step 1: Amend the SDD** as the spec's §7 lists: §1 and §2 (the results table, the app's second output and the first thing it writes to SQL Server), §5.5 (`Saving
  results...`), §6.2 (its "SQL does nothing else" is about the audit's reads), §6.4 (the write after the report, the failure dialogue, Stop and the close question during it), §9
  (the new types; *Storage* and *No crash log* allow for the results table) and §10 (the user's decisions and Claude's marked apart, from the spec and the ledger's rulings). Also
  §5's end-of-run dialogues (the save error first, one sound). Add a section **§6.6 The results table** holding the spec's §4 and §5, so the table's shape is in the contract.
- [ ] **Step 2: Check the wrap and the encoding** of every changed Markdown file.
- [ ] **Step 3: Commit.** `docs(📝): record the results table in the design`
