$ErrorActionPreference='Stop'
$taskStage='D:/TS3_Modding_Build/OFB/awning_ui_0_30_5'
$taskManifest=Get-Content -LiteralPath "$taskStage/candidate/manifest.json" -Raw | ConvertFrom-Json
$taskTarget='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
$taskPending='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.0305.pending'
if ($taskManifest.status -ne 'PASS' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.negative_controls -ne 5 -or $taskManifest.version -ne '0.30.5') {throw 'Candidate gate incomplete'}
if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'Close TS3 before installing'}
if ((Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant() -ne 'a5f20a84d3cbd77d49170a658f5f327f4dcbe743a6090877440017cb71dafdda') {throw 'Unexpected installed package'}
if (Test-Path -LiteralPath $taskPending) {throw 'Review existing pending copy'}
Copy-Item -LiteralPath "$taskStage/candidate/Elanvr_OpenForBusiness_TS3.package" -Destination $taskPending
if ((Get-FileHash -LiteralPath $taskPending).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256) {throw 'Copy mismatch'}
if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'TS3 started before replacement'}
$taskBackup="$taskStage/candidate/Installed_0.30.4_before_0.30.5.package"
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
$taskHash=(Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant()
if ($taskHash -ne $taskManifest.package_sha256) {throw 'Installed mismatch'}
$taskCache='D:/Sims 3 Saves/Los Sims 3/scriptCache.package'
if (Test-Path -LiteralPath $taskCache) {
 if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) {throw 'TS3 started before cache refresh'}
 Move-Item -LiteralPath $taskCache -Destination "$taskStage/candidate/scriptCache_before_0.30.5.package"
}
$taskRecord=[ordered]@{version='0.30.5';installed_package=$taskTarget;installed_sha256=$taskHash;backup=$taskBackup;installed_at=(Get-Date -Format o);game_was_closed=$true;saves_changed=$false;in_game_tested=$false}
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath "$taskStage/candidate/installation.json" -Encoding UTF8
$taskRecord | ConvertTo-Json
