$ErrorActionPreference='Stop'
$taskStage='D:/TS3_Modding_Build/OFB/social_motion_0_33_8'
$taskManifest=Get-Content -LiteralPath "$taskStage/candidate/manifest.json" -Raw | ConvertFrom-Json
$taskTarget='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
$taskPending='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.0338.pending'
$taskBackup="$taskStage/candidate/Installed_0.33.7_before_0.33.8.package"
$taskCache='D:/Sims 3 Saves/Los Sims 3/scriptCache.package'
$taskCacheBackup="$taskStage/candidate/scriptCache_before_0.33.8.package"
$taskCandidate="$taskStage/candidate/Elanvr_OpenForBusiness_TS3.package"
$taskBaseline='e092143b6f5c1934d665fdc28b91fc0270c9c13e144a492e731cdce78580f79b'
if($taskManifest.status -ne 'PASS' -or $taskManifest.version -ne '0.33.8' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.focused_reports -ne 3 -or $taskManifest.resources -ne 5128 -or $taskManifest.locale_tables -ne 23 -or $taskManifest.changed_existing_resources -ne 10 -or $taskManifest.added_resources -ne 0){throw 'Incomplete candidate proof'}
foreach($taskProof in @(@($taskManifest.verification_report,$taskManifest.verification_sha256),@($taskManifest.regression_report,$taskManifest.regression_report_sha256))){if((Get-FileHash -LiteralPath $taskProof[0]).Hash.ToLowerInvariant() -ne $taskProof[1]){throw 'Verification mismatch'}}
if((Get-FileHash -LiteralPath $taskCandidate).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256){throw 'Candidate mismatch'}
if(@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count){throw 'Close TS3 normally before installing'}
if((Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant() -ne $taskBaseline -or $taskManifest.installed_baseline_sha256 -ne $taskBaseline){throw 'Unexpected installed release'}
if((Test-Path -LiteralPath $taskPending) -or (Test-Path -LiteralPath $taskBackup) -or (Test-Path -LiteralPath $taskCacheBackup)){throw 'Review retained pending/backup files'}
Copy-Item -LiteralPath $taskCandidate -Destination $taskPending
if((Get-FileHash -LiteralPath $taskPending).Hash.ToLowerInvariant() -ne $taskManifest.package_sha256){throw 'Copy mismatch'}
if(@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count){throw 'TS3 started before replacement'}
[IO.File]::Replace($taskPending,$taskTarget,$taskBackup,$true)
$taskHash=(Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant()
if($taskHash -ne $taskManifest.package_sha256 -or (Get-FileHash -LiteralPath $taskBackup).Hash.ToLowerInvariant() -ne $taskBaseline){throw 'Installed or backup mismatch'}
if(Test-Path -LiteralPath $taskCache){if(@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count){throw 'TS3 started before cache refresh'};Move-Item -LiteralPath $taskCache -Destination $taskCacheBackup}
$taskRecord=[ordered]@{version='0.33.8';installed_package=$taskTarget;installed_sha256=$taskHash;backup=$taskBackup;installed_at=(Get-Date -Format o);game_was_closed=$true;saves_changed=$false;in_game_tested=$false}
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath "$taskStage/candidate/installation.json" -Encoding UTF8
$taskRecord | ConvertTo-Json
