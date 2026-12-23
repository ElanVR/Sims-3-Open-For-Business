$ErrorActionPreference='Stop'
$taskStage='D:/TS3_Modding_Build/OFB/pet_shops_0_32_0'
$taskManifest=Get-Content -LiteralPath "$taskStage/candidate/manifest.json" -Raw | ConvertFrom-Json
$taskTarget='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
$taskPending='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.0320.pending'
$taskBackup="$taskStage/candidate/Installed_0.31.4_before_0.32.0.package"
$taskCache='D:/Sims 3 Saves/Los Sims 3/scriptCache.package'
$taskCacheBackup="$taskStage/candidate/scriptCache_before_0.32.0.package"
$taskCandidate="$taskStage/candidate/Elanvr_OpenForBusiness_TS3.package"
$taskBaselineHash='b0ae07b4c2fb77966105348f401e402c2aff92fb4efef863b0783fc0543b4e73'
if ($taskManifest.status -ne 'PASS' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.version -ne '0.32.0' -or $taskManifest.resources -ne 4813 -or $taskManifest.added_resources -ne 78 -or $taskManifest.locale_tables_extended -ne 23 -or -not $taskManifest.combined_catalog_identity) {throw 'Candidate gate incomplete'}
foreach ($taskProof in @(@($taskManifest.verification_report,$taskManifest.verification_sha256),@($taskManifest.regression_report,$taskManifest.regression_report_sha256))) {
 if ((Get-FileHash -LiteralPath $taskProof[0]).Hash.ToLowerInvariant() -ne $taskProof[1]) {throw 'Verification report mismatch'}
}
if ((Get-FileHash -LiteralPath $taskCandidate).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256) {throw 'Candidate package mismatch'}
if ((Get-FileHash -LiteralPath $taskManifest.identity_ready).Hash.ToLowerInvariant() -ne $taskManifest.identity_ready_sha256) {throw 'Catalog identity ready proof mismatch'}
if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'Close TS3 normally before installing'}
if ((Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant() -ne $taskBaselineHash -or $taskManifest.baseline_sha256 -ne $taskBaselineHash) {throw 'Unexpected installed package'}
if ((Test-Path -LiteralPath $taskPending) -or (Test-Path -LiteralPath $taskBackup) -or (Test-Path -LiteralPath $taskCacheBackup)) {throw 'Review existing staging or backup files'}
Copy-Item -LiteralPath $taskCandidate -Destination $taskPending
if ((Get-FileHash -LiteralPath $taskPending).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256) {throw 'Copy mismatch'}
if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'TS3 started before replacement'}
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
$taskHash=(Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant()
if ($taskHash -ne $taskManifest.package_sha256) {throw 'Installed mismatch'}
if ((Get-FileHash -LiteralPath $taskBackup).Hash.ToLowerInvariant() -ne $taskBaselineHash) {throw 'Backup mismatch'}
if (Test-Path -LiteralPath $taskCache) {
 if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'TS3 started before cache refresh'}
 Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
}
$taskRecord=[ordered]@{version='0.32.0';installed_package=$taskTarget;installed_sha256=$taskHash;backup=$taskBackup;installed_at=(Get-Date -Format o);game_was_closed=$true;saves_changed=$false;in_game_tested=$false}
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath "$taskStage/candidate/installation.json" -Encoding UTF8
$taskRecord | ConvertTo-Json
