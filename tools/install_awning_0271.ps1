$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Build\OFB\awning_orientation_0_27_1\candidate'
$taskCandidate = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskPending = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.elanvr-0.27.1.pending'
$taskBackup = Join-Path $taskRelease 'Installed_0.27.0_before_0.27.1.package'
$taskBaseline = '117dd9d2b2b5653420f56fa1c28c6b98e37ffa56a1fe72e7b1af3dc13560cbea'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw | ConvertFrom-Json
if ($taskManifest.version -ne '0.27.1' -or $taskManifest.verification.status -ne 'PASS' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.resources -ne 3942 -or $taskManifest.changed_existing_resources -le 1 -or $taskManifest.changed_existing_resources -gt 235 -or $taskManifest.unchanged_resources -ne (3942 - $taskManifest.changed_existing_resources) -or @($taskManifest.patches).Count -ne $taskManifest.changed_existing_resources -or $taskManifest.new_resources -ne 0 -or $taskManifest.assembly_version -ne '0.27.1.0' -or $taskManifest.baseline_sha256 -ne $taskBaseline) { throw 'Incomplete awning orientation verification' }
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
if ((Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskBaseline) { throw 'Installed package changed before replacement' }
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
if ((Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Installed hash mismatch' }
$taskCaches = @()
foreach ($taskCache in @('D:\Sims 3 Saves\Los Sims 3\scriptCache.package')) {
    if (Test-Path -LiteralPath $taskCache) {
        if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 started before refreshing generated caches' }
        $taskCacheBackup = Join-Path $taskRelease (([IO.Path]::GetFileNameWithoutExtension($taskCache)) + '_before_0.27.1.package')
        if (Test-Path -LiteralPath $taskCacheBackup) { throw 'Cache backup already exists' }
        $taskCacheHash = (Get-FileHash -LiteralPath $taskCache -Algorithm SHA256).Hash.ToLowerInvariant()
        Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
        if ((Get-FileHash -LiteralPath $taskCacheBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskCacheHash) { throw 'Cache backup mismatch' }
        $taskCaches += [ordered]@{ original=$taskCache; backup=$taskCacheBackup; sha256=$taskCacheHash }
    }
}
$taskRecord = [ordered]@{ version='0.27.1'; installed_package=$taskTarget; installed_sha256=$taskNewHash; backup=$taskBackup; backup_sha256=$taskBaseline; installed_at=(Get-Date -Format o); game_was_closed=$true; game_controlled=$false; saves_changed=$false; assembly_unchanged=$false; cache_backups=$taskCaches; in_game_tested=$false }
$taskRecord | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskRelease 'installation.json') -Encoding UTF8
$taskRecord | ConvertTo-Json -Depth 5
