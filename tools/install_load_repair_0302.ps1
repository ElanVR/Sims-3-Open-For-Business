$ErrorActionPreference = 'Stop'
$taskStage = 'D:\TS3_Modding_Build\OFB\load_crash_0_30_2'
$taskCandidate = Join-Path $taskStage 'candidate\Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskPending = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.elanvr-0.30.2.pending'
$taskBackup = Join-Path $taskStage 'candidate\Installed_0.29.5_before_0.30.2.package'
$taskOld = 'ebe68081794d4941ec0c944926945a0d8c5e7f9bc06c0334489bf40dab399bfb'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskStage 'candidate\manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($taskManifest.status -ne 'PASS' -or $taskManifest.version -ne '0.30.2' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.unchanged_resources -ne 4165) {throw 'Invalid candidate proof'}
if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'Close TS3 before installing'}
if ((Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant() -ne $taskOld) {throw 'Installed package is no longer the verified 0.29.5'}
if ((Get-FileHash -LiteralPath $taskCandidate).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256) {throw 'Candidate changed'}
if ((Test-Path -LiteralPath $taskBackup) -or (Test-Path -LiteralPath $taskPending)) {throw 'Review previous installation artifacts'}
Copy-Item -LiteralPath $taskTarget -Destination $taskBackup
Copy-Item -LiteralPath $taskCandidate -Destination $taskPending
if ((Get-FileHash -LiteralPath $taskPending).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256 -or (Get-FileHash -LiteralPath $taskBackup).Hash.ToLowerInvariant() -ne $taskOld) {throw 'Copy verification failed'}
if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'TS3 started before replacement'}
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
if ((Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256) {throw 'Installed verification failed'}
$taskCache = 'D:\Sims 3 Saves\Los Sims 3\scriptCache.package'
$taskCacheBackup = Join-Path $taskStage 'candidate\scriptCache_before_0.30.2.package'
if (Test-Path -LiteralPath $taskCache) {
 if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'TS3 started before cache refresh'}
 Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
}
$taskRecord = [ordered]@{version='0.30.2';installed_package=$taskTarget;installed_sha256=$taskManifest.package_sha256;backup=$taskBackup;backup_sha256=$taskOld;installed_at=(Get-Date -Format o);game_was_closed=$true;saves_changed=$false;in_game_tested=$false;cache_backup=$taskCacheBackup}
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskStage 'candidate\installation.json') -Encoding UTF8
$taskRecord | ConvertTo-Json
