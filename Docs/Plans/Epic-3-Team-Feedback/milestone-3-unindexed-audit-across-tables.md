# Milestone 3 — Unindexed Files Audit Across Tables Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps
> use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the Unindexed Files audit check every file on disk against every listed table, so that a file is unindexed only when no table holds its path.

**Architecture:** `UnindexedAuditRunner` settles the path column type of every table, then reads each table's paths in list order into the one `IndexPathSet`. The folder walk, the
matching and the statistics do not change. Pre-flight's varchar warning looks up every table in both directions. The `Tables:` header block that the Missing report builds moves to
`ReportFormat`, so the two reports share it, and `IndexTarget.First` is removed.

**Tech Stack:** .NET 10, Avalonia 11.3 + Classic.Avalonia, CommunityToolkit.Mvvm, ErrorOr, Microsoft.Data.SqlClient.

**Spec:**
[`Docs/Specs/Epic-3-Team-Feedback/milestone-3-unindexed-audit-across-tables-design.md`](../../Specs/Epic-3-Team-Feedback/milestone-3-unindexed-audit-across-tables-design.md),
amending the SDD [`Docs/Specs/1-file-auditor-master-design.md`](../../Specs/1-file-auditor-master-design.md).

## Global Constraints

- Branch `feat/milestone-3-unindexed-audit-across-tables` (created with this plan).
- No package is added. No test project and no automated tests: a task is verified by a clean build and by running the app against the LocalDB fixture below. The controller drives
  the app with computer use and closes it afterwards; implementers leave those steps unticked and touch no database.
- Build: `dotnet build MediQuant.FileAuditor.slnx` must finish with 0 errors and no new warnings. Final validation: `dotnet clean MediQuant.FileAuditor.slnx; dotnet build
  MediQuant.FileAuditor.slnx`. Shell commands run in PowerShell.
- Code conventions of SDD §12, in full: one type per file in a folder mirroring its namespace; usings only in `Common/GlobalUsings.cs`; file-scoped namespaces; British English;
  XML doc comments on every type and member at every access level; no comment cites the SDD, a spec, a milestone or a section; lines ≤ 180 characters; every `if` braced; the switch
  convention (`default` throws `UnreachableException`). Do not add `[ UsedImplicitly ]`.
- Commits: `type(emoji): subject`, gitmoji map `feat`→✨, `fix`→🐛, `refactor`→♻️, `docs`→📝, `chore`→🔧; stage only the task's files; end each message with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Commit each task as it completes, without waiting for review. Commits are GPG-signed; never bypass signing.
- Every file is UTF-8 without a BOM. Markdown is hard-wrapped at 180 characters, measured with PowerShell `[string].Length`. Every new file under `Docs/` is registered in
  `MediQuant.FileAuditor.slnx`, in milestone order, in the same commit.
- Write the ledger `Docs/Ledgers/Epic-3-Team-Feedback/milestone-3-ledger.md` while executing: every ruling taken without the user and its cost if wrong, defects found in this
  plan, verification results, outstanding items by when to revisit, incidents.
- No background commands and no filesystem-wide searches in a subagent.
- Copy fixed by the spec, verbatim:
  - A table's display name is `IndexTarget.DisplayName`, `<server>/<database>.<table>`.
  - Status while loading: `Loading the index...` with one table; `Loading the index (table <i> of <n>)...` with several (`i` counts from 1).
  - Unindexed report header: a `Tables:` block replacing the `Server:`, `Database:`, `Table:` and `Path column:` lines, each entry's second line reading `Path column: <column>`,
    indented two spaces past the value column, with no `ID column:` part.
  - A SQL error while a table loads keeps its code and reads `<message>`, a blank line, `Table: <display name>`, as the Missing Files audit's errors do.

## Review Focus

1. A file whose path only the last table holds → *Indexed*, never reported (Task 1, Step 6).
2. A path held by two tables in different letter case → *Index paths* counts it once (Task 1, Step 6).
3. An `nvarchar` table beside a `varchar` one, and a `varchar` path with leading white space → each table's filter is built from its own column type, and neither loses a row (Task
   1, Step 6).
4. A later table whose path column is refused → the error names it, nothing loads (*Index paths* stays 0) and no report is written. A later table that fails while loading → the
   error names it, the partial *Index paths* stays on screen and no report is written (Task 1, Step 7).
5. *Stop* while a later table loads → status `Stopped`, no dialogue, no report, the partial *Index paths* kept (Task 1, Step 8).

## The LocalDB fixture

