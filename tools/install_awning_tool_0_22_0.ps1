$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.22.0'
$taskCandidate = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskPending = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.elanvr-0.22.0.pending'
$taskBackup = Join-Path $taskRelease 'Installed_0.21.7_before_0.22.0.package'
$taskBaseline = '3cab544bf9520de3c5b5f9df8707d57da16597e9d2457a609ab9c251632bb5d7'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw | ConvertFrom-Json
if ($taskManifest.asset_audit_pending -or $taskManifest.asset_audit.status -ne 'PASS' -or $taskManifest.verification.status -ne 'PASS') { throw 'Incomplete verification' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 is running; the installed package has not been changed' }
$taskOldHash = (Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant()
$taskNewHash = (Get-FileHash -LiteralPath $taskCandidate -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskOldHash -ne $taskBaseline -or $taskNewHash -ne $taskManifest.package_sha256) { throw 'Unexpected installed or candidate hash' }
if (Test-Path -LiteralPath $taskPending) { throw 'Pending installation already exists; inspect it before retrying' }
if ((Test-Path -LiteralPath $taskBackup) -and (Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskBaseline) { throw 'Different backup exists' }
Copy-Item -LiteralPath $taskTarget -Destination $taskBackup -Force
if ((Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskBaseline) { throw 'Backup verification failed' }
Copy-Item -LiteralPath $taskCandidate -Destination $taskPending
if ((Get-FileHash -LiteralPath $taskPending -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Pending copy verification failed' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 started before replacement; installed package has not changed' }
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
if ((Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Installed hash mismatch' }
$taskCache = 'D:\Sims 3 Saves\Los Sims 3\scriptCache.package'
$taskCacheBackup = Join-Path $taskRelease 'scriptCache_before_0.22.0.package'
$taskCacheMoved = $false
if ((Test-Path -LiteralPath $taskCache) -and @(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -eq 0) {
    if (Test-Path -LiteralPath $taskCacheBackup) { throw 'Script cache backup already exists' }
    $taskCacheHash = (Get-FileHash -LiteralPath $taskCache -Algorithm SHA256).Hash.ToLowerInvariant()
    Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
    if ((Get-FileHash -LiteralPath $taskCacheBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskCacheHash) { throw 'Cache backup verification failed' }
    $taskCacheMoved = $true
}
$taskRecord = [ordered]@{ version='0.22.0'; installed_package=$taskTarget; installed_sha256=$taskNewHash; backup=$taskBackup; backup_sha256=$taskBaseline; installed_at=(Get-Date -Format o); game_was_closed=$true; game_controlled=$false; saves_changed=$false; script_cache_backed_up=$taskCacheMoved; in_game_tested=$false }
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRelease 'installation.json') -Encoding UTF8
$taskRecord | ConvertTo-Json
