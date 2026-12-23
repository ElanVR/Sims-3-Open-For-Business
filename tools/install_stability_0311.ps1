$ErrorActionPreference='Stop'
$taskStage='D:/TS3_Modding_Build/OFB/stability_0_31_1'
$taskManifest=Get-Content -LiteralPath "$taskStage/candidate/manifest.json" -Raw | ConvertFrom-Json
$taskTarget='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
$taskPending='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.0311.pending'
$taskBackup="$taskStage/candidate/Installed_0.31.0_before_0.31.1.package"
$taskCache='D:/Sims 3 Saves/Los Sims 3/scriptCache.package'
$taskCacheBackup="$taskStage/candidate/scriptCache_before_0.31.1.package"
if ($taskManifest.status -ne 'PASS' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.version -ne '0.31.1' -or $taskManifest.directed_checks -ne 226) {throw 'Candidate gate incomplete'}
if ((Get-FileHash -LiteralPath $taskManifest.verification_report).Hash.ToLowerInvariant() -ne $taskManifest.verification_sha256) {throw 'Verification report mismatch'}
if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'Close TS3 before installing'}
if ((Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant() -ne '4205a0047f2cc69caad1a9eee3930dbfa4c4b0faedf14c01f80d23ba6b19e2f2') {throw 'Unexpected installed package'}
if ((Test-Path -LiteralPath $taskPending) -or (Test-Path -LiteralPath $taskBackup) -or (Test-Path -LiteralPath $taskCacheBackup)) {throw 'Review existing staging or backup files'}
Copy-Item -LiteralPath "$taskStage/candidate/Elanvr_OpenForBusiness_TS3.package" -Destination $taskPending
if ((Get-FileHash -LiteralPath $taskPending).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256) {throw 'Copy mismatch'}
if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'TS3 started before replacement'}
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
$taskHash=(Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant()
if ($taskHash -ne $taskManifest.package_sha256) {throw 'Installed mismatch'}
if (Test-Path -LiteralPath $taskCache) {
 if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'TS3 started before cache refresh'}
 Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup
}
$taskRecord=[ordered]@{version='0.31.1';installed_package=$taskTarget;installed_sha256=$taskHash;backup=$taskBackup;installed_at=(Get-Date -Format o);game_was_closed=$true;saves_changed=$false;in_game_tested=$false}
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath "$taskStage/candidate/installation.json" -Encoding UTF8
$taskRecord | ConvertTo-Json
