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
  `_Table` `T` (Tables list); Databases *A_dd...* `D` and *Ed_it...* `I`. The four buttons without a key here were given one in Task 5 (below). Group box headers carry none. Cost
  if wrong: a letter swap; Task 5 re-checks the whole window and records them in SDD §11.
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

- **Task 5 — the window is 561 pixels high** (`Height` and `d:DesignHeight`), 107 below the 668 of `main`. The controller measured the running app at 100 % display scale on the
  Missing Files tab: the Audit group's bottom border 116 pixels above the bottom of the tab's content area, and about 107 pixels of dead space with the top row gone. The XAML
  arithmetic: the File Index Table group (the taller of the two removed groups) was three input rows with two 6-pixel gaps, an 8-pixel inner margin and a 4-pixel outer margin, a
  header and borders of about 14 and the 2-pixel row spacing, about 109 with a 23-pixel text box (the buttons' `MinHeight`; the theme's text box height was not read). The two agree
  within 4 pixels, so 561 it is. The Report group has the same rows in both states, and so does the Audit group after a run, so neither changes the height. The SQL Setup tab ends
  about 210 pixels above the tab bottom, so it fits without scrolling. Cost if wrong: a few pixels of clipping or dead space; the controller's screenshots of the three tabs confirm
  it, and it is one number in two places.
- **Task 5 — the access keys were checked and no letter clashes.** The map is in SDD §11. Scope (the controller's ruling, replacing the first pass): a key is unique among the
  controls on screen together (the menu bar, the Project Settings group and the selected tab); the direction tabs reuse letters because one tab is shown at a time; each menu's
  items answer only while that menu is open; each dialogue is its own scope. Under it R, E, M and A are free on SQL Setup, so the four buttons that had no key got one: Databases
  *Remove* `_Remove` (R), Tables *Add...* `_Add...` (A), *Edit...* `_Edit...` (E) and *Remove* `Re_move` (M); none clashes with F, H, G, S, T, D or I. Cost if wrong: the four keys
  come out again (four labels and the SDD §11 map). The Task 3 ruling that the list keys outrank the Tables *Edit...* key no longer applies. SDD §11 also lists the keyed buttons of
  the save prompts (*Report Folder* R, *Original File* O, *Skip Save* S), verified in the code.
- **Task 5 — the SDD sections.** §5.1 and §5.2 became the *SQL Setup tab* section (§5.1) with the Database and Table dialogues in a new §5.1a; the Path column and ID column rules
  are kept, now per table; §5.2a, §5.2b and the others keep their numbers. The two layout diagrams were redrawn without the top row and with the SQL Setup tab first. The mock-up
  paragraph names `sql-setup-tab.html` and says the three older mock-ups also predate this milestone. The Epic 3 decisions were added to §10, the user's and Claude's marked apart.
  Nothing else was bumped (the version stays 2.0.0 until milestone 6).
- **Task 5 — two commits.** The `.axaml` height change is its own `fix(🐛)` commit, the SDD, the plan ticks and this ledger one `docs(📝)` commit, so the height is easy to find in
  the history. Cost if wrong: none.

## Plan defects

- **Task 5, Steps 1 and 2** ask for the app to be run and driven (screenshots, Alt+letter), which computer use does not allow from a subagent; the controller measured the height
  instead and the keys were checked from the XAML. The plan did not say who drives the app in a delegated run.
- **A wrong finding, withdrawn.** The first pass said SDD §11 was stale about *Start* being `A`; it was not (`St_art` is `A`), and the letter map has it back as `A`.

## Outstanding

- **Task 3:** done — the old groups are deleted; the new tab shows a table-less database.
- **Review once, later:** opening a project right after *Close project* showed the unsaved-settings prompt for the blank project (`The report location is incomplete`); not
  compared with `main`, so it is unknown whether it predates this milestone.

- **Task 2 / Task 3:** the Table dialogue's rendered size, the OK error-and-refocus flow, and Esc / Cancel of both dialogues were not driven (see Incidents); drive them from the
  SQL Setup tab and record the Table dialogue's measured size here.

- **Task 5 — three-tab screenshots and a driven Alt+letter check.** The window height was set from the controller's measurement and the XAML arithmetic, and the access keys were
  checked by reading every view; a subagent cannot drive the app, so Step 1's screenshots of all three tabs, and an Alt+letter press on each tab, are left to the controller.
  Revisit: the final whole-branch review. The controller then drove the new button keys: Alt+A, Alt+E and Alt+M on the Tables list open Add Table, open Edit Table and remove the
  table. Not exercised: Alt+R (the Databases *Remove*), which the test tool blocks as a system shortcut.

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
