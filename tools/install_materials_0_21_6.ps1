$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.21.6'
$taskCandidate = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskStage = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.elanvr-0.21.6.pending'
$taskBackup = Join-Path $taskRelease 'Installed_0.21.5_before_0.21.6.package'
$taskBaselineHash = 'adaf5c8aba2d48026cb6583c648e21cf69a3fd4f11ce255f660aa6090ba3880d'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw | ConvertFrom-Json
if ($taskManifest.asset_audit_pending -or $taskManifest.asset_audit.status -ne 'PASS') { throw 'Candidate verification incomplete' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 is still running; package was not changed' }
$taskNewHash = (Get-FileHash -LiteralPath $taskCandidate -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskNewHash -ne $taskManifest.package_sha256) { throw 'Candidate hash mismatch' }
$taskOldHash = (Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskOldHash -ne $taskBaselineHash) { throw 'Installed package differs from the inspected 0.21.5 baseline' }
if ((Test-Path -LiteralPath $taskBackup) -and (Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskBaselineHash) { throw 'Backup path contains a different package' }
Copy-Item -LiteralPath $taskTarget -Destination $taskBackup -Force
if ((Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskOldHash) { throw 'Backup verification failed' }
Copy-Item -LiteralPath $taskCandidate -Destination $taskStage -Force
if ((Get-FileHash -LiteralPath $taskStage -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Staged package verification failed' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 started before replacement; installed package was not changed' }
[IO.File]::Replace($taskStage,$taskTarget,$taskBackup,$true)
$taskInstalledHash = (Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskInstalledHash -ne $taskNewHash) { throw 'Installed hash mismatch' }
# Preserve generated compositor textures so the new alpha recipes are used.
$taskCache = 'D:\Sims 3 Saves\Los Sims 3\compositorCache.package'
$taskCacheBackup = Join-Path $taskRelease 'compositorCache_before_0.21.6.package'
$taskCacheMoved = $false
$taskCacheHash = $null
if ((Test-Path -LiteralPath $taskCache) -and @(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -eq 0) {
    if (Test-Path -LiteralPath $taskCacheBackup) { throw 'Compositor backup already exists; preserve it and inspect before retrying' }
    $taskCacheHash = (Get-FileHash -LiteralPath $taskCache -Algorithm SHA256).Hash.ToLowerInvariant()
    Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
    if ((Get-FileHash -LiteralPath $taskCacheBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskCacheHash) { throw 'Compositor backup verification failed' }
    $taskCacheMoved = $true
}
$taskRecord = [ordered]@{ version='0.21.6'; installed_package=$taskTarget; installed_sha256=$taskInstalledHash; backup=$taskBackup; backup_sha256=(Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant(); installed_at=(Get-Date -Format o); game_was_closed=$true; game_controlled=$false; saves_changed=$false; caches_changed=$taskCacheMoved; compositor_cache_backup=$taskCacheBackup; compositor_cache_sha256=$taskCacheHash; in_game_tested=$false }
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRelease 'installation.json') -Encoding UTF8
$taskRecord | ConvertTo-Json