LocalDB is installed on the development machine (`(localdb)\MSSQLLocalDB`). Create `$env:TEMP\FileAuditorM3\Scan` holding one-byte files `a.txt`, `b.txt`, `c.txt`, `both.txt`,
`none.txt` and `skip.log`. Save this script to the session's scratchpad as `m3-fixture.sql` (never in the repository). From PowerShell, run it through `cmd`, because PowerShell
splits the `-v` argument: `cmd /c "sqlcmd -S (localdb)\MSSQLLocalDB -E -v Dir=""$env:TEMP\FileAuditorM3\Scan"" -i ""<scratchpad>\m3-fixture.sql"""`.

```sql
IF DB_ID('FileAuditorM3A') IS NOT NULL DROP DATABASE FileAuditorM3A;
IF DB_ID('FileAuditorM3B') IS NOT NULL DROP DATABASE FileAuditorM3B;
CREATE DATABASE FileAuditorM3A;
CREATE DATABASE FileAuditorM3B;
GO
USE FileAuditorM3A;
CREATE TABLE dbo.IndexA (doc_id int NULL, MQ_FullPath nvarchar(400) NULL);
INSERT dbo.IndexA VALUES (1, N'$(Dir)\a.txt'), (2, N'$(Dir)\both.txt'), (3, NULL), (4, N'C:\Elsewhere\other.txt');
CREATE TABLE dbo.IndexB (FullPath varchar(400) NULL);
INSERT dbo.IndexB VALUES (' $(Dir)\b.txt');
CREATE TABLE dbo.IndexD (FilePath char(50) NULL);
GO
USE FileAuditorM3B;
CREATE TABLE dbo.IndexC (scan_id int NULL, ScanPath nvarchar(400) NULL);
INSERT dbo.IndexC VALUES (10, N'$(Dir)\c.txt'), (11, UPPER(N'$(Dir)\both.txt'));
CREATE TABLE dbo.IndexE (Zero int NULL, BadPath AS CONVERT(nvarchar(400), 1 / Zero));
INSERT dbo.IndexE VALUES (0);
GO
```

The project for the runs: database `FileAuditorM3A` with tables `dbo.IndexA` (`MQ_FullPath`, ID `doc_id`) and `dbo.IndexB` (`FullPath`, no ID); database `FileAuditorM3B` with
`dbo.IndexC` (`ScanPath`, ID `scan_id`); folder `$env:TEMP\FileAuditorM3\Scan` with subfolders; File types `.txt`; no Exclude; a custom report location of
`$env:TEMP\FileAuditorM3`. Expected: Total files 5, Excluded 1, Index paths 4, Indexed 4, Unindexed 1 (`none.txt`), Unverified 0. Drop both databases and delete the folder when the
milestone's verification ends.

---

### Task 1: One index loaded from every table

**Files:**
- Create: `Docs/Ledgers/Epic-3-Team-Feedback/milestone-3-ledger.md`
- Modify: `Source/FileAuditor/Services/Auditing/UnindexedAuditRunner.cs`, `Services/Auditing/AuditRunner.cs`, `Services/Auditing/PreflightChecker.cs`,
  `Common/Errors/SqlErrors.cs`, `MediQuant.FileAuditor.slnx`

**Interfaces:**
- Consumes: `IndexTarget.All(AppSettings)`, `IndexTarget.DisplayName`, `AuditRequest.PathColumnTypes` (element *i* for the run's table *i*, null when not read),
  `PathColumnType.Check(string tableName, string column, found)`, `QueryBuilder.QuoteTarget` / `BuildPaths`, `IndexTableReader.ReadPathColumnTypeAsync` / `ReadPathsAsync`.
- Produces: `SqlErrors.WithTable(Error error, IndexTarget target)` returning an `Error` with the same code and the description `<description>\n\nTable: <display name>`; it
  replaces `AuditRunner`'s private `WithTable`.

- [x] **Step 1: Create the ledger** with the headings Rulings, Verification, Plan defects, Outstanding and Incidents, and register it in the `.slnx` after the milestone 2 ledger.
- [x] **Step 2: Move `WithTable`** from `AuditRunner` to `SqlErrors`, public, and point `AuditRunner` at it. Its behaviour does not change.
- [x] **Step 3: Load every table in `UnindexedAuditRunner.RunAsync`.** The folder canonicalisation before it, and everything from the `Checking files...` phase on, stay as they
  are.
  1. `IReadOnlyList<IndexTarget> targets = IndexTarget.All(settings)`; quote each and return the first error.
  2. Phase `Loading the index...`. For each table in order: its type (`request.PathColumnTypes` element when the list has one and it is not null, else `ReadPathColumnTypeAsync`; an
     error is returned through `SqlErrors.WithTable`), `PathColumnType.Check` (its errors unchanged, since they name the table), then `BuildPaths` with that table's own `convertTo`
     and the one canonical folder list. No path is read until every table has passed.
  3. For each table in order: set the phase from Global Constraints, then `ReadPathsAsync` into the one `IndexPathSet`, calling `progress.RecordIndexPath()` only when `paths.Add`
     returns true. The first error is returned through `SqlErrors.WithTable`; later tables are not read.
  4. A cancellation anywhere in 2 or 3 returns `AuditErrors.StoppedBeforeChecking`, as today.

  Update the method's and the type's XML docs.
- [x] **Step 4: Look up every table in pre-flight.** In `PreflightChecker.RunAsync` both directions pass `IndexTarget.All(settings)` to `ConfirmVarcharAsync`; correct the comment
  above it.
- [x] **Step 5: Build clean and commit.** `feat(✨): check files on disk against every listed table`
- [ ] **Step 6: Verify the run** (controller). Start on Unindexed Files: the varchar warning is today's one-column text (IndexB's `FullPath`); *Continue* gives the expected totals
  above. Press Start on Missing Files: no varchar warning, because the tabs share the remembered answers.
