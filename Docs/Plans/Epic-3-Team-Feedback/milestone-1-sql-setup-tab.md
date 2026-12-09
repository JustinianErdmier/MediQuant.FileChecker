# Milestone 1 — SQL Setup Tab Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps
> use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the Database and File Index Table groups with a first tab, *SQL Setup*, that lists one or more databases and, under each, one or more tables, saved in the project
file; both audits keep running against the first table of the first database until milestones 2 and 3.

**Architecture:** `AppSettings` gains a `Databases` list (`DatabaseSettings` → `TableSettings`) that replaces the five flat connection fields; `SettingsStore` reads both the new
`Databases` key and a 2.0.0 file's flat keys. Every audit-side reader of the old fields goes through one stopgap, `IndexTarget.First(settings)`, which milestones 2 and 3 replace.
The tab is a `SqlSetupTabView` over a `SqlSetupTabViewModel` owning two linked lists, edited in two small modal dialogues built like the File Types dialogue.

**Tech Stack:** .NET 10, Avalonia 11.3 + Classic.Avalonia, CommunityToolkit.Mvvm, ErrorOr, System.Text.Json (source-generated), Microsoft.Data.SqlClient.

**Spec:** [`Docs/Specs/Epic-3-Team-Feedback/milestone-1-sql-setup-tab-design.md`](../../Specs/Epic-3-Team-Feedback/milestone-1-sql-setup-tab-design.md), amending the SDD
[`Docs/Specs/1-file-auditor-master-design.md`](../../Specs/1-file-auditor-master-design.md). Approved mock-up:
[`Docs/UserInterfaceDesign/Mockups/sql-setup-tab.html`](../../UserInterfaceDesign/Mockups/sql-setup-tab.html).

## Global Constraints

- Branch `feat/milestone-1-sql-setup-tab` (already created; the design commit `ad592a9` is on it).
- No package is added. No test project and no automated tests: a task is verified by a clean build and, for anything visible, by running the app
  (`dotnet run --project Source/FileAuditor/FileAuditor.csproj`) and driving it with computer use, then closing it.
- Build: `dotnet build MediQuant.FileAuditor.slnx` must finish with 0 errors and no new warnings. Final validation: `dotnet clean MediQuant.FileAuditor.slnx; dotnet build
  MediQuant.FileAuditor.slnx`. Shell commands run in PowerShell.
- Code conventions of SDD §12, in full: one type per file in a folder mirroring its namespace; usings only in `Common/GlobalUsings.cs`; file-scoped namespaces; British English;
  XML doc comments on every type and member at every access level; no comment cites the SDD, a spec, a milestone or a section; lines ≤ 180 characters; spaced attribute brackets
  (`[ ObservableProperty ]`); every `if` braced; the switch convention (`default` throws `UnreachableException`); `async void` handlers wrap their body in `try` / `catch` and call
  `UnexpectedErrorHandler.ReportRecoverable`; compiled bindings (`x:DataType` on every XAML file); the view-composition pair rule.
- Do not add `[ UsedImplicitly ]` (the File Types dialogue's designer constructor has one; the new dialogues' designer constructors do not).
- Every `*ViewModel` has a designer (parameterless) constructor built from `AppSettings.Default` and concrete services created in place.
- Commits: `type(emoji): subject`, gitmoji map `feat`→✨, `fix`→🐛, `refactor`→♻️, `docs`→📝, `chore`→🔧; stage only the task's files; end each message with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Commit each task as it completes, without waiting for review.
- Markdown (SDD, ledger) is hard-wrapped at 180 characters; measure with PowerShell `[string].Length`.
- Every new or renamed file under `Docs/` is registered in `MediQuant.FileAuditor.slnx` in its `/Docs/...` solution folder, in milestone order, in the same commit.
- Write the ledger `Docs/Ledgers/Epic-3-Team-Feedback/milestone-1-ledger.md` while executing: every ruling taken without the user and its cost if wrong, defects found in this plan,
  outstanding items by when to revisit, incidents.
