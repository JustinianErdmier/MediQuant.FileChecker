# Milestone 1 — SQL Setup Tab: Design

**Date:** 2026-12-09

The first milestone of Epic 3 (version 3.0.0, the team's feedback). The master SDD ([`1-file-auditor-master-design.md`](../1-file-auditor-master-design.md)) stays the
contract; this document records what milestone 1 changes and why, and the SDD is amended in the same milestone. Milestones 2 and 3
([`milestone-2-missing-audit-across-tables-design.md`](milestone-2-missing-audit-across-tables-design.md),
[`milestone-3-unindexed-audit-across-tables-design.md`](milestone-3-unindexed-audit-across-tables-design.md)) make the two audits use what this milestone lets the user enter.

## 1. Intent

A project's documents are not always indexed in one table. The team's feedback is that one project can have several index tables, in one database or in several, on one server
or on several, and that File Auditor should check them all in one audit rather than one table at a time. Today the window holds exactly one server, database, table, path column
and ID column, in the Database and File Index Table groups above the tabs.

This milestone replaces those two groups with a new first tab, **SQL Setup**, where the user lists one or more databases and, under each, one or more tables, each with its own
path column and optional ID column. The list is saved in the project file. The audits themselves change in milestones 2 and 3; until then they run against the first table of the
first database (§7), so the app stays usable at the end of this milestone.

## 2. Goals, non-goals, anti-goals

- **Goals:** a SQL Setup tab, first of the three, that lists databases and their tables (the user's); add, edit and remove through small modal dialogues, consistent with the File
  Types dialogue (approach A, the user's); the Database and File Index Table groups removed from the top of the window, the Project Settings group kept (the user's); the list
  saved in the project file, and a 2.0.0 project file opened as a one-database, one-table list (§5.2); the window's height still set by the Missing Files tab (the user's).
- **Non-goals:** changing what either audit does (milestones 2 and 3); testing a connection from the dialogue; reordering the lists (the order is the order of adding, and
  milestones 2 and 3 use it as the run and report order); picking databases or tables from the server (the user types the names, as today).
- **Anti-goals:** a 2.0.0 project file that opens with no database (the team has many committed); a list that can hold the same database or the same table twice; a SQL Setup tab
  that does not look and behave like a Win9x property page.

## 3. The window

The approved mock-up is [`sql-setup-tab.html`](../../UserInterfaceDesign/Mockups/sql-setup-tab.html) (approach A).

```text
┌ File Auditor ───────────────────────────────────────────────── _ × ┐
│ File  Help                                                         │
│ ┌ Project Settings ──────────────────────────────────────────────┐ │
│ │ [x] Save project settings                                      │ │
│ │ Saved as FileAuditorSettings.json in the same folder as the .. │ │
│ └────────────────────────────────────────────────────────────────┘ │
│  ┌───────────┐ Missing Files   Unindexed Files                     │
│ ┌┘ SQL Setup └───────────────────────────────────────────────────┐ │
│ │ ┌ Databases ─────────────────────────────────────────────────┐ │ │
│ │ │ ┌ Server ──────┬ Database ──────────────────┐ ┌──────────┐  │ │ │
│ │ │ │ KDCSQL15     │ InterimBJC_Soarian_DocSto… │ │ Add...   │  │ │ │
│ │ │ │ KDCSQL16     │ BJC_Scans                  │ │ Edit...  │  │ │ │
│ │ │ │              │                            │ │ Remove   │  │ │ │
│ │ │ └──────────────┴────────────────────────────┘ └──────────┘  │ │ │
│ │ └────────────────────────────────────────────────────────────┘ │ │
│ │ ┌ Tables in KDCSQL15/InterimBJC_Soarian_DocStorage ──────────┐ │ │
│ │ │ ┌ Table ─────────────┬ Path column ┬ ID column ┐ ┌────────┐  │ │ │
│ │ │ │ _DMS_Generic_Index │ MQ_FullPath │ doc_id    │ │ Add... │  │ │ │
│ │ │ │ _DMS_Legacy_Index  │ FullPath    │           │ │ Edit...│  │ │ │
│ │ │ │                    │             │           │ │ Remove │  │ │ │
│ │ │ └────────────────────┴─────────────┴───────────┘ └────────┘  │ │ │
│ │ └────────────────────────────────────────────────────────────┘ │ │
│ │ 2 databases, 3 tables.                                         │ │
│ └────────────────────────────────────────────────────────────────┘ │
│ Ready                                                    │         │
└────────────────────────────────────────────────────────────────────┘
```

### 3.1 The top of the window and the tabs

- The **Database** and **File Index Table** groups are removed (the user's). `DatabaseView`, `FileIndexTableView` and their view models are deleted. The **Project Settings**
  group stays where it is, full-width, now the only group above the tab control.
- The tab control holds three tabs, in this order: **SQL Setup**, **Missing Files**, **Unindexed Files** (the user's: the new tab "to the left"; the name *SQL Setup* is the
  user's choice of the two they offered). The window opens on the first tab, so a new or closed project starts on SQL Setup.
- **The window's height** stays set by the Missing Files tab (the user's): it is re-measured once the top row is gone, as the minimum the Missing Files tab needs with nothing
  clipped and no dead space, so the window gets shorter. The width stays 640. The SQL Setup tab, like the Unindexed Files tab, sits in a scroll viewer that scrolls vertically
  when its content is taller than the tab and never horizontally; with the sizes below it is expected to fit without scrolling.
  **Revised after review (the user's):** the height is instead set by the SQL Setup tab, as the minimum it needs with no scroll bar (472), and the Missing Files tab sits in a
  scroll viewer like the other two, scrolling vertically to reach its Audit group.

### 3.2 The SQL Setup tab

Top to bottom (approach A, the user's; the details are Claude's unless marked):

- **Databases** group: a list with two columns, **Server** and **Database**, one row per database, in the order added. Beside it, stacked, **Add...**, **Edit...** and
  **Remove**. *Edit...* and *Remove* are disabled while no row is selected. Double-clicking a row is *Edit...*. Adding a database selects it.
- **Tables** group, headed **Tables in `<server>/<database>`** for the selected database, or **Tables** with the list empty and every button disabled while no database is
  selected. A list with three columns, **Table**, **Path column** and **ID column** (blank when there is none), one row per table of the selected database, in the order added.
  Beside it the same three buttons, with the same rules. Adding a table selects it.
- A one-line summary under the two groups: `<d> databases, <t> tables.` (singular forms for one; `No databases.` when empty), so the whole list's size is visible while only one
  database's tables are shown.
- Both lists show their column headers, never scroll horizontally (a long value is cut with an ellipsis, the whole value in a tooltip), and always show their vertical scroll
  bar, as the Folders to Check list does. Each list is about as tall as its three buttons and a little more (four rows), so the tab fits without scrolling.
- When the window opens on a project, the first database is selected, so its tables are shown.
- **Removing a database that has tables** asks first, in a warning dialogue: `Remove the database '<server>/<database>' and its <n> tables?` with **Remove** and **Cancel**. A
  database with no tables, and a table, are removed without asking, as a folder on the Unindexed tab is.
- The whole tab is locked while an audit runs and while Start, *Open project...* or *Close project* is busy, as the other inputs are (SDD §5.8).
- Access keys: on the group labels and buttons where a letter is free in the window, none where no letter is free, as on the Unindexed tab (SDD §11). The letters `S`, `D`,
  `T`, `P` and `I` that the removed labels held are free again. The builder records the letters chosen in SDD §11.

### 3.3 The Database and Table dialogues

Two small modal dialogues, built like the File Types dialogue (a `ClassicWindow`, fixed-size, centred on the main window, no maximise, buttons along the bottom right):

```text
┌ Add Database ─────────────────────── × ┐   ┌ Add Table ─────────────────────────────── × ┐
│ Server:   [KDCSQL15                  ] │   │ ┌ KDCSQL15/InterimBJC_Soarian_DocStorage ─┐ │
│ Database: [InterimBJC_Soarian_DocSto ] │   │ │ Table:       [dbo._DMS_Generic_Index ]   │ │
│                                        │   │ │ Path column: [MQ_FullPath            ]   │ │
│                     [ OK ]  [ Cancel ] │   │ │ ID column:   [doc_id     ] (Optional)    │ │
└────────────────────────────────────────┘   │ └──────────────────────────────────────────┘ │
                                             │                         [ OK ]  [ Cancel ]   │
                                             └──────────────────────────────────────────────┘
```

- **Database dialogue**, titled *Add Database* or *Edit Database*: **Server** and **Database**, both required, as the removed Database group had them.
- **Table dialogue**, titled *Add Table* or *Edit Table*: a group box headed with the database it belongs to, holding **Table** (`table` or `schema.table`), **Path column** and
  **ID column** with its muted *(Optional)* note, as the removed File Index Table group had them.
- *Edit* opens the dialogue filled with the row's values. **OK** checks the entry and, when one check fails, shows its error and keeps the dialogue open with the offending field
  focused; otherwise the dialogue closes and the row is added or changed. **Cancel**, Esc and the close box discard it. *OK* is the default button. The checks, in order:
  - every required field filled (trimmed);
  - each name well formed by the rule Start uses today (`SqlIdentifier`; SDD §6.1 step 1), so a name that would fail at Start fails here instead;
  - **no duplicate**: a database whose server and database (trimmed, compared ignoring case) are already listed, or a table whose name (trimmed, ignoring case, and ignoring
    the brackets of a quoted name) is already listed under the same database, is refused: `This database is already in the list.` / `This table is already in the database.`. The
    same table under two different databases is allowed. Editing a row compares it with every other row, not with itself.
- The values are stored trimmed.

### 3.4 Status bar, menu and commands

- **Start** (button, F5 and the menu item) and **View Report** (button, Ctrl+R and the menu item) follow the selected tab (SDD §5.6). The SQL Setup tab has no audit, so while it
  is selected both menu items are disabled; Stop keeps following the running audit.
- **Status bar** while SQL Setup is selected and no audit runs: `Ready` when at least one table is listed, `Enter the required details` when none is; the percentage pane is
  empty. While an audit runs it shows that run, as on any tab.
- **Start is enabled** (SDD §5.8) when, besides today's conditions other than the fields that moved, at least one database has at least one table. A database with no tables
  does not disable Start; pre-flight refuses it with an error naming it: `The database '<server>/<database>' has no tables. Add a table to it or remove it.` (Claude's: a disabled
  Start cannot say which database is empty; the error can.)

## 4. Pre-flight

The identifier checks of SDD §6.1 step 1 apply to every server, database, table, path column and ID column in the list, in list order, and the error names the database and table
it concerns. The dialogues already refuse a bad name (§3.3), so these checks fire only for a hand-edited project file. The empty-database error of §3.4 comes first. Everything else
in pre-flight is unchanged in this milestone, and runs against the first table of the first database (§7), including the varchar warning and its remembered answer.

## 5. Project settings

### 5.1 The file

The five top-level keys `Server`, `Database`, `Table`, `PathColumn` and `IdColumn` are replaced by one key, `Databases`:

```json
"Databases": [
  {
    "Server": "KDCSQL15",
    "Database": "InterimBJC_Soarian_DocStorage",
    "Tables": [
      { "Table": "_DMS_Generic_Index", "PathColumn": "MQ_FullPath", "IdColumn": "doc_id" },
      { "Table": "_DMS_Legacy_Index", "PathColumn": "FullPath" }
    ]
  },
  { "Server": "KDCSQL16", "Database": "BJC_Scans", "Tables": [ { "Table": "_DMS_Scan_Index", "PathColumn": "ScanPath" } ] }
]
```

- `AppSettings` gains `Databases` (an array of a new `DatabaseSettings` record: `Server`, `Database`, `Tables`) and `TableSettings` (`Table`, `PathColumn`, `IdColumn`), with
  no nullable members; `ProjectFile` gains the nullable mirror (`ProjectFileDatabase`, `ProjectFileTable`), as `ScanFolders` has `ProjectFileFolder`. The names are the
  builder's; the shape is not.
- The `null` rules of SDD §8 apply field by field: a `null` list is empty; a `null` database or table entry is dropped; a `null` string is empty. A database entry whose server and
  database are both empty, or a table entry whose table and path column are both empty, is dropped. An entry with only one of them kept is loaded as it is, and pre-flight names it.
- `IdColumn` is written only when it is not empty (no `null` is written, SDD §8). The comparison behind "nothing has changed" (SDD §8.2) compares the lists by value, in order.
- `Databases` joins the settings properties that make a JSON object a File Auditor project (SDD §8.1), so a file holding only `Databases` opens.

### 5.2 Opening a 2.0.0 project file

A 2.0.0 file has the five old keys and no `Databases`. It is opened as **one database holding one table** (Claude's: the anti-goal of §2 rules out opening it empty, and nothing
else is a faithful reading of it):

- When the file has no `Databases` key and at least one of `Server`, `Database`, `Table` or `PathColumn` is not empty, the list is one database (`Server`, `Database`) with one
  table (`Table`, `PathColumn`, `IdColumn`). When all four are empty, the list is empty.
- When the file has a `Databases` key, the five old keys are ignored, even if present.
- The converted project's baseline (SDD §8.2) is the converted settings, so merely opening an old file is not a change and asks nothing. The next save (any edit, then a save
  point) writes the new shape, and the old keys are not written again. No other migration is done, and no message is shown.
- A 3.0.0 file opened in 2.0.0 opens with an empty Database and File Index Table (2.0.0 does not know `Databases`); this is accepted, since 2.0.0 is retired with the release of
  3.0.0.

### 5.3 Remembered answers

*Close project* empties both lists, as it resets every input. The varchar warning's remembered column (SDD §6.1 step 4) keeps its key of server, database, table and path column;
milestone 2 extends it to several tables.

## 6. Code shape

Claude's, following SDD §9 and §12 (one type per file, the view-composition pair rule, static services, XML doc comments everywhere):

- `Views/Tabs/SqlSetupTabView` ↔ `ViewModels/Tabs/SqlSetupTabViewModel`, owned by `MainWindowViewModel` beside the two direction tabs. It owns the two lists and their commands.
- The list rows are `DatabaseItem` and `TableItem` in `ViewModels/Groups/` (no view of their own, so not `*ViewModel`, like `ScanFolderItem`).
- `Views/Dialogues/DatabaseDialogueWindow` ↔ `DatabaseDialogueViewModel` and `TableDialogueWindow` ↔ `TableDialogueViewModel`, opened through `DialogueService`, as the File Types
  dialogue is.
- `Models/Settings/DatabaseSettings`, `TableSettings`, `ProjectFileDatabase` and `ProjectFileTable`; the conversion of §5.2 lives in `SettingsStore`'s mapping, the one place that
  turns a `ProjectFile` into `AppSettings`.
- `MainWindow.axaml` stays at 100 lines or fewer (SDD §9).

## 7. The stopgap until milestones 2 and 3

Until milestone 2 (Missing Files) and milestone 3 (Unindexed Files) are built, each audit runs against **the first table of the first database** in the list, exactly as 2.0.0
runs against its one table, and its report is unchanged. The other entries are saved and shown but not audited. The builder makes this the smallest possible change: one place
that picks the first table and hands it to today's code, so milestones 2 and 3 replace it rather than unpick it. Nothing user-facing says so; the epic is not released until
milestone 6.

## 8. The SDD

Amend in this milestone: §5 (the layout diagrams, the tab list, the window height, the removal of §5.1 and §5.2 as groups, a new SQL Setup tab section with its dialogues), §5.5
(the SQL Setup status), §5.6 and §5.8 (Start and View Report on SQL Setup; the Start condition), §6.1 step 1 (the checks over the list, the empty-database error), §8 (the
`Databases` key, the 2.0.0 conversion), §9 (the new types, the deleted ones), §11 (the access keys and the measured height) and §10 (this milestone's decisions, the user's and
Claude's marked apart). Add the mock-up to the SDD's list of approved mock-ups.

## 9. Approaches considered (the tab's layout, chosen with the user)

- **A (chosen):** two linked lists, Databases above and the selected database's Tables below, each edited in a small modal dialogue. Reuses the File Types dialogue's pattern;
  each list shows every column at a glance; fits the tab's height; the dialogue is one place to check an entry before it joins the list.
- B: one tree, databases at the top level and tables beneath, with *Add Database...*, *Add Table...*, *Edit...* and *Remove* acting on the selected node. Everything visible at
  once, but a tree's rows cannot line up columns, and *Add Table...* depends on what is selected.
- C: two linked lists edited in place, the selected row's fields under each list. No dialogues, but the tallest (the tab would scroll), and half-typed rows sit in the list.

## 10. Left to the builder

The list control (a `ListBox` with a header row, as the Folders to Check list, or a `DataGrid` if Classic.Avalonia styles it acceptably; no package may be added), column
widths, the dialogues' exact sizes, the access-key letters, and the measured window height. Everything else above is decided.
