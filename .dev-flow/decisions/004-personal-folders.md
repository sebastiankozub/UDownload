# 004: personal folders for downloaded files

Status: accepted
Date: 2026-12-07 (page renamed to "Library" and milestone renamed to M6 media library on 2026-12-08)

## Problem

"Downloaded Files" is one flat list of everything in the download volume (`GET /api/StreamStorage/files`). Each user wants to sort files into their own tree.

## Options

| Option | For | Against |
|---|---|---|
| A. Folders only in the database, files stay where they are | each user has their own tree; downloads and disk layout unchanged | the database must cope with files that disappear from disk |
| B. Move files on disk | visible outside the app | one tree for everybody |
| Do nothing | | flat list |

## Decision

A (chosen by the user). The page is renamed to "Library" and is open to every user ("Files" is now the admin view of the whole volume, roadmap M4). Uses the database of `003-accounts.md`.

## Not doing

- Creating, moving or renaming anything on disk.
- Sharing folders between users.

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| A file is identified by its relative path, which breaks if it is moved or renamed on disk | decide in `sort-files`; test with a missing file | open |
| One user reaches another's folders | test every folder endpoint with a second user | open |

## Slices

1. `library-page`
2. `personal-folders`
3. `sort-files`

## Answers

1. New and unsorted files show in a top-level "Unsorted" folder.
2. A file is in one folder at most.
3. Deleting a folder sends its files back to "Unsorted"; nothing is deleted from disk.
4. A user can give a file their own name, shown only to them.
5. Files are not deleted from disk in this milestone; deleting is admin-only, in M4 (`delete-files`).