- No background commands and no filesystem-wide searches. Close the app after each run (a running app locks the build output).
- Copy fixed by the spec, verbatim: tab header `SQL Setup`; group headers `Databases`, `Tables`, `Tables in <server>/<database>`; dialogue titles `Add Database`, `Edit Database`,
  `Add Table`, `Edit Table`; field labels `Server:`, `Database:`, `Table:`, `Path column:`, `ID column:` and the note `(Optional)`; summary `<d> databases, <t> tables.` with
  `1 database` / `1 table` and `No databases.`; `This database is already in the list.`; `This table is already in the database.`; `Remove the database '<server>/<database>' and
  its <n> tables?` (`1 table` when one) with buttons *Remove* and *Cancel*; `The database '<server>/<database>' has no tables. Add a table to it or remove it.`; status `Ready` /
  `Enter the required details`.

## Review Focus

1. A hand-edited project file with `"Databases": null`, a `null` database or table entry, or `"Tables": null` → opens without error; the nulls are dropped or empty
   (Task 1, Step 6).
2. A 2.0.0 project file opened and then closed with no edit → no save prompt and the file on disk is untouched (Task 1, Step 6).
3. Removing the selected database while its tables are shown → the Tables list empties, its header reads `Tables`, its buttons disable, nothing stale is selected (Task 3, Step 5).
4. Editing a table to a name that differs from another row of the same database only in case or brackets (`[dbo].[X]` against `dbo.x`) → refused; editing a row and pressing OK
   with no change → accepted (Task 3, Step 5).
5. SQL Setup selected while idle → F5 and Ctrl+R do nothing and the two menu items are disabled; selected during a run → the status bar shows the run and Esc still stops it
   (Task 3, Step 6).

---

### Task 1: Settings model, project file and the stopgap target

The old Database and File Index Table groups keep working through this task: they read and write the first database's first table, so the app stays usable and the project file
can be verified before the new tab exists.

**Files:**
- Create: `Source/FileAuditor/Models/Settings/DatabaseSettings.cs`, `Models/Settings/TableSettings.cs`, `Models/Settings/ProjectFileDatabase.cs`,
  `Models/Settings/ProjectFileTable.cs`, `Models/Auditing/IndexTarget.cs`, `Docs/Ledgers/Epic-3-Team-Feedback/milestone-1-ledger.md`
- Modify: `Models/Settings/AppSettings.cs`, `Models/Settings/ProjectFile.cs`, `Common/Serialisation/SettingsJsonContext.cs`, `Services/Settings/SettingsStore.cs`,
  `Services/Auditing/AuditRunner.cs`, `Services/Auditing/UnindexedAuditRunner.cs`, `Services/Auditing/PreflightChecker.cs`, `Services/Reporting/ReportBuilder.cs`,
  `Services/Reporting/ReportFormat.cs`, `ViewModels/Groups/DatabaseViewModel.cs`, `ViewModels/Groups/FileIndexTableViewModel.cs`, `MediQuant.FileAuditor.slnx`
  (all code paths under `Source/FileAuditor/`)

**Interfaces:**
- Produces:
  - `public sealed record TableSettings(string Table, string PathColumn, string IdColumn)` in `FileAuditor.Models.Settings`.
  - `public sealed record DatabaseSettings(string Server, string Database, TableSettings[] Tables)` in `FileAuditor.Models.Settings`, with
    `public string DisplayName => $"{Server}/{Database}";`.
  - `AppSettings.Databases`: `public DatabaseSettings[] Databases { get; init; } = [];` — replaces `Server`, `Database`, `Table`, `PathColumn`, `IdColumn`, which are removed.
  - `public sealed record ProjectFileTable` (`string? Table`, `string? PathColumn`, `string? IdColumn`) and `public sealed record ProjectFileDatabase` (`string? Server`,
    `string? Database`, `ProjectFileTable?[]? Tables`), init-only properties named like their JSON keys, as `ProjectFile`'s are.
  - `ProjectFile.Databases`: `public ProjectFileDatabase?[]? Databases { get; init; }`. `ProjectFile` keeps `Server`, `Database`, `Table`, `PathColumn`, `IdColumn` for reading a
    2.0.0 file only; their doc comments say so.
  - `public sealed record IndexTarget(string Server, string Database, string Table, string PathColumn, string IdColumn)` in `FileAuditor.Models.Auditing`, with
    `public string DisplayName => $"{Server}/{Database}.{Table}";` and `public static IndexTarget First(AppSettings settings)`: the first table of the first database that has
    a table, or an `IndexTarget` of five empty strings when none has.

- [ ] **Step 1: Create the ledger** at `Docs/Ledgers/Epic-3-Team-Feedback/milestone-1-ledger.md` (title, `**Date:** 2026-12-09`, headings *Rulings*, *Plan defects*,
  *Outstanding*, *Incidents*), and register it in the `.slnx` in a new `/Docs/Ledgers/Epic-3-Team-Feedback/` folder after the Epic 2 ledgers. Do the same for this plan file in a
  new `/Docs/Plans/Epic-3-Team-Feedback/` folder after the Epic 2 plans, if it is not already registered.

- [ ] **Step 2: Add the model types and `AppSettings.Databases`** as in *Interfaces*, removing the five flat members from `AppSettings`.

- [ ] **Step 3: Add `IndexTarget` and route every audit-side read through it.** In `AuditRunner`, `UnindexedAuditRunner`, `PreflightChecker` (including the varchar key, built from
  the target's server, database, table and path column exactly as today), `ReportBuilder` and `ReportFormat.AddConnectionLines`, replace each `settings.Server`, `.Database`,
  `.Table`, `.PathColumn` and `.IdColumn` with the matching member of one `IndexTarget target = IndexTarget.First(settings);` taken once per method. `ReportBuilder.HasIdColumn`
  takes the target. No other behaviour changes; the reports are byte-for-byte as today for a one-table project.

- [ ] **Step 4: Make the old groups read and write the first table.** `DatabaseViewModel.Load` / `ApplyTo` and `FileIndexTableViewModel.Load` / `ApplyTo` go through
  `IndexTarget.First(settings)` to load, and to apply they write `settings.Databases` as one database holding one table built from both groups' values (each group sets its own
  fields on that single entry, creating it when absent). Both view models are deleted in Task 3; keep this change minimal.