- [ ] **Step 7: Verify the failures** (controller), deleting the report first each time and confirming it is not recreated. Add `dbo.IndexD` (`FilePath`): the error names
  `(localdb)\MSSQLLocalDB/FileAuditorM3A.dbo.IndexD` as `char(50)`, and *Index paths* is 0. Replace it with `dbo.IndexE` (`BadPath`) in `FileAuditorM3B`, whose value fails only
  when read: the error is SQL Server's divide-by-zero message, a blank line and `Table: (localdb)\MSSQLLocalDB/FileAuditorM3B.dbo.IndexE`, and *Index paths* stays at 4. Remove it.
- [ ] **Step 8: Verify the status and Stop** (controller). Hold an exclusive lock on IndexC from a second connection for a minute (`BEGIN TRAN; SELECT 1 FROM dbo.IndexC WITH
  (TABLOCKX, HOLDLOCK); WAITFOR DELAY '00:01:00'; ROLLBACK`), then Start: the status reads `Loading the index (table 3 of 3)...` with *Index paths* at 3. Stop: status `Stopped`, no
  dialogue, no report.

### Task 2: The report names every table

**Files:**
- Modify: `Source/FileAuditor/Services/Reporting/ReportFormat.cs`, `Services/Reporting/ReportBuilder.cs`, `Services/Reporting/UnindexedReportBuilder.cs`,
  `Models/Auditing/IndexTarget.cs`

**Interfaces:**
- Consumes: `IndexTarget.All`, `ReportFormat.Labelled`, `ReportFormat.Indented(string value, int extra)`.
- Produces: `ReportFormat.AddTableLines(List<string> lines, IReadOnlyList<IndexTarget> targets, bool includeIdColumns)`.

- [x] **Step 1: Share the `Tables:` block.** Move `ReportBuilder.AddTables` to `ReportFormat.AddTableLines`. With ID columns it writes exactly what the Missing report has today;
  without them each second line is `Path column: <column>` alone, with no padding. `ReportBuilder` passes its tables' targets and `true`; its output must not change by a character.
- [x] **Step 2: Use it in the Unindexed report.** `UnindexedReportBuilder.AddHeader` calls it with `IndexTarget.All(settings)` and `false` in place of `AddConnectionLines`.
- [x] **Step 3: Remove what is now unused:** `ReportFormat.AddConnectionLines` and `IndexTarget.First`. Confirm no caller is left.
- [x] **Step 4: Build clean and commit.** `feat(✨): name every table in the unindexed report`
- [ ] **Step 5: Verify both reports** (controller). The Unindexed report's header lists IndexA, IndexB and IndexC, each with its `Path column:` line and no ID column, then
  `Folders:`; its Summary matches the screen and only `none.txt` is listed. The Missing report's `Tables:` block still has its aligned `ID column:` parts.

### Task 3: The SDD

**Files:**
- Modify: `Docs/Specs/1-file-auditor-master-design.md`, `Docs/Ledgers/Epic-3-Team-Feedback/milestone-3-ledger.md`, this plan (ticks)

- [ ] **Step 1: Amend the SDD** as the spec's §7 lists: §1 (both directions over several tables, exact mirrors), §5.4a (*Index paths* across tables), §5.5 (the loading status),
  §6.5.2 (every type first, then one set from every table, the filter per table), §6.5.4 (stop and failure while any table loads, the SQL error naming its table), §7.1 (the
  header's `Tables:` block, with the spec's example) and §10 (the user's decisions and Claude's marked apart, from the spec and the ledger's rulings). Also §6's introduction, §6.1
  (the Unindexed direction's varchar lookups), §6.2 and §9 (`IndexTarget.First` gone, `AddTableLines`, `SqlErrors.WithTable`). No text may still say that an audit reads only the
  first table, except as history in §10.
- [ ] **Step 2: Check the wrap and the encoding** of every changed Markdown file.
- [ ] **Step 3: Commit.** `docs(📝): record the Unindexed Files audit across tables in the design`
