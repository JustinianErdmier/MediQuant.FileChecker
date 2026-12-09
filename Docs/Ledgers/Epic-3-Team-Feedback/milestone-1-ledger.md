# Milestone 1 Ledger — SQL Setup Tab

**Date:** 2026-12-09

Ledger for [`Docs/Plans/Epic-3-Team-Feedback/milestone-1-sql-setup-tab.md`](../../Plans/Epic-3-Team-Feedback/milestone-1-sql-setup-tab.md), executed on branch
`feat/milestone-1-sql-setup-tab`. It is the recovery map for the milestone: every ruling taken without the user and what it costs if wrong, the defects found in the plan, what is
still outstanding and when to revisit it, the incidents, and what the GUI checks did and did not cover.

## Rulings

- **Task 1 — a project file that holds `Databases` ignores the flat keys (deviation from the spec).** The spec says any `Databases` key wins. The code does not quite do that:
  `"Databases": null` counts as absent, and `ToSettings` then converts the flat keys (`file.Databases is null ? FromLegacy(file) : NormaliseDatabases(...)`). A non-null
  `Databases`, even `[]`, wins and the flat keys are ignored. Cost if wrong: a hand-merged file carrying `"Databases": null` beside flat keys opens with those flat values instead
  of an empty list; the file's author would have to have written the null on purpose.
- **Task 1 — the old groups' `ApplyTo` wrote one database holding one table (SUPERSEDED by Task 3).** `MainWindowViewModel.Snapshot()` started from `AppSettings.Default`, so a
  project file hand-edited to hold several databases or tables lost the extras on the next save until Task 3 removed the two groups. Task 3 deleted the groups and `Snapshot` now
  takes the list from the SQL Setup tab, so the ruling no longer applies.
- **Task 2 — the Database and Table dialogues are 400 and 440 wide and size their height to their content** (`SizeToContent="Height"`, as the message dialogue does). Cost if
  wrong: none; a width change is one number.
- **Task 3 — access keys on the SQL Setup tab.** The two lists carry keys through their column-header labels: `_Server` `S` (Databases list) and `_Table` `T` (Tables list);
  Databases *A_dd...* `D` and *Ed_it...* `I`. Group box headers carry none. The four buttons without a key here were given one in Task 5 (below). Cost if wrong: a letter swap;
  the full map is in SDD §11.
- **Task 3 — the list keys outrank the Tables *Edit...* button (SUPERSEDED by Task 5).** The first pass gave the `T` key to the Tables list, so the Tables *Edit...* button went
  without one. Task 5 narrowed the access-key scope (below) and gave the button `E`, so the two no longer compete.
- **Task 3 — the Tables group header is a `TextBlock`**, so underscores in a database name always render literally. Whether the Classic group box parses a string header as
  access text was not read from the package. Cost if wrong: none; the Table dialogue's group header reads
  `SRV1/InterimBJC_Soarian_DocStorage` with literal underscores (controller screenshot).
- **Task 3 — `SelectedDirection` maps index -1 to no direction** (as 0), and throws for anything else. Cost if wrong: none.
- **Task 3 — Close project and Open project select the SQL Setup tab** (`ResetProject` sets index 0), the controller's ruling on "a new or closed project starts on SQL Setup".
  Cost if wrong: the user stays on the tab they were on; one line reverted.
- **Task 3 — `SelectedReport` is now `ReportViewModel?`** (null on SQL Setup) rather than throwing; every reader null-checks it. Cost if wrong: none.
- **Task 3 — `global using Avalonia.Input;` added to `GlobalUsings.cs`** for `TappedEventArgs` (the double-tap handlers). Cost if wrong: none.
- **Task 3 — the window's height was left at 668 (SUPERSEDED by Task 5).** With the top row gone the SQL Setup tab showed dead space below the summary until Task 5 re-measured
  the window at 561.
- **Task 3 — Edit applies in place** (`selected.Server = …`), so each field raises its own change; the dialogue is given every other row, not the edited one, so an unchanged edit
  is accepted. Cost if wrong: none.