- [ ] **Step 5: Read and write the new file shape** in `SettingsStore` and `SettingsJsonContext`:
  - `SettingsJsonContext`: add `DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull` to `JsonSourceGenerationOptions`, so the legacy keys (left `null` by `ToFile`) and an
    empty `IdColumn` are not written.
  - `ToFile`: writes `Databases` (each table's `IdColumn` as `null` when empty) and leaves the five legacy keys `null`.
  - `ToSettings`: when `file.Databases` is not `null`, map it with `NormaliseDatabases` and ignore the legacy keys; otherwise, when at least one of `file.Server`, `file.Database`,
    `file.Table`, `file.PathColumn` is non-empty, the list is one database (`Server`, `Database`) with one table (`Table`, `PathColumn`, `IdColumn`, each `null` as empty);
    otherwise empty.
  - `private static DatabaseSettings[] NormaliseDatabases(ProjectFileDatabase?[] databases)`: a `null` entry is dropped; a `null` string is empty; a `null` `Tables` is empty; a
    `null` table entry is dropped; a database whose server and database are both empty is dropped; a table whose table and path column are both empty is dropped. Values are kept
    as written otherwise (pre-flight reports a half-filled entry).
  - `LooksLikeProject` needs no change: it reads the property names from the context, which now include `Databases`.

- [ ] **Step 6: Verify.** Build. Run the app; fill the old Database and File Index Table groups and the report location; Start until the save rule writes
  `FileAuditorSettings.json` (Cancel the run's later dialogue if one appears, or point at an unreachable server; only the file matters). Check the file has a `Databases` array
  with one database and one table, no top-level `Server` / `Database` / `Table` / `PathColumn` / `IdColumn`, and no `IdColumn` when the ID column was blank. Then, with files
  you write in a scratch folder (outside the repository):
  - a 2.0.0 file (flat keys only) opens with its values in the two groups; *Close project* immediately afterwards asks nothing and leaves the file's bytes unchanged
    (Review Focus 2);
  - `{"Databases": null}`, `{"Databases": [null, {"Server": null, "Tables": null}]}` and `{"Databases": [{"Server": "a", "Database": "b", "Tables": [null]}]}` each open
    without an error dialogue (Review Focus 1);
  - `{"Databases": []}` opens (it is a project file).
  Close the app. Record in the ledger any behaviour you could not exercise.

- [ ] **Step 7: Commit** `feat(✨): store a project's databases and tables as a list` with the files above.

### Task 2: The Database and Table dialogues

**Files:**
- Create: `Source/FileAuditor/Views/Dialogues/DatabaseDialogueWindow.axaml` (+ `.axaml.cs`), `Views/Dialogues/TableDialogueWindow.axaml` (+ `.axaml.cs`),
  `ViewModels/Dialogues/DatabaseDialogueViewModel.cs`, `ViewModels/Dialogues/TableDialogueViewModel.cs`, `Common/Constants/Dialogues/SetupFields.cs`,
  `Common/Errors/SetupErrors.cs`
- Modify: `Services/Dialogues/DialogueService.cs`

**Interfaces:**
- Consumes: `DatabaseSettings`, `TableSettings` (Task 1); `QueryBuilder.Build(string table, string pathColumn, string idColumn)` for the name checks;
  `SqlIdentifier.ParseMultipart(string text, int maxParts)` for the duplicate key.
- Produces:
  - `public enum SetupFields { Server, Database, Table, PathColumn, IdColumn }` in `FileAuditor.Common.Constants.Dialogues` (plural type name, singular members).
  - `public static class SetupErrors` in `FileAuditor.Common.Errors` with `Required(SetupFields field, string label)` (`"Enter the <label without colon, lower case>."`, e.g.
    `Enter the path column.`), `DuplicateDatabase()` (`This database is already in the list.`), `DuplicateTable()` (`This table is already in the database.`). Every error's
    `Metadata` carries `"Field"` → the `SetupFields` member to focus.
  - `DatabaseDialogueViewModel(string title, DatabaseSettings? current, IReadOnlyList<DatabaseSettings> others)` with observable `Server`, `Database`, `Title`, and
    `public ErrorOr<(string Server, string Database)> Validate()`.
  - `TableDialogueViewModel(string title, string databaseName, TableSettings? current, IReadOnlyList<TableSettings> others)` with observable `Table`, `PathColumn`, `IdColumn`,
    `Title`, `DatabaseName`, and `public ErrorOr<TableSettings> Validate()`.
  - `DialogueService.EditDatabaseAsync(string title, DatabaseSettings? current, IReadOnlyList<DatabaseSettings> others) → Task<(string Server, string Database)?>` and
    `DialogueService.EditTableAsync(string title, string databaseName, TableSettings? current, IReadOnlyList<TableSettings> others) → Task<TableSettings?>`; `null` means
    cancelled. `others` excludes the row being edited.

- [x] **Step 1: Write the two view models.** `Validate` trims every value and checks, in order, returning the first failure:
  - Database: `Server` then `Database` non-empty (`Required`); then no entry in `others` with the same server and database, compared trimmed and `OrdinalIgnoreCase`
    (`DuplicateDatabase`).
  - Table: `Table` then `PathColumn` non-empty (`Required`); then `QueryBuilder.Build(table, pathColumn, idColumn)` — on error, return its error with `"Field"` set to the field it
    concerns (table, path column or ID column: try `QuoteTarget` and the ID column separately if `Build` does not say which); then no entry in `others` whose duplicate key equals
    this one (`DuplicateTable`). The duplicate key is the `ParseMultipart(table, 2)` parts joined with `.` and lower-cased with `ToLowerInvariant`, so `[dbo].[X]` and `dbo.x`
    match.

- [x] **Step 2: Write the two windows**, each a `ClassicWindow` like `FileTypesDialogueWindow`: `CanResize="False"`, `ShowInTaskbar="False"`, `WindowStartupLocation="CenterOwner"`,
  the app icon, `HideMaximiseButton` on open, title bound to `Title`. Layout as the spec's §3.3 sketch: a label column (92 px, as the removed groups) and text boxes; the Table
  dialogue wraps its three rows in a `ct:GroupBox` headed `{Binding DatabaseName}` and shows the muted `(Optional)` note beside *ID column* (`Foreground="#404040"`, as the removed
  group). *OK* (`IsDefault`) and *Cancel* (`IsCancel`), 75 × 23, bottom right, no access keys. Labels carry access keys: Database dialogue `_Server:` and `_Database:`; Table
  dialogue `_Table:`, `_Path column:`, `_ID column:`. Size each window to its content with no dead space (record the sizes in the ledger). The first field has the focus on open.
  *OK*'s handler (`async void`, `try` / `catch`) calls `Validate`; on error shows the message in a `MessageDialogueWindow` (error icon, *OK*) owned by the dialogue, then focuses
  and selects the field named by the error's `"Field"` metadata; on success sets `Result` and closes. *Cancel*, Esc and the close box close with `Result` `null`.

- [x] **Step 3: Add the two `DialogueService` methods** as `EditFileTypesAsync` does (owner from `ownerProvider`, `null` without one).

- [x] **Step 4: Verify.** Build, 0 errors, no new warnings. The dialogues are driven in Task 3.

- [x] **Step 5: Commit** `feat(✨): add the Database and Table dialogues`.

### Task 3: The SQL Setup tab, and the old groups removed

**Files:**
- Create: `Source/FileAuditor/Views/Tabs/SqlSetupTabView.axaml` (+ `.axaml.cs`), `ViewModels/Tabs/SqlSetupTabViewModel.cs`, `ViewModels/Groups/DatabaseItem.cs`,
  `ViewModels/Groups/TableItem.cs`, `ViewModels/Groups/SetupStatus.cs`
- Modify: `Views/Main/MainWindow.axaml`, `ViewModels/Main/MainWindowViewModel.cs`
- Delete: `Views/Groups/DatabaseView.axaml` (+ `.axaml.cs`), `Views/Groups/FileIndexTableView.axaml` (+ `.axaml.cs`), `ViewModels/Groups/DatabaseViewModel.cs`,
  `ViewModels/Groups/FileIndexTableViewModel.cs`

**Interfaces:**
- Consumes: Task 1's models; Task 2's `DialogueService.EditDatabaseAsync`, `EditTableAsync`; `DialogueService.ConfirmAsync(string message, string confirmText)`.
- Produces:
  - `DatabaseItem : ObservableObject` — observable `Server`, `Database`; `ObservableCollection<TableItem> Tables`; `DisplayName` (`<server>/<database>`, raised when either
    changes); `ToSettings() → DatabaseSettings`. `TableItem : ObservableObject` — observable `Table`, `PathColumn`, `IdColumn`; `ToSettings() → TableSettings`.
  - `SetupStatus : AuditStatusBase` — the SQL Setup tab's status-bar values; `Reset()` does nothing. No view, so not a `*ViewModel`.
  - `SqlSetupTabViewModel(DialogueService? dialogues = null)` — `ObservableCollection<DatabaseItem> Databases`; observable `SelectedDatabase`, `SelectedTable`;
    `IEnumerable<TableItem> Tables` (the selected database's, else empty); `string TablesHeader`; `string SummaryText`; `bool HasAnyTable`; `SetupStatus Status`;
    commands `AddDatabase`, `EditDatabase`, `RemoveDatabase`, `AddTable`, `EditTable`, `RemoveTable` (`[ RelayCommand ]` on private methods); `ApplyTo(AppSettings) → AppSettings`;
    `Load(AppSettings)`. It raises `PropertyChanged(nameof(Databases))` on every change to either list or any row, which `MainWindowViewModel` treats as an input change.

- [x] **Step 1: Write the rows, `SetupStatus` and `SqlSetupTabViewModel`**, following `UnindexedFilesTabViewModel`'s pattern for watching a collection and its rows. Rules from the
  spec §3.2: *Edit* and *Remove* need a selected row; the table commands also need a selected database; adding selects the new row; `Load` selects the first database (or none);
  `TablesHeader` is `Tables in <DisplayName>` with a database selected, else `Tables`; `SummaryText` as Global Constraints; `RemoveDatabase` asks `ConfirmAsync(<message>,
  confirmText: "_Remove")` only when the database has tables; removing a table or an empty database asks nothing; after a removal the selection is cleared. `ApplyTo` writes
  `Databases` from the rows in order.

- [x] **Step 2: Write `SqlSetupTabView`** inside a `ScrollViewer` (vertical `Auto`, horizontal `Disabled`), as the spec's §3 sketch and the mock-up: a `Databases` group and a
  `Tables` group (`Header="{Binding TablesHeader}"`), each a header row plus a `ListBox` beside a stack of *Add...*, *Edit...*, *Remove* (75 × 23, 6 px apart), using the Folders to
  Check list's technique (header `Grid` with a 16 px right margin, vertical scroll bar `Visible`, horizontal `Disabled`, `HorizontalContentAlignment="Stretch"`). Columns:
  Databases — *Server* 140 px, *Database* `*`; Tables — *Table* `*`, *Path column* 130 px, *ID column* 110 px. Each cell uses `TextTrimming="CharacterEllipsis"` and a tooltip of
  the whole value. Each list is four rows tall. Below the groups, the summary `TextBlock`. Double-tapping a row runs its *Edit* command (code-behind `DoubleTapped` handler). The
  whole view binds `IsEnabled` to the window's `IsEditable`, as the other tabs' groups do. Access keys: give the six buttons and the two groups' lists access keys where a letter
  is free in the window, none where none is; record the letters chosen in the ledger (they go into SDD §11 in Task 5).

- [x] **Step 3: Rewire the main window.**
  - `MainWindow.axaml`: delete the Database / File Index Table row; the grid becomes `RowDefinitions="Auto,*"` (Project Settings, then the tab control); add
    `<TabItem Header="SQL Setup">` holding `tabs:SqlSetupTabView DataContext="{Binding SqlSetup}"` as the **first** tab. Stay at 100 lines or fewer.
  - `MainWindowViewModel`: remove `Database` and `FileIndexTable`; add `public SqlSetupTabViewModel SqlSetup { get; }` (constructed with `dialogues`, subscribed to
    `OnInputChanged`); `Snapshot` and `LoadAll` use `SqlSetup.ApplyTo` / `Load` in their place. `SelectedDirection` becomes `AuditDirections?`: index 0 → `null`, 1 → `Missing`,
    2 → `Unindexed`, anything else `UnreachableException`. `StatusAudit` is the running audit's group while one runs, else `SqlSetup.Status` when `SelectedDirection` is `null`,
    else the selected tab's. `CanStart` and `CanViewReport` are `false` when `SelectedDirection` is `null`; `SelectedReport` is only read when it is not. `CanStartFor` replaces the
    four field checks with `SqlSetup.HasAnyTable`. `UpdateIdleStatus` also sets `SqlSetup.Status.StatusMessage` to `Ready` when `SqlSetup.HasAnyTable`, else
    `Enter the required details`. `ProbeReportAsync` skips the probe (and clears `_reportExists`) when no direction is selected. Update the `ReportFor` remarks checklist.
  - Delete the four old group files.

- [x] **Step 4: Build.** 0 errors, no new warnings.

- [ ] **Step 5: Drive the tab.** Run the app. It opens on *SQL Setup* with `No databases.` and `Enter the required details`. Then:
  - add two databases and two tables under the first, one with an ID column and one without; check each list, the header, the summary, the blank ID cell, the tooltips;
  - each dialogue: OK with an empty required field shows its error and focuses that field; a malformed table name (`a.b.c`) is refused; a duplicate database
    (`KDCSQL15`/`db` against `kdcsql15`/`DB`) is refused; a duplicate table differing only in case or brackets is refused, and the same table under the other database is accepted;
    *Edit* then OK with no change is accepted (Review Focus 4); Cancel and Esc discard;
  - double-click edits; *Remove* on a table asks nothing; *Remove* on a database with tables asks `Remove the database '...' and its 2 tables?`, *Cancel* keeps it, *Remove*
    removes it and the Tables list empties, its header reads `Tables` and its buttons disable (Review Focus 3);
  - save the project (Start's save rule, or *Close project* and *Yes*), reopen it: both databases and their tables come back in order, the first database selected.

- [ ] **Step 6: Drive the commands.** With SQL Setup selected and idle, F5 and Ctrl+R do nothing and *Start* / *View Report* in the File menu are disabled; the status reads `Ready`
  with a table listed. On the Missing Files tab, Start runs against the first table of the first database (point it at any SQL Server you can reach, or confirm the error dialogue
  names that first table's server). If a run can be started, switch to SQL Setup during it: the status bar shows the run and Esc stops it (Review Focus 5); otherwise record in the
  ledger that this could not be exercised. Close the app.

- [x] **Step 7: Commit** `feat(✨): add the SQL Setup tab and remove the Database and File Index Table groups` with the created, modified and deleted files.

### Task 4: Pre-flight over the list

**Files:**
- Modify: `Source/FileAuditor/Services/Auditing/PreflightChecker.cs`

**Interfaces:**
- Consumes: `AppSettings.Databases`, `DatabaseSettings.DisplayName`, `IndexTarget` (Task 1); `QueryBuilder.Build`.

- [x] **Step 1: Replace the single `QueryBuilder.Build` check at the top of `RunAsync`** with checks over the list, before everything else, the first failure shown in the error
  dialogue and stopping the Start:
  1. For each database in order: no tables → `The database '<server>/<database>' has no tables. Add a table to it or remove it.` (values trimmed).
  2. For each database in order: an empty server or database → `A database in the list has no server or no database name: '<server>/<database>'.`
  3. For each table of each database in order: `QueryBuilder.Build(table, pathColumn, idColumn)` fails → its error's description, then a blank line, then
     `Database: <server>/<database>` and `Table: <table>` on two lines.
  The rest of `RunAsync` is unchanged and keeps using `IndexTarget.First(settings)`.

- [x] **Step 2: Verify.** Build. With hand-written project files in a scratch folder: a database with `"Tables": []` beside one with a table → Start shows the empty-database error
  naming it; a table with `"Table": "a.b.c"` → the identifier error with the `Database:` and `Table:` lines; a valid list → Start reaches the report checks as before. Close the
  app.

- [x] **Step 3: Commit** `feat(✨): check every listed database and table before an audit starts`.

### Task 5: Window height, access keys and the SDD

**Files:**
- Modify: `Source/FileAuditor/Views/Main/MainWindow.axaml`, `Docs/Specs/1-file-auditor-master-design.md`, `Docs/Ledgers/Epic-3-Team-Feedback/milestone-1-ledger.md`

- [x] **Step 1: Re-measure the window's height.** Run the app on the Missing Files tab with the Report group in both states and the Audit group after a run (or with figures
  as wide as `9,999,999 (9,999,999)` if no run is possible), and find the smallest outer height at which nothing on that tab is clipped and there is no dead space, at the current
  display scale. Set `Height` and `d:DesignHeight` in `MainWindow.axaml`. Check that the SQL Setup tab fits without scrolling at that height, and that the Unindexed tab still
  scrolls as before. Screenshot all three tabs; note the height in the ledger.

- [x] **Step 2: Check the access keys** across the whole window (menu, Project Settings, all three tabs): every letter unique, and Alt+letter reaches the intended control on
  each tab. Fix any clash.

- [x] **Step 3: Amend the SDD** in the sections the spec's §8 lists: §5 (the two layout diagrams redrawn with the SQL Setup tab first and no Database / File Index Table row; the
  tab list; the height), §5.1 and §5.2 replaced by a *SQL Setup tab* section (its lists, dialogues, checks, removal, summary; §5.2's Path column and ID column rules kept, now
  per table), §5.5 (the SQL Setup status), §5.6 and §5.8 (Start and View Report with SQL Setup selected; the Start condition), §6.1 step 1 (the list checks of Task 4), §8 (the
  `Databases` key, the null rules, the 2.0.0 conversion), §9 (the new and deleted types and `IndexTarget`), §11 (the measured height, the new access keys), §10 (this milestone's
  decisions, the user's and Claude's marked apart, citing the spec), and the list of approved mock-ups (`sql-setup-tab.html`). State in §6 that until milestones 2 and 3 the audits
  use the first table of the first database. Bump nothing else. Wrap at 180 characters and measure.

- [x] **Step 4: Validate.** `dotnet clean MediQuant.FileAuditor.slnx; dotnet build MediQuant.FileAuditor.slnx`: 0 errors, no new warnings.

- [x] **Step 5: Commit** `docs(📝): record the SQL Setup tab in the design` (plus the `.axaml` height change as `fix(🐛)` or folded in as `feat(✨)`, the implementer's call,
  recorded in the ledger).

### After the tasks

The final whole-branch review, the review fix waves, the clean ledger and the push and pull request follow `CLAUDE.md` (*Executing a plan*); they are not tasks of this plan.
