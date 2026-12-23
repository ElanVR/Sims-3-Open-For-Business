param([switch]$ResumeVerifiedCopies)
$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Build\OFB\retail_consideration_0_30_1\candidate'
$taskCandidate = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskPending = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.elanvr-0.30.1.pending'
$taskBackup = Join-Path $taskRelease 'Installed_0.30.0_before_0.30.1.package'
$taskBaseline = '96a585b83d338ecaa33439cbe4db7056de3178255cc40da429736dff75316993'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($taskManifest.version -ne '0.30.1' -or $taskManifest.assembly_version -ne '0.30.1.0' -or $taskManifest.verification.status -ne 'PASS' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.resources -ne 4166 -or $taskManifest.unchanged_resources -ne 4165 -or $taskManifest.changed_existing_resources -ne 1 -or $taskManifest.new_resources -ne 0 -or @($taskManifest.removed_resources).Count -ne 0 -or @($taskManifest.patches).Count -ne 1 -or @($taskManifest.preserved_locale_tables).Count -ne 23 -or $taskManifest.baseline_sha256 -ne $taskBaseline) { throw 'Incomplete DLL-only retail verification' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 is running; installed package has not been changed' }
$taskOldHash = (Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant()
$taskNewHash = (Get-FileHash -LiteralPath $taskCandidate -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskOldHash -ne $taskBaseline -or $taskNewHash -ne $taskManifest.package_sha256) { throw 'Unexpected installed or candidate hash' }
if (((Test-Path -LiteralPath $taskPending) -or (Test-Path -LiteralPath $taskBackup)) -and -not $ResumeVerifiedCopies) { throw 'Inspect existing installation artifacts before retrying' }
if (-not (Test-Path -LiteralPath $taskBackup)) { Copy-Item -LiteralPath $taskTarget -Destination $taskBackup }
if ((Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskBaseline) { throw 'Backup mismatch' }
if (-not (Test-Path -LiteralPath $taskPending)) { Copy-Item -LiteralPath $taskCandidate -Destination $taskPending }
if ((Get-FileHash -LiteralPath $taskPending -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Pending copy mismatch' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 started before replacement; installed package has not been changed' }
if ((Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskBaseline) { throw 'Installed package changed before replacement' }
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
if ((Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Installed hash mismatch' }
$taskCaches = @()
$taskCache = 'D:\Sims 3 Saves\Los Sims 3\scriptCache.package'
if (Test-Path -LiteralPath $taskCache) {
    if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 started before refreshing generated script cache' }
    $taskCacheBackup = Join-Path $taskRelease 'scriptCache_before_0.30.1.package'
    if (Test-Path -LiteralPath $taskCacheBackup) { throw 'Cache backup already exists' }
    $taskCacheHash = (Get-FileHash -LiteralPath $taskCache -Algorithm SHA256).Hash.ToLowerInvariant()
    Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
    if ((Get-FileHash -LiteralPath $taskCacheBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskCacheHash) { throw 'Cache backup mismatch' }
    $taskCaches += [ordered]@{ original=$taskCache; backup=$taskCacheBackup; sha256=$taskCacheHash }
}
$taskRecord = [ordered]@{ version='0.30.1'; installed_package=$taskTarget; installed_sha256=$taskNewHash; backup=$taskBackup; backup_sha256=$taskBaseline; installed_at=(Get-Date -Format o); game_was_closed=$true; game_controlled=$false; saves_changed=$false; cache_backups=$taskCaches; in_game_tested=$false }
$taskRecord | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskRelease 'installation.json') -Encoding UTF8
$taskRecord | ConvertTo-Json -Depth 5
