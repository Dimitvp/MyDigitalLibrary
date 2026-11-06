# Pulls the newest production database backup down to this folder — the
# one genuinely off-site copy of the live data (everything else, including
# Hetzner's own weekly VM snapshot, still lives on/behind the same Hetzner
# account) — and then refreshes the local Docker database from it, so local
# dev always mirrors production. Safe to run repeatedly:
#   - skips the download if the newest production file is already present
#     locally by name (timestamps are unique, so "already have this
#     filename" == "already have this snapshot");
#   - skips the restore if that snapshot is already the one recorded in
#     .last-restored. A day when Docker / the local db wasn't running just
#     leaves the marker behind, and the next run catches up.
#
# The restore REPLACES the local database with production's (including the
# login — sign in locally with the production account). Local-only edits
# are not lost outright: the local db-backup sidecar dumps them into this
# same folder, but they are overwritten in the live local database.
#
# Cover images are files, not database rows, so they're synced separately:
# only filenames missing locally are copied (they're content-hashed, so a
# name that exists locally is already the right image).
#
# Also reuses the existing local disaster-recovery path: if this machine's
# `pgdata` volume is ever wiped, docker/db-init/10-restore-if-exists.sh
# restores from whichever .dump in this folder sorts newest by filename.
#
# Registered as a daily Windows Scheduled Task — see db-backup/README.md.

$ErrorActionPreference = 'Stop'

$Server = 'root@46.62.253.87'
$RemoteDir = '/opt/biblioteka/db-backup'
$RemoteApiContainer = 'biblioteka-api'
$LocalDir = $PSScriptRoot
$RepoRoot = Split-Path $LocalDir -Parent
$LogFile = Join-Path $LocalDir 'pull-from-production.log'
$LastRestoredFile = Join-Path $LocalDir '.last-restored'

function Write-Log {
    param([string]$Message)
    $line = "$(Get-Date -Format o) $Message"
    Add-Content -Path $LogFile -Value $line
    Write-Output $line
}

function Assert-Success {
    param([string]$What)
    if ($LASTEXITCODE -ne 0) {
        throw "$What exited with code $LASTEXITCODE"
    }
}

function Test-LocalDbRunning {
    $running = docker compose ps --status running --services 2>$null
    return $LASTEXITCODE -eq 0 -and ($running -contains 'db')
}

function Restore-LocalDatabase {
    param([string]$FileName)

    # api and the local backup sidecar hold connections and would block the
    # DROPs in pg_restore --clean; stop them for the duration.
    docker compose stop api db-backup | Out-Null
    try {
        docker compose exec -T db sh -c "pg_restore -U `"`$POSTGRES_USER`" -d `"`$POSTGRES_DB`" --no-owner --clean --if-exists --single-transaction /backup/$FileName"
        Assert-Success 'pg_restore'
    }
    finally {
        docker compose start api db-backup | Out-Null
    }
}

function Sync-Covers {
    $remoteCovers = @(ssh $Server "docker exec $RemoteApiContainer ls -1 /app/covers")
    Assert-Success 'listing production covers'

    $localCovers = @(docker compose exec -T api ls -1 /app/covers)
    Assert-Success 'listing local covers'

    $missing = @($remoteCovers | Where-Object { $_ -and ($localCovers -notcontains $_) })
    if ($missing.Count -eq 0) {
        Write-Log 'Covers already in sync.'
        return
    }

    $remoteTar = '/tmp/biblioteka-covers-sync.tgz'
    $localTar = Join-Path ([IO.Path]::GetTempPath()) 'biblioteka-covers-sync.tgz'

    # The file list goes over stdin and the archive is written server-side,
    # then scp'd — piping binary tar output through PowerShell would corrupt it.
    # tr strips the CR that Windows adds to every line piped into ssh.
    $missing -join "`n" | ssh $Server "tr -d '\r' | docker exec -i $RemoteApiContainer tar -czf - -C /app/covers -T - > $remoteTar"
    Assert-Success 'packing covers on production'
    try {
        scp "${Server}:$remoteTar" $localTar
        Assert-Success 'scp of covers'
    }
    finally {
        ssh $Server "rm -f $remoteTar"
    }

    try {
        docker compose cp $localTar api:/tmp/covers-sync.tgz | Out-Null
        Assert-Success 'copying covers into the api container'
        docker compose exec -T api sh -c 'tar -xzf /tmp/covers-sync.tgz -C /app/covers && rm /tmp/covers-sync.tgz'
        Assert-Success 'extracting covers'
    }
    finally {
        Remove-Item $localTar -ErrorAction SilentlyContinue
    }

    Write-Log "Copied $($missing.Count) missing cover(s) from production."
}

try {
    Set-Location $RepoRoot

    $latestRemotePath = (ssh $Server "ls -1 $RemoteDir/mydigitallibrary_*.dump 2>/dev/null | sort | tail -n 1").Trim()

    if ([string]::IsNullOrWhiteSpace($latestRemotePath)) {
        Write-Log 'No backup files found on production — nothing to pull.'
        exit 0
    }

    $fileName = Split-Path $latestRemotePath -Leaf
    $localPath = Join-Path $LocalDir $fileName

    if (Test-Path $localPath) {
        Write-Log "Already have the newest production snapshot ($fileName)."
    }
    else {
        Write-Log "Pulling $fileName from production..."
        scp "${Server}:${latestRemotePath}" $LocalDir
        Assert-Success 'scp'
        Write-Log "Pulled $fileName successfully."
    }

    if (-not (Test-LocalDbRunning)) {
        Write-Log 'Local db container is not running — skipping the local refresh, will retry on the next run.'
        exit 0
    }

    $lastRestored = if (Test-Path $LastRestoredFile) { (Get-Content $LastRestoredFile -Raw).Trim() } else { '' }
    if ($lastRestored -eq $fileName) {
        Write-Log 'Local database already has this snapshot — nothing to restore.'
    }
    else {
        Write-Log "Restoring $fileName into the local database..."
        Restore-LocalDatabase $fileName
        Set-Content -Path $LastRestoredFile -Value $fileName
        Write-Log "Local database restored from $fileName."
    }

    # Every run, not only after a restore — cheap when nothing is missing,
    # and a failed sync simply retries the next day.
    Sync-Covers
}
catch {
    Write-Log "ERROR: $_"
    exit 1
}
