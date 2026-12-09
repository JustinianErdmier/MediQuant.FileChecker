# Milestone 6 — Release 3.0.0: Design

**Date:** 2026-12-09

The last milestone of Epic 3 (the user's). The master SDD ([`1-file-auditor-master-design.md`](../1-file-auditor-master-design.md)) stays the contract. This milestone changes
no behaviour: it sets the version and brings the user guide up to date with milestones 1 to 5.

## 1. Intent

Epic 3 changes how File Auditor is set up (the SQL Setup tab), what its reports say (every table named, sections per table) and what it writes (the results table). The team reads
the user guide, not the SDD, so the guide must say all of that before 3.0.0 reaches them.

## 2. Goals, non-goals

- **Goals:** version **3.0.0** everywhere it appears; the user guide rewritten where Epic 3 changed what it describes; a *Version 3.0.0* changelog entry.
- **Non-goals:** any change to the app's behaviour; publishing the executable or tagging the release (the user's calls, outside the plan); the wiki article behind *Help Topics*
  (`HelpLinks.UserGuideUrl` stays as it is unless the user gives an address).

## 3. The version

`3.0.0` in the `.csproj` (version, assembly and file versions), the About box (SDD §5.7, which reads it), SDD §4's naming table, and anywhere else the build finds `2.0.0` as the
app's version (not in history: the SDD's §10 and the changelog keep 2.0.0 where they speak of it). The copyright year stays 2026.

## 4. The user guide

`Docs/UserGuide.md`, keeping its numbering style, its British English and the 180-character wrap:

- **0 Introduction**, **1 Words Used in This Guide**: several databases and tables; the results table; new words (*results table*, *source table*).
- **2 Quick Start**: start on the SQL Setup tab.
- **3 A Tour of the Main Window**: §3.1 *SQL Server Connection* becomes the SQL Setup tab (its lists, the dialogues, removing a database); the tab list in §3.3.
- **4 Missing Files Audit**: the run across tables (§4.3), the report's `Tables:` header and per-table sections (§4.4), and a new section on the **results table**: where it is,
  what it holds, when it is written (completed runs only), the column list, and what a failed write means.
- **5 Unindexed Files Audit**: indexed means "in any table"; the report's `Tables:` header.
- **6 / 7 Project settings**: the `Databases` key and the opening of 2.0.0 project files.
- **8 Key Optimisations & Design Choices**: the shared caches across tables, the varchar warning over several columns (§8.4).
- **9 Troubleshooting** and **10 FAQ**: a failed results write; an empty database refused at Start; a path listed in two tables.
- **14 Changelog**: *Version 3.0.0*, listing the epic's changes, dated when the milestone runs.
- Milestone 5's outcome, whatever the team decides, is described only if it has been built; otherwise the guide says unindexed files are not yet written to the results table.

Screenshots or diagrams in the guide, if any, are redrawn for the new layout. `Docs/TeamsIntroMessage.md` is updated only if it names something Epic 3 changed.

## 5. The SDD

Amend §4 (the version) and §5.7 (the About box's version), and add this milestone's line to §10.
