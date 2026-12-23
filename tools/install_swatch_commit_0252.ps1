$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.25.2'
$taskCandidate = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskPending = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.elanvr-0.25.2.pending'
$taskBackup = Join-Path $taskRelease 'Installed_0.25.1_before_0.25.2.package'
$taskBaseline = '247c4c1037dd76085d8929486f5246c6613596799f113614ecc0c31d1887eea1'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw | ConvertFrom-Json
if ($taskManifest.verification.status -ne 'PASS' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.unchanged_resources -ne 3787 -or -not $taskManifest.assembly_unchanged) { throw 'Incomplete asset verification' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 is running; installed package has not been changed' }
$taskOldHash = (Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant()
$taskNewHash = (Get-FileHash -LiteralPath $taskCandidate -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskOldHash -ne $taskBaseline -or $taskNewHash -ne $taskManifest.package_sha256) { throw 'Unexpected installed or candidate hash' }
if ((Test-Path -LiteralPath $taskPending) -or (Test-Path -LiteralPath $taskBackup)) { throw 'Inspect existing install artifacts before retrying' }
Copy-Item -LiteralPath $taskTarget -Destination $taskBackup
if ((Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskBaseline) { throw 'Backup mismatch' }
Copy-Item -LiteralPath $taskCandidate -Destination $taskPending
if ((Get-FileHash -LiteralPath $taskPending -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Pending copy mismatch' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 started before replacement; installed package has not been changed' }
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
if ((Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Installed hash mismatch' }
$taskCaches = @()
foreach ($taskCache in @('D:\Sims 3 Saves\Los Sims 3\compositorCache.package','D:\Sims 3 Saves\Los Sims 3\Thumbnails\ObjectThumbnails.package')) {
    if (Test-Path -LiteralPath $taskCache) {
        if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 started before refreshing generated caches' }
        $taskCacheBackup = Join-Path $taskRelease (([IO.Path]::GetFileNameWithoutExtension($taskCache)) + '_before_0.25.2.package')
        if (Test-Path -LiteralPath $taskCacheBackup) { throw 'Cache backup already exists' }
        $taskCacheHash = (Get-FileHash -LiteralPath $taskCache -Algorithm SHA256).Hash.ToLowerInvariant()
        Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
        if ((Get-FileHash -LiteralPath $taskCacheBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskCacheHash) { throw 'Cache backup mismatch' }
        $taskCaches += [ordered]@{ original=$taskCache; backup=$taskCacheBackup; sha256=$taskCacheHash }
    }
}
$taskRecord = [ordered]@{ version='0.25.2'; installed_package=$taskTarget; installed_sha256=$taskNewHash; backup=$taskBackup; backup_sha256=$taskBaseline; installed_at=(Get-Date -Format o); game_was_closed=$true; game_controlled=$false; saves_changed=$false; assembly_unchanged=$true; cache_backups=$taskCaches; in_game_tested=$false }
$taskRecord | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskRelease 'installation.json') -Encoding UTF8
$taskRecord | ConvertTo-Json -Depth 5
