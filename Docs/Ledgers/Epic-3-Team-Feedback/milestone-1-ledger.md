# Milestone 1 Ledger — SQL Setup Tab

**Date:** 2026-12-09

Ledger for [`Docs/Plans/Epic-3-Team-Feedback/milestone-1-sql-setup-tab.md`](../../Plans/Epic-3-Team-Feedback/milestone-1-sql-setup-tab.md), executed on branch
`feat/milestone-1-sql-setup-tab`.

## Rulings

- **Task 1 — a project file that holds `Databases` ignores the flat keys entirely.** Cost if wrong: a hand-merged file carrying both shapes loses its flat values on open.
- **Task 1 — the old groups' `ApplyTo` write one database holding one table.** `MainWindowViewModel.Snapshot()` always starts from `AppSettings.Default`, so a project
  file hand-edited to hold several databases or tables loses the extras on the next save until Task 3 removes the two groups. Cost if wrong: none for a one-table project.

- **Task 2 — the Database and Table dialogues are 400 and 440 wide and size their height to their content** (`SizeToContent="Height"`, as the message dialogue does). Cost if wrong:
  none; a width change is one number.

## Plan defects

None found so far.

## Outstanding

- **Task 3:** the old groups show nothing for a database that has no table (`IndexTarget.First` skips it); the new tab replaces them.
- **Review once, later:** opening a project right after *Close project* showed the unsaved-settings prompt for the blank project (`The report location is incomplete`); not compared
  with `main`, so it is unknown whether it predates this milestone.

- **Task 2 / Task 3:** the Table dialogue's rendered size, the OK error-and-refocus flow, and Esc / Cancel of both dialogues were not driven (see Incidents); drive them from the
  SQL Setup tab and record the Table dialogue's measured size here.

## Incidents

- **Task 2 — GUI verification, partly blocked.** Through a temporary hook (reverted), the Add Database dialogue showed at 400 wide with its height set by content: about 129 pt
  outer height on screen (a 12 pt margin below the buttons, no dead space). Every computer-use input (a batch, then a single key press) was refused as a user interrupt, so the
  blank-field error and refocus, Esc, Cancel and the Table dialogue were not observed.
- **Task 1 — GUI verification, observed** (run from the built exe; the Open project picker needed the full path typed in ten-character pieces):
  - Start with a custom report location wrote `FileAuditorSettings.json` with one `Databases` entry holding one table; no top-level `Server` / `Database` / `Table` /
    `PathColumn` / `IdColumn`, and no `IdColumn` for the blank ID column.
  - A 2.0.0 flat file opened with its values in both groups; *Close project* asked nothing and the file's SHA-256 was identical before and after.
  - Files holding `{"Databases": null}`, `[null, {Server null, Tables null}]`, `[{a, b, Tables [null]}]` and `[]` opened with no error dialogue. The last two screens were
    identical, so that `[]` was the file shown, not the previous one, was not distinguished by eye; a scratch harness loading the same files through `SettingsStore` gave empty or
    one-database results without error.