- **Task 3 — double-tap edits only when the tap lands on a row** (`ListBoxItem` ancestor), so double-clicking empty list space does nothing. Cost if wrong: none.
- **Task 3 — the lists are `Focusable` but not tab stops** (`IsTabStop` false) and hand the focus to a row, so an access key on the header label reaches the list (round 3 of the
  Task 3 fixes). Cost if wrong: the two list keys stop working; the buttons stay reachable by Tab.
- **Task 4 — an empty database list.** The brief's checks all iterate the list, so no databases would pass them all and reach the report checks with an empty target. Pre-flight
  now returns the fixed message `Add a database and a table on the SQL Setup tab.` (the final review replaced a first version that borrowed the empty-table error from
  `QueryBuilder.Build`; SDD §6.1 matches). Cost if wrong: the wording for a project with no databases differs from what milestones 2 and 3 want; one string.
- **After the PR opened — the window is 472 pixels high, set by the SQL Setup tab (the user's request).** The Missing Files tab now sits in a scroll viewer like the other two
  and scrolls to its Audit group. The controller found 472 in the running app: at 471 the SQL Setup tab shows its scroll bar, at 472 it does not and its summary line sits just
  above the tab's bottom edge. The Missing Files tab scrolled to *View Report*, *Start* and *Stop*, and the Unindexed tab scrolls as before. This replaces the Task 5 height below.
  Cost if wrong: a few pixels; one number in two places.
- **Task 5 — the window is 561 pixels high (SUPERSEDED, see above)** (`Height` and `d:DesignHeight`), 107 below the 668 of `main`. The controller
  measured the running app at 100 % display scale on the Missing Files tab: the Audit group's bottom border 116 pixels above the bottom of the tab's content area, and about
  107 pixels of dead space with the top row gone. The XAML arithmetic: the File Index Table group (the taller of the two removed groups) was three input rows with two 6-pixel
  gaps, an 8-pixel inner margin and a 4-pixel outer margin, a header and borders of about 14 and the 2-pixel row spacing, about 109 with a 23-pixel text box. The two agree
  within 4 pixels, so 561 it is. The controller's screenshots at 561 showed the Missing Files tab snug (no dead space, nothing clipped), the Unindexed Files tab scrolling and the
  SQL Setup tab fitting. Cost if wrong: a few pixels of clipping or dead space; one number in two places.
- **Task 5 — access-key scope (the controller's ruling, replacing the first pass).** A key is unique among the controls on screen together: the menu bar, the Project Settings
  group and the selected tab. The direction tabs reuse letters because one tab is shown at a time; each menu's items answer only while that menu is open; each dialogue is its own
  scope. Under it R, E, M and A are free on SQL Setup, so the four buttons that had no key got one: Databases *Remove* `_Remove` (R), Tables *Add...* `_Add...` (A), *Edit...*
  `_Edit...` (E) and *Remove* `Re_move` (M). Cost if wrong: the four keys come out again (four labels and the SDD §11 map). SDD §11 also lists the keyed buttons of the save
  prompts (*Report Folder* R, *Original File* O, *Skip Save* S). The final review made SDD §5's "unique within a window" bullet defer to this scope rule.
- **Task 5 — the SDD sections.** §5.1 and §5.2 became the *SQL Setup tab* section (§5.1) with the Database and Table dialogues in a new §5.1a; the Path column and ID column rules
  are kept, now per table; §5.2a, §5.2b and the others keep their numbers. The two layout diagrams were redrawn without the top row and with the SQL Setup tab first. The mock-up
  paragraph names `sql-setup-tab.html` and says the three older mock-ups also predate this milestone. The Epic 3 decisions were added to §10, the user's and Claude's marked
  apart. The version stays 2.0.0 until milestone 6. Cost if wrong: none.
- **Task 5 — two commits.** The `.axaml` height change is its own `fix(🐛)` commit; the SDD, the plan ticks and this ledger are one `docs(📝)` commit, so the height is easy to
  find in the history. Cost if wrong: none.
- **Final review — the blank-ID tooltip and the Table dialogue's `Header` string are left as they are.** Both were checked in the GUI: no empty tooltip appears over a blank ID
  cell, and the underscores show literally. Cost if wrong: a one-line XAML change.
- **Final review — two ledgers.** The run log under `.superpowers/sdd/` is the controller's working map; this file is the repository's ledger. Cost if wrong: none.

## Plan defects

- **Task 1, Step 4 / Interfaces — `ApplyTo` collapsed the list.** The brief had the old groups write one database holding one table through `ApplyTo`; `Snapshot` made that moot
  once Task 3 took over the list.
- **Task 3 — `SelectedDirection` had no -1 case.** The brief's mapping did not say what an unselected tab index (-1) means; it threw. Ruled above.
- **Task 3, Steps 5 and 6 and Task 5, Steps 1 and 2 ask for the app to be run and driven.** Computer use was refused from subagents, so the controller drove the GUI. The plan did
  not say who drives the app in a delegated run.
- **Task 4 — the brief had no empty-list case.** All its checks iterate the list, so an empty list would have slipped through to the report checks. Ruled above.
- **Task 1 — Interfaces declared `DatabaseSettings.DisplayName` and `IndexTarget.DisplayName` (plan lines 77 and 84); Task 4 (line 242) only consumed the first.** Neither was
  used in the end (the view-model rows carry their own `DisplayName`), and both were deleted in the final review.
- **Task 5 — access keys.** The plan's first-pass scope ("unique within a window") contradicted the spec's wish for keys wherever a letter is free; the controller's scope ruling
  settled it, and SDD §5 was amended to match.
- **A wrong finding, withdrawn.** The first Task 5 pass said SDD §11 was stale about *Start* being `A`; it was not (`St_art` is `A`), and the letter map has it back as `A`.

## Outstanding

- **Before the PR:** none. Every Critical and Important finding of the final review is fixed, and its minors are in the disposition table below.
- **Open item, unresolved — Close project, then Open project, prompts "The report location is incomplete".** Opening a project right after *Close project* showed the
  unsaved-settings prompt for the blank project. It was not compared with `main`. The final reviewer's analysis: SQL Setup cannot be the cause (the tab holds no
  report-location state), and it most likely predates this milestone. Revisit by running the same sequence on `main`.
- **Milestones 2 and 3:** the audit still reads only the first table of the first database that has one (`IndexTarget.First`, SDD §6); the pre-flight message for an empty list
  and the stopgap wording may be reworded; switching to SQL Setup during a run is still unexercised (see below).
- **Release:** drive the paths no SQL Server was available for: switching to the SQL Setup tab during a run and Esc stopping it, and a save from the window of a multi-database
  project; re-run the Alt+R check by hand; confirm F5 and F1 on a real keyboard.

### What the GUI checks did not cover

The controller drove the app throughout (see Incidents). These were not exercised:

- **Alt+R**, the Databases *Remove* key: the computer-use tool blocks it as a system shortcut.
- **F5 and F1:** no effect under the tool; their bindings are unchanged from `main`. Ctrl+R and the File menu's *Start*, *Stop* and *View Report* on SQL Setup were checked and do
  nothing.
- **Switching to SQL Setup during a run, and Esc stopping it (Review Focus 5):** no SQL Server was available.
- **Start on Missing Files naming the first table's server in its error (Task 3 Step 6):** not exercised.
- **A duplicate database refused, and Cancel pressed by its button** in the Database and Table dialogues: not exercised (Esc was).
- **Saving a multi-database project from the window:** no round-trip of one was seen; opening a two-database project and *Close project* (file SHA-256 identical before and after)
  were.

What the controller did observe: the blank-field error and refocus, the malformed table name and duplicate table refusals, unchanged-edit acceptance, Esc closing Add Table,
double-click edit, adding and removing databases and tables with the confirmation, the headers, summary and status text, the three pre-flight messages for a table-less database,
a blank server and a malformed table, Alt+S, Alt+T, Alt+D, Alt+A, Alt+E and Alt+M, the blank ID cell (no empty tooltip; a filled cell shows its value), and the Add Table dialogue
at about 440 × 186.

### Disposition of the deferred minors

| Minor | Disposition |
| --- | --- |
| Lines over 180 characters (PreflightChecker, SettingsStore, SetupStatus, MainWindowViewModel remarks, SqlSetupTabView) | Fixed in the final review; the garbled remarks were repaired |
| `NormaliseDatabases` / `NormaliseFolders` doc missing a blank line | Fixed |
| `ReportBuilder` calls `IndexTarget.First` per ID | Fixed: hoisted above the loop |
| `IndexTarget.First` `<returns>` wording | Fixed |
| Dialogue `switch` discard `_ =>` against the house `var _ =>` | Fixed |
| Dead local `settings` in `MainWindowViewModel` | Fixed: deleted |
| `TrimmedName` against `DisplayName`; unused `IndexTarget.DisplayName` and `DatabaseSettings.DisplayName` | Fixed: both unused properties deleted; the summary says why `TrimmedName` trims |
| Empty-list branch borrowed `QueryBuilder.Build("", "", "")` | Fixed: a fixed message; SDD §6.1 updated |
| No trailing newline in `SqlSetupTabView.axaml.cs` | Fixed |
| SDD §5.1 stale ID-column sentence; "only the group headers carry no key" | Fixed |
| Blank groups wrote an empty `Databases` entry | Superseded: the groups are deleted |
| Designer constructor of the Table dialogue's view model hardcodes the name | Left: designer-only |
| Row-0 label of the Table dialogue omits `Grid.Column="0"` | Left: the default is 0 |
| Stale `d:DesignHeight` on the two dialogue windows | Left: designer-only under `SizeToContent` |
| `StartAsync` padding leftover | Left: it is column alignment |
| No `ScrollIntoView` before `ContainerFromIndex` in the focus forwarder | Left: harmless with four-row lists |
| Possible empty tooltip over a blank ID cell | Left: checked in the GUI, none appears |
| Table dialogue `Header` string and underscores | Left: checked in the GUI, they show literally |

## Incidents

- **Computer use was refused from subagents.** Every implementer's computer-use input (a batch, a single key press, four inputs in a row) was refused as a user interrupt, and a
  request by display name failed; the controller found that `request_access` with the full path of `bin\Debug\net10.0\FileAuditor.exe` works, and drove the GUI itself for every
  task from Task 2's rework onward. Task 1's file checks were run from the built exe (the *Open project* picker needed the full path typed in ten-character pieces): a custom
  report location wrote one `Databases` entry holding one table, with no flat `Server`, `Database`, `Table`, `PathColumn` or `IdColumn` keys and no `IdColumn` for a blank ID
  column; a 2.0.0 flat file opened with its values; *Close project* asked nothing; and `{"Databases": null}`, `[null, {Server null, Tables null}]`, `[{a, b, Tables [null]}]` and
  `[]` opened with no error dialogue. The last two screens looked identical, so a scratch harness loading the same files through `SettingsStore` confirmed the results. Task 2's
  dialogue was seen at 400 wide with its height set by content (about 129 pt).
- **The GPG signing timeout.** Signing timed out for both the implementer and the controller on Task 1's fix round; signing was not bypassed, and the user unlocked it before the
  commit.
- **The access-key fix took three rounds.** Round 1 gave the list header labels `_Server` and `_Table`, but Alt+S and Alt+T did not focus the lists, because the `Label.Target`
  pointed at a `ListBox` that cannot take focus. Round 2 still fell through to the File menu. Round 3 made the `ListBox` `Focusable` and not a tab stop, and handled the focus
  event to hand the focus on to a row; the controller then saw both keys work.
