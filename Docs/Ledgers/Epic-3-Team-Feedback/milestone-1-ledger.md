# Milestone 1 Ledger — SQL Setup Tab

**Date:** 2026-12-09

Ledger for [`Docs/Plans/Epic-3-Team-Feedback/milestone-1-sql-setup-tab.md`](../../Plans/Epic-3-Team-Feedback/milestone-1-sql-setup-tab.md), executed on branch
`feat/milestone-1-sql-setup-tab`.

## Rulings

- **Task 1 — a project file that holds `Databases` ignores the flat keys entirely.** Cost if wrong: a hand-merged file carrying both shapes loses its flat values on open.
- **Task 1 — the old groups' `ApplyTo` write one database holding one table.** `MainWindowViewModel.Snapshot()` always starts from `AppSettings.Default`, so a project file
  hand-edited to hold several databases or tables loses the extras on the next save until Task 3 removes the two groups. Cost if wrong: none for a one-table project.

- **Task 2 — the Database and Table dialogues are 400 and 440 wide and size their height to their content** (`SizeToContent="Height"`, as the message dialogue does). Cost if
  wrong: none; a width change is one number.
- **Task 3 — access keys on the SQL Setup tab (revised in the review fix):** the two lists carry keys through their column-header labels: `_Server` `S` (Databases list) and
  `_Table` `T` (Tables list); Databases *A_dd...* `D` and *Ed_it...* `I`. Tables *Add...* and *Edit...* and both *Remove* buttons carry none (the controller ruled the list keys
  take priority over the Tables *Edit...* button; every letter of *Remove* is taken, and `D` went to the Databases *Add...*). Group box headers carry none. Cost if wrong: a
  letter swap; Task 5 re-checks the whole window and records them in SDD §11.
- **Task 3 — the Tables group header is a `TextBlock`** (review fix), so underscores in a database name always render literally; whether the Classic group box parses a string
  header as access text was not read from the package. Cost if wrong: none.
- **Task 3 — `SelectedDirection` maps index -1 to no direction** (as 0), and throws for anything else. Cost if wrong: none.
- **Task 3 — Close project and Open project select the SQL Setup tab** (`ResetProject` sets index 0), the controller's ruling on "a new or closed project starts on SQL Setup".
  Cost if wrong: the user stays on the tab they were on.
- **Task 3 — `SelectedReport` is now `ReportViewModel?`** (null on SQL Setup) rather than throwing; every reader
  null-checks it. Cost if wrong: none.
- **Task 3 — `global using Avalonia.Input;` added to `GlobalUsings.cs`** for `TappedEventArgs` (the double-tap handlers). Cost if wrong: none.
- **Task 3 — the window's height was left at 668** (Task 5 re-measures it); with the top row gone the SQL Setup tab shows dead space below the summary until then.
- **Task 3 — Edit applies in place** (`selected.Server = …`), so each field raises its own change; the dialogue is given every other row, not the edited one, so an unchanged
  edit is accepted.
- **Task 3 — double-tap edits only when the tap lands on a row** (`ListBoxItem` ancestor), so double-clicking empty list space does nothing.

- **Task 4 — an empty database list.** The brief's checks all iterate the list, so no databases would pass them all and reach the report checks with an empty target.
  Pre-flight now shows the empty-table error `QueryBuilder.Build` gives for blank names (the same message an empty Table field always produced). Cost if wrong: the wording
  for a project with no databases differs from what the spec may later want; milestones 2-3 will revisit.

## Plan defects

None found so far.

## Outstanding

- **Task 3:** done — the old groups are deleted; the new tab shows a table-less database.
- **Review once, later:** opening a project right after *Close project* showed the unsaved-settings prompt for the blank project (`The report location is incomplete`); not
  compared with `main`, so it is unknown whether it predates this milestone.

- **Task 2 / Task 3:** the Table dialogue's rendered size, the OK error-and-refocus flow, and Esc / Cancel of both dialogues were not driven (see Incidents); drive them from the
  SQL Setup tab and record the Table dialogue's measured size here.

## Incidents

- **Task 2 — GUI verification, partly blocked.** Through a temporary hook (reverted), the Add Database dialogue showed at 400 wide with its height set by content: about 129 pt
  outer height on screen (a 12 pt margin below the buttons, no dead space). Every computer-use input (a batch, then a single key press) was refused as a user interrupt, so the
  blank-field error and refocus, Esc, Cancel and the Table dialogue were not observed.
- **Task 1 — GUI verification, observed** (run from the built exe; the Open project picker needed the full path typed in ten-character pieces): - Start with a custom report
  location wrote `FileAuditorSettings.json` with one `Databases` entry holding one table; no top-level `Server` / `Database` / `Table` /
    `PathColumn` / `IdColumn`, and no `IdColumn` for the blank ID column.
  - A 2.0.0 flat file opened with its values in both groups; *Close project* asked nothing and the file's SHA-256 was identical before and after.
  - Files holding `{"Databases": null}`, `[null, {Server null, Tables null}]`, `[{a, b, Tables [null]}]` and `[]` opened with no error dialogue. The last two screens were
    identical, so that `[]` was the file shown, not the previous one, was not distinguished by eye; a scratch harness loading the same files through `SettingsStore` gave empty or
    one-database results without error.

- **Task 3 — GUI verification, mostly blocked.** The app built and ran; computer use showed the window opening on *SQL Setup* with `No databases.`, the status `Enter the
  required details`, empty Databases and Tables lists, *Add...* enabled and the other five buttons disabled, and *Add...* opening the *Add Database* dialogue. Then four inputs
  in a row (key, wait, key, wait) were refused as a user interrupt, so driving stopped and the app was closed. **Not exercised:** every list state, header, summary, blank ID
  cell and tooltip; the blank-field error and refocus, malformed-name and duplicate refusals, unchanged-edit acceptance, Cancel and Esc (both dialogues); double-click edit;
  removing a table and a database (Review Focus 3, 4); save and reopen; F5 / Ctrl+R / menu items on SQL Setup and the run-while-on-SQL-Setup case (Review Focus 5); the Add/Edit
  Table dialogue's look and content height. These remain outstanding for the next driving opportunity (a review or Task 5's height measurement).