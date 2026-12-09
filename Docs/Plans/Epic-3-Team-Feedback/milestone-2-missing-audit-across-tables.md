# Milestone 2 — Missing Files Audit Across Tables Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps
> use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the Missing Files audit check every listed table of every database in one run, and write its report table by table, with the varchar warning covering every
table's path column.

**Architecture:** `AuditRunner` looks up the path column type of every table, then counts every table, then streams the tables in list order through its one bounded channel and
one `FileChecker`, so the checker's caches and the statistics span the run. Each channel item carries its table's position, which `PathKeySet` hashes into the key and
`CheckResult` carries to the report. `AuditReport` gains one `AuditedTable` per table (its target and its empty-path rows), and `ReportBuilder` writes a `Tables:` header block
and a Missing / Unverified pair of sections per table. Pre-flight's varchar lookup runs for every table concurrently under one timeout and hands the run a type per table. The
Unindexed Files audit keeps its milestone 1 stopgap (`IndexTarget.First`) until milestone 3.

**Tech Stack:** .NET 10, Avalonia 11.3 + Classic.Avalonia, CommunityToolkit.Mvvm, ErrorOr, Microsoft.Data.SqlClient.

**Spec:** [`Docs/Specs/Epic-3-Team-Feedback/milestone-2-missing-audit-across-tables-design.md`](../../Specs/Epic-3-Team-Feedback/milestone-2-missing-audit-across-tables-design.md),
amending the SDD [`Docs/Specs/1-file-auditor-master-design.md`](../../Specs/1-file-auditor-master-design.md).

## Global Constraints

- Branch `feat/milestone-2-missing-audit-across-tables` (created with this plan).
- No package is added. No test project and no automated tests: a task is verified by a clean build and by running the app against the LocalDB fixture below, driven with computer
  use and then closed. Subagents have been refused computer use before; when that happens the controller drives the app and the implementer reports what it could not run.
- Build: `dotnet build MediQuant.FileAuditor.slnx` must finish with 0 errors and no new warnings. Final validation: `dotnet clean MediQuant.FileAuditor.slnx; dotnet build
  MediQuant.FileAuditor.slnx`. Shell commands run in PowerShell.
- Code conventions of SDD §12, in full: one type per file in a folder mirroring its namespace; usings only in `Common/GlobalUsings.cs`; file-scoped namespaces; British English;
  XML doc comments on every type and member at every access level; no comment cites the SDD, a spec, a milestone or a section; lines ≤ 180 characters; every `if` braced; the switch
  convention (`default` throws `UnreachableException`). Do not add `[ UsedImplicitly ]`.
- Commits: `type(emoji): subject`, gitmoji map `feat`→✨, `fix`→🐛, `refactor`→♻️, `docs`→📝, `chore`→🔧; stage only the task's files; end each message with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Commit each task as it completes, without waiting for review.
- Markdown (SDD, ledger) is hard-wrapped at 180 characters; measure with PowerShell `[string].Length`. Every new file under `Docs/` is registered in `MediQuant.FileAuditor.slnx`
  in its `/Docs/...` solution folder, in milestone order, in the same commit.
- Write the ledger `Docs/Ledgers/Epic-3-Team-Feedback/milestone-2-ledger.md` while executing: every ruling taken without the user and its cost if wrong, defects found in this
  plan, outstanding items by when to revisit, incidents.
- No background commands and no filesystem-wide searches. Close the app after each run (a running app locks the build output). Drop the fixture databases when the milestone's
  verification is done.
