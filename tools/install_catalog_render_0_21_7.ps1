$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.21.7'
$taskCandidate = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskStage = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.elanvr-0.21.7.pending'
$taskBackup = Join-Path $taskRelease 'Installed_0.21.6_before_0.21.7.package'
$taskBaselineHash = '385f883058e9ead50a2d498a4afc4ed2ce6b29d4588a5d60d52e1d77975b7da4'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw | ConvertFrom-Json
if ($taskManifest.asset_audit_pending -or $taskManifest.asset_audit.status -ne 'PASS') { throw 'Candidate verification incomplete' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 is still running; package was not changed' }
$taskNewHash = (Get-FileHash -LiteralPath $taskCandidate -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskNewHash -ne $taskManifest.package_sha256) { throw 'Candidate hash mismatch' }
$taskOldHash = (Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskOldHash -ne $taskBaselineHash) { throw 'Installed package differs from the inspected 0.21.6 baseline' }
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
$taskCacheBackup = Join-Path $taskRelease 'compositorCache_before_0.21.7.package'
$taskCacheMoved = $false
$taskCacheHash = $null
if ((Test-Path -LiteralPath $taskCache) -and @(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -eq 0) {
    if (Test-Path -LiteralPath $taskCacheBackup) { throw 'Compositor backup already exists; preserve it and inspect before retrying' }
    $taskCacheHash = (Get-FileHash -LiteralPath $taskCache -Algorithm SHA256).Hash.ToLowerInvariant()
    Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
    if ((Get-FileHash -LiteralPath $taskCacheBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskCacheHash) { throw 'Compositor backup verification failed' }
    $taskCacheMoved = $true
}
# Generated Buy thumbnails retain the previous color previews under the same IDs.
$taskThumb = 'D:\Sims 3 Saves\Los Sims 3\Thumbnails\ObjectThumbnails.package'
$taskThumbBackup = Join-Path $taskRelease 'ObjectThumbnails_before_0.21.7.package'
$taskThumbMoved = $false
$taskThumbHash = $null
if ((Test-Path -LiteralPath $taskThumb) -and @(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -eq 0) {
    if (Test-Path -LiteralPath $taskThumbBackup) { throw 'Thumbnail backup already exists; preserve and inspect it' }
    $taskThumbHash = (Get-FileHash -LiteralPath $taskThumb -Algorithm SHA256).Hash.ToLowerInvariant()
    Move-Item -LiteralPath $taskThumb -Destination $taskThumbBackup
    if ((Get-FileHash -LiteralPath $taskThumbBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskThumbHash) { throw 'Thumbnail backup verification failed' }
    $taskThumbMoved = $true
}
$taskRecord = [ordered]@{ version='0.21.7'; installed_package=$taskTarget; installed_sha256=$taskInstalledHash; backup=$taskBackup; backup_sha256=(Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant(); installed_at=(Get-Date -Format o); game_was_closed=$true; game_controlled=$false; saves_changed=$false; caches_changed=($taskCacheMoved -or $taskThumbMoved); thumbnails_backup=$taskThumbBackup; thumbnails_sha256=$taskThumbHash; compositor_cache_backup=$taskCacheBackup; compositor_cache_sha256=$taskCacheHash; in_game_tested=$false }
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRelease 'installation.json') -Encoding UTF8
$taskRecord | ConvertTo-Json
