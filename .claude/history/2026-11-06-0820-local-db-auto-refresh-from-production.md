# Local database auto-refreshes from production

**Date:** 2026-11-06
**Context:** The daily `MyDigitalLibrary-PullProductionBackup` task only
downloaded the production dump as an off-site copy; the local database
never picked it up (restore only ran on an empty volume) and had drifted
~5 weeks behind (its `db` container had also been stopped since early
October). The owner asked for the task to refresh the local database too.
**Status:** Complete, tested by running the script directly and through
the Scheduled Task. Commit `b0daa18`.

## What changed

`db-backup/pull-from-production.ps1`, after the existing pull:

1. If the local `db` container isn't running, logs and exits (no restore,
   doesn't start Docker); the next run catches up.
2. If the newest production dump isn't the one named in
   `db-backup/.last-restored`: stops `api` + `db-backup`, runs
   `pg_restore --clean --if-exists --single-transaction` inside `db`
   (the dump folder is already mounted at `/backup`), starts them again,
   records the filename.
3. Every run: lists covers on production and locally, copies only the
   missing ones (packed server-side into a tgz and scp'd, since piping
   binary through PowerShell corrupts it; `tr -d '\r'` strips the CRs
   Windows adds to the stdin file list).

## Why

- Once-per-snapshot marker instead of restoring every day: avoids churning
  the local DB (and api restarts) when production hasn't changed.
- Single transaction: a failed restore leaves the previous local data intact.
- Covers synced every run, independent of the restore, so a failed sync
  self-heals the next day.

## Things to know

- Local login becomes the production account (`asp_net_*` is in the dump).
  The seeded `admin@example.com` is re-created empty by the api on start.
- Local-only DB edits are overwritten on the next refresh.
- Before the first manual refresh today, the previous local DB was saved
  as a one-off dump in the session scratchpad (not in the repo).
