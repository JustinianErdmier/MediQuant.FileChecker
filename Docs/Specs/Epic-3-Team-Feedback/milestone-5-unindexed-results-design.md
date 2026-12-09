# Milestone 5 — Unindexed Results in the Results Table: Design

**Date:** 2026-12-09 **Status:** Placeholder — to be brainstormed

A placeholder, kept in the epic at the user's request so the question is not lost. The user is brainstorming it with the team; nothing here is decided, and no plan is written
until this document is.

## 1. The question

Milestone 4 ([`milestone-4-results-table-design.md`](milestone-4-results-table-design.md)) writes the Missing Files audit's problem files to `[_DMS_].[FileAuditResults]` in the
database each index table lives in. The Unindexed Files audit is left out (option A, the user's), because an unindexed file belongs to no table, and so to no database: every
folder is checked against every table of every database (milestone 3), and a file is unindexed precisely because none of them holds it.

What this milestone must settle is **where an unindexed file's row goes, and what it holds**.

## 2. What is already fixed

- The table's shape (milestone 4, §4): `AuditDirection` already allows `Unindexed Files`, and `SourceTable` and `FileId` would have no value for an unindexed file. Whether
  `SourceTable` becomes nullable, or holds something else, is part of the question.
- The two audits stay exact mirrors: every folder is checked against every table (milestone 3, the user's).
- Only problem files go in the table, for follow-up work (the user's).

## 3. Options raised in conversation (none chosen)

- Write every unindexed file to **every** audited database's results table. Works with no new input, but a project with three databases gets each file three times, and the table is
  add-only.
- Write to **one** database the user names for the project.
- Something the team proposes.

## 4. Still to decide

Where the rows go; what `SourceTable` and `FileId` hold; whether *Unverified* folders and links (SDD §7.1) are rows too; the UI, if any. The SDD is amended when this design is.