- Copy fixed by the spec, verbatim (`·` is U+00B7 MIDDLE DOT):
  - A table's display name: `<server>/<database>.<table>`, each part as stored, trimmed, the table as typed (no brackets added, no schema looked up).
  - Status: `Checking files...` with one table; `Checking files (table <i> of <n>)...` with several (`i` counts from 1).
  - Errors: `The path column '<column>' of '<display name>' is <type>. The File Auditor expects an nvarchar or varchar column.` and
    `The path column '<column>' was not found in '<display name>'.`
  - Report header: a `Tables:` block replacing the `Server:`, `Database:`, `Table:`, `Path column:` and `ID column:` lines (spec §5), the second line of each entry
    `Path column: <column>   ID column: <column or (none)>`, indented two spaces past the value column, the `ID column:` parts aligned across entries.
  - Section headings: `Missing Files (<n> · <display name>)` and `Unverified Files (<n> · <display name>)`, underlined with `-` to the heading's length, no square brackets.
  - The varchar warning with several columns (one column keeps today's text word for word):
    `The path columns of these tables are varchar:` / one line per table, `<display name>   <column>   <type>` aligned in columns / blank line /
    `The File Auditor prefers nvarchar columns. A varchar column may have changed some characters in its paths when they were stored. See "varchar Path Columns" in the user guide.`
    / blank line / `Do you want to continue?`

## Review Focus

1. A path listed in two tables → *Distinct* once in each, checked for each, listed under both tables' sections; never a *Duplicate* across tables (Task 2, Step 5).
2. A table without an ID column next to tables with one, each with an empty-path row → each table's *[Path is empty in the index table]* group shows only its own rows: IDs for
   the ID tables, the `Missing filepaths not listed because no ID column was specified` line for the other (Task 2, Step 5).
3. The third table's path column refused (`char`) or misspelt → the run fails at once with the error naming `<server>/<database>.<table>`, no report is written, and tables 1 and
   2 are not read (Task 2, Step 6).
4. Two tables on an unreachable server → pre-flight's lookups wait once together, not once each, and the Start then proceeds to the run (Task 3, Step 4).
5. Two varchar tables answered *Continue*, then Start again → no warning; a third varchar table added → warned about that table alone, with the one-column text (Task 3, Step 4).

## The LocalDB fixture

LocalDB is installed on the development machine (`(localdb)\MSSQLLocalDB`). Save this script to the session's scratchpad as `m2-fixture.sql` (never in the repository) and run
it with `sqlcmd -S "(localdb)\MSSQLLocalDB" -E -v Dir="$env:TEMP\FileAuditorM2" -i <scratchpad>\m2-fixture.sql`, after creating the folder with a non-empty `present.txt` and a
zero-byte `empty.txt`:

```sql
IF DB_ID('FileAuditorM2A') IS NOT NULL DROP DATABASE FileAuditorM2A;
IF DB_ID('FileAuditorM2B') IS NOT NULL DROP DATABASE FileAuditorM2B;
CREATE DATABASE FileAuditorM2A;
CREATE DATABASE FileAuditorM2B;
GO
USE FileAuditorM2A;
CREATE TABLE dbo.IndexA (doc_id int NULL, MQ_FullPath nvarchar(400) NULL);
INSERT dbo.IndexA VALUES (1, N'$(Dir)\present.txt'), (2, N'$(Dir)\missing1.txt'), (3, NULL),
                         (4, N'$(Dir)\present.txt'), (2, N'$(Dir)\missing1.txt'), (5, N'$(Dir)\empty.txt');
CREATE TABLE dbo.IndexB (FullPath varchar(400) NULL);
INSERT dbo.IndexB VALUES ('$(Dir)\present.txt'), ('$(Dir)\missing1.txt'), ('');
CREATE TABLE dbo.IndexD (FilePath char(50) NULL);
GO
USE FileAuditorM2B;
CREATE TABLE dbo.IndexC (scan_id int NULL, ScanPath nvarchar(400) NULL);
INSERT dbo.IndexC VALUES (10, N'$(Dir)\missing2.txt'), (11, N'$(Dir)\present.txt');
GO
```

The project for the runs: database `(localdb)\MSSQLLocalDB` / `FileAuditorM2A` with tables `dbo.IndexA` (`MQ_FullPath`, ID `doc_id`) and `dbo.IndexB` (`FullPath`, no ID);
database `(localdb)\MSSQLLocalDB` / `FileAuditorM2B` with `dbo.IndexC` (`ScanPath`, ID `scan_id`); *Report empty (zero-byte) files as missing* ticked; a custom report location
of `$env:TEMP\FileAuditorM2`. Expected totals: Total files 11, Distinct 8, Duplicates 1, Found 4, Missing 4, Unverified `0 (2)`, Skipped 0. Drop both databases when the
milestone's verification ends.

---

### Task 1: Tables named in errors, and the per-table key

No behaviour changes yet beyond the error wording; this task gives the later tasks a table's display name, the run's table list and a key that knows its table.

**Files:**
- Create: `Docs/Ledgers/Epic-3-Team-Feedback/milestone-2-ledger.md`
- Modify: `Source/FileAuditor/Models/Auditing/IndexTarget.cs`, `Common/Errors/SqlErrors.cs`, `Services/Sql/PathColumnType.cs`, `Services/Auditing/PathKeySet.cs`,
  `Services/Auditing/AuditRunner.cs`, `Services/Auditing/UnindexedAuditRunner.cs`, `Services/Auditing/PreflightChecker.cs`, `MediQuant.FileAuditor.slnx`

**Interfaces:**
- Produces: `IndexTarget.DisplayName` (`string`, `<server>/<database>.<table>`, each part trimmed); `static IReadOnlyList<IndexTarget> IndexTarget.All(AppSettings settings)`
  (every table of every database, databases in list order and each database's tables in list order; `First` stays for the Unindexed audit); `SqlErrors.PathColumnUnsupported(string
  column, string table, string type)` and `SqlErrors.PathColumnNotFound(string column, string table)`, `table` being a display name; `PathColumnType.Check(string tableName, string
  column, (string TypeName, short MaxLength)? found)`, `tableName` being the display name; `PathKeySet.Add(int tableIndex, string path, string? id, bool hasIdColumn)`.

- [x] **Step 1: Create the ledger** with the four headings CLAUDE.md requires (Rulings, Plan defects, Outstanding, Incidents) and register it in the `.slnx` after the milestone 1
  ledger.
- [x] **Step 2: Add `DisplayName` and `All` to `IndexTarget`.** Update the type's summary: it is one file index table a run audits, no longer "the one".
- [x] **Step 3: Reword the two errors** to the copy in Global Constraints, with the parameters above, and rename `PathColumnType.Check`'s `table` parameter to `tableName`.
  Every caller passes `target.DisplayName`: `AuditRunner`, `UnindexedAuditRunner` and `PreflightChecker.ConfirmVarcharAsync`. The Unindexed audit's errors take the new wording
  too, so both directions word them alike (record the ruling).
- [x] **Step 4: Put the table into `PathKeySet`'s key.** `PrefixLength` becomes 5: the table index as two characters (`tableIndex & 0xFFFF`, `tableIndex >>> 16`), then the path's
  length as two characters, then the ID flag, then the text as today. Update the remarks: the same path in two tables gives two keys. `AuditRunner` passes `0` until Task 2.
- [x] **Step 5: Build.** `dotnet build MediQuant.FileAuditor.slnx` → 0 errors, no new warnings.
- [x] **Step 6: Commit.** `refactor(♻️): name the table in path column errors and key paths by table`

### Task 2: One run over every table, reported table by table

**Files:**
- Create: `Source/FileAuditor/Models/Reporting/AuditedTable.cs`
- Modify: `Models/Auditing/CheckResult.cs`, `Models/Auditing/AuditRequest.cs`, `Models/Auditing/PreflightResult.cs`, `Models/Reporting/AuditReport.cs`,
  `Services/Auditing/AuditRunner.cs`, `Services/Auditing/UnindexedAuditRunner.cs`, `Services/Auditing/PreflightChecker.cs`, `Services/Reporting/ReportBuilder.cs`,
  `Services/Reporting/ReportFormat.cs`, `ViewModels/Main/MainWindowViewModel.cs`

**Interfaces:**
- Consumes: Task 1's `IndexTarget.All`, `DisplayName`, `PathKeySet.Add(int, …)`.
- Produces: `CheckResult.TableIndex` (`public int TableIndex { get; init; }`, the position of the row's table in the run, set with `with` after `FileChecker.Check`, which is
  unchanged); `public sealed record AuditedTable(IndexTarget Target, long EmptyPaths, IReadOnlyList<string>? EmptyPathIds)` (`EmptyPathIds` null when the table has no ID column);
  `AuditReport`'s last parameter `EmptyPathIds` replaced by `IReadOnlyList<AuditedTable> Tables`, one per table of the run in run order, unreached tables included with 0 and an
  empty list (or null); `AuditRequest(AppSettings Settings, ReportPath ReportPath, IReadOnlyList<ErrorOr<(string TypeName, short MaxLength)?>?>? PathColumnTypes = null)` and
  `PreflightResult(ReportPath ReportPath, IReadOnlyList<ErrorOr<(string TypeName, short MaxLength)?>?> PathColumnTypes)`, element *i* being pre-flight's read for the run's table
  *i* (null when not read). Until Task 3, pre-flight returns a one-element list (its read of the first table), which is table 0 of both directions.

- [x] **Step 1: Hand the types over per table.** Change `AuditRequest`, `PreflightResult`, `PreflightChecker.RunAsync`'s return (`[read]`), and the `new AuditRequest(...)` in
  `MainWindowViewModel`. `UnindexedAuditRunner` takes `request.PathColumnTypes?.FirstOrDefault()` in place of `request.PathColumnType`.
- [x] **Step 2: Rework `AuditRunner.RunAsync` into the spec's sequence (§3):**
  1. `IReadOnlyList<IndexTarget> targets = IndexTarget.All(settings)`; quote each (`QueryBuilder.QuoteTarget`) and return the first error.
  2. Phase `Counting files...`. For each table in order: its type (`request.PathColumnTypes` element when present and not null, else `IndexTableReader.ReadPathColumnTypeAsync`),
     `PathColumnType.Check(target.DisplayName, …)`, `QueryBuilder.Build`; the first error returns at once. Then, for each table in order, `CountRowsAsync`; the first error
     returns. A cancellation anywhere in this step returns `AuditErrors.StoppedBeforeChecking`. `progress.SetTotal(sum)`.
  3. One `FileChecker`, one `PathKeySet`, one channel of `(int TableIndex, IndexRow Row)`, one `Parallel.ForEachAsync` consumer as today, which adds
     `result with { TableIndex = item.TableIndex }` to the problems. The producer reads the tables in order on one task, setting the phase from Global Constraints before each
     table, and stops at the first table whose `ReadAsync` returns an error (that error is the run's read result; the remaining tables are not read).
  4. `Classify` takes the table index, that table's `HasIdColumn`, and per-table empty-path state: a `long[]` of counts and a `List<string>?[]` of IDs (null for a table with no
     ID column), both written by the producer only.
  5. The ending is today's: stop, failure, the nothing-read rule (`Distinct is 0 && RowsHandled is 0` over the run) and the report, built with one `AuditedTable` per table.
- [x] **Step 3: Write the header's `Tables:` block** (spec §5). Add `ReportFormat.Indented(string value, int extra)`, which puts `value` at the value column plus `extra` spaces
  and trims the end. The first entry's name is `Labelled("Tables:", …)`, later names `Indented(…, 0)`, every second line `Indented(…, 2)` with `Path column: <column>` padded to
  the longest such part plus `ReportFormat.ColumnGap` before `ID column: …`. `ReportFormat.AddConnectionLines` stays for the Unindexed report.
- [x] **Step 4: Repeat the sections per table** (spec §5): for each `AuditedTable` in order, the Missing Files section then the Unverified Files section, a blank line between
  every two sections. Each section takes only the problems whose `TableIndex` is the table's position; the heading is `<title> (<n> · <display name>)`; the empty-path group
  uses the table's `EmptyPaths` and `EmptyPathIds`; file lines and empty-path lines use the table's own ID column. The Summary is unchanged. Check `ReportWriter` writes UTF-8 so
  the middle dot survives.
- [ ] **Step 5: Verify against the LocalDB fixture.** Build, create the fixture, set up the project above in the app and press Start on Missing Files. Expect the totals above in
  the Audit group and the finished dialogue, the status showing `Checking files (table i of 3)...` while it runs (it may be brief), and a report whose header lists the three
  tables with aligned `ID column:` parts, then six sections in the order IndexA, IndexB, IndexC. IndexA: Missing 2 (`[Empty (1)]` `doc_id 5`, `[Does not exist (1)]` `doc_id 2`),
  Unverified 1 (`[Path is empty in the index table (1)]` `doc_id 3`). IndexB: Missing 1 (the path alone), Unverified 1 with the no-ID-column line. IndexC: Missing 1
  (`scan_id 10`), Unverified 0, `No unverified files.` The `present.txt` path is Found in all three tables (Review Focus 1); `missing1.txt` is listed under both IndexA and IndexB.
- [ ] **Step 6: Verify a refused third table.** Add `dbo.IndexD` (`FilePath`, no ID) to `FileAuditorM2A` and Start: the error dialogue reads `The path column 'FilePath' of
  '(localdb)\MSSQLLocalDB/FileAuditorM2A.dbo.IndexD' is char(50). …` and no report is written (delete the earlier report first, and confirm it is not recreated). Edit the column to
  `NoSuchColumn`: the not-found error names the same table. Remove `IndexD` again. Close the app.
- [x] **Step 7: Build clean, record the rulings and the results in the ledger, and commit.** `feat(✨): audit every listed table for missing files and report each one`

### Task 3: The varchar warning over every table

**Files:**
- Modify: `Source/FileAuditor/Services/Auditing/PreflightChecker.cs`, `Services/Settings/ProjectSettingsService.cs`

**Interfaces:**
- Consumes: Task 1's `IndexTarget.All`; Task 2's `PreflightResult.PathColumnTypes`.
- Produces: `ProjectSettingsService.VarcharConfirmed` (`HashSet<string>`, ordinal, replacing `VarcharConfirmedFor`; `Reset` clears it);
  `ConfirmVarcharAsync(IReadOnlyList<IndexTarget> targets)` returning `(bool Proceed, ErrorOr<(string TypeName, short MaxLength)?>?[] Reads)`, `Reads` aligned with `targets`.

- [ ] **Step 1: Choose the tables.** In `RunAsync`, the Missing direction passes `IndexTarget.All(settings)`; the Unindexed direction passes `[IndexTarget.First(settings)]` until
  milestone 3, because its run reads only that table (record the ruling). Pre-flight's result list is the returned `Reads`.
- [ ] **Step 2: Look up every unanswered table at once.** A table's key is today's (server, database, table and path column, trimmed, joined by `\n`, lower-cased); a table whose
  key is in `VarcharConfirmed`, or whose names do not quote, gets no read (null). The others are read concurrently, each on `Task.Run` as today, under one
  `CancellationTokenSource(VarcharLookupTimeout)` shared by all; `await Task.WhenAll`. Each read is wrapped so that its own exception (not `OutOfMemoryException`) or cancellation
  makes its entry null without touching the others. A read that is an error, a missing column, `nvarchar` or a refused type keeps its result for the run and warns nothing.
- [ ] **Step 3: Warn once for the varchar tables.** None → proceed. One → today's message, word for word. Several → the several-column text from Global Constraints, the display
  names padded to the longest, then `ColumnGap`, the column names padded to the longest, then `ColumnGap`, the type (`PathColumnType.Format`). The dialogue's font is
  proportional, so the padding lines up only roughly; keep the spaces (record the ruling). *Continue* adds every listed table's key to `VarcharConfirmed` and proceeds with the
  reads; *Cancel* returns `(false, …)`.
- [ ] **Step 4: Verify.** With the fixture, `ALTER TABLE dbo.IndexC ALTER COLUMN ScanPath varchar(400)` in `FileAuditorM2B`, then Start on Missing Files: one warning listing
  IndexB and IndexC with their columns and `varchar(400)`; *Cancel* stops the Start; Start again, *Continue* runs the audit; Start again: no warning. Add IndexD back with its
  column changed to `varchar(max)` (`ALTER TABLE dbo.IndexD ALTER COLUMN FilePath varchar(max)`): Start warns about IndexD alone with the one-column text. Close project, reopen
  it: the warning comes back. Then point both databases at an unreachable server (`10.255.255.1`) and time the Start: the wait before the run's own error is one lookup's wait,
  not two (Review Focus 4). Restore the project, close the app.
- [ ] **Step 5: Build clean, record the results in the ledger, and commit.** `feat(✨): warn about every varchar path column before the Missing Files audit`

### Task 4: The SDD

**Files:**
- Modify: `Docs/Specs/1-file-auditor-master-design.md`, `Docs/Plans/Epic-3-Team-Feedback/milestone-2-missing-audit-across-tables.md` (ticks),
  `Docs/Ledgers/Epic-3-Team-Feedback/milestone-2-ledger.md`

- [ ] **Step 1: Amend the SDD** as the spec's §8 lists: §5.4 (the statistics are the run's totals over every table), §5.5 (the `Checking files (table i of n)...` status), §6.1
  step 4 (the warning over several columns, concurrent lookups under one 30-second limit, one remembered answer per column, the Unindexed direction still on its first table), §6.2
  (the sequence: every type, then every count, then the tables in order; the key with its table; the errors naming the table), §6.4 (stop and failure over several tables), §7
  (the `Tables:` block, the per-table sections, the display name, with the spec's examples), §9 (`IndexTarget.All` and `DisplayName`, `AuditedTable`, `CheckResult.TableIndex`, the
  per-table `PathColumnTypes`; the stopgap now serves only the Unindexed audit) and §10 (this milestone's decisions, the user's and Claude's marked apart, from the spec and the
  ledger's rulings). Remove any SDD text that still says the Missing Files audit reads only the first table.
- [ ] **Step 2: Check the wrap** of every changed Markdown file with PowerShell `[string].Length` (≤ 180, tables and fenced blocks exempt).
- [ ] **Step 3: Commit.** `docs(📝): record the Missing Files audit across tables in the design`
