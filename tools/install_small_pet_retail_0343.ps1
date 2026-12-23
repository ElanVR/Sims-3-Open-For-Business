$ErrorActionPreference='Stop'
$taskStage='D:/TS3_Modding_Build/OFB/small_pet_retail_0_34_3'
$taskManifest=Get-Content -LiteralPath "$taskStage/candidate/manifest.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$taskTarget='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
$taskPending='D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.0343.pending'
$taskBackup="$taskStage/candidate/Installed_0.34.2_before_0.34.3.package"
$taskCache='D:/Sims 3 Saves/Los Sims 3/scriptCache.package'
$taskCacheBackup="$taskStage/candidate/scriptCache_before_0.34.3.package"
$taskCandidate="$taskStage/candidate/Elanvr_OpenForBusiness_TS3.package"
$taskBaseline='1c0a7e9b641ce973af4e17f2c28c972b28ca3095bf4f02ba43af057ca4f4b0ff'
if($taskManifest.status -ne 'PASS' -or $taskManifest.version -ne '0.34.3' -or $taskManifest.regression_suites -ne 59 -or $taskManifest.focused_reports -ne 1 -or $taskManifest.resources -ne 5575 -or $taskManifest.locale_tables -ne 23 -or $taskManifest.changed_existing_resources -ne 1 -or $taskManifest.added_resources -ne 0 -or $taskManifest.unchanged_resources -ne 5574){throw 'Incomplete candidate proof'}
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
$taskRecord=[ordered]@{version='0.34.3';installed_package=$taskTarget;installed_sha256=$taskHash;backup=$taskBackup;installed_at=(Get-Date -Format o);game_was_closed=$true;saves_changed=$false;in_game_tested=$false}
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath "$taskStage/candidate/installation.json" -Encoding UTF8
$taskRecord | ConvertTo-Json
