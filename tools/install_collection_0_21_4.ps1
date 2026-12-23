$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.21.4'
$taskCandidate = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskStage = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.elanvr-0.21.4.pending'
$taskBackup = Join-Path $taskRelease 'Installed_0.21.3_before_0.21.4.package'
$taskBaselineHash = '30f258667b0adc70a095d8398950fbc6d3f1c7eb2050535fed8d850740a56754'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw | ConvertFrom-Json
if ($taskManifest.asset_audit_pending -or $taskManifest.asset_audit.status -ne 'PASS') { throw 'Candidate verification incomplete' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 is still running; package was not changed' }
$taskNewHash = (Get-FileHash -LiteralPath $taskCandidate -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskNewHash -ne $taskManifest.package_sha256) { throw 'Candidate hash mismatch' }
$taskOldHash = (Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskOldHash -ne $taskBaselineHash) { throw 'Installed package differs from the inspected 0.21.3 baseline' }
if ((Test-Path -LiteralPath $taskBackup) -and (Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskBaselineHash) { throw 'Backup path contains a different package' }
Copy-Item -LiteralPath $taskTarget -Destination $taskBackup -Force
if ((Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskOldHash) { throw 'Backup verification failed' }
Copy-Item -LiteralPath $taskCandidate -Destination $taskStage -Force
if ((Get-FileHash -LiteralPath $taskStage -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskNewHash) { throw 'Staged package verification failed' }
if (@(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue).Count -ne 0) { throw 'TS3 started before replacement; installed package was not changed' }
[IO.File]::Replace($taskStage,$taskTarget,$taskBackup,$true)
$taskInstalledHash = (Get-FileHash -LiteralPath $taskTarget -Algorithm SHA256).Hash.ToLowerInvariant()
if ($taskInstalledHash -ne $taskNewHash) { throw 'Installed hash mismatch' }
$taskRecord = [ordered]@{ version='0.21.4'; installed_package=$taskTarget; installed_sha256=$taskInstalledHash; backup=$taskBackup; backup_sha256=(Get-FileHash -LiteralPath $taskBackup -Algorithm SHA256).Hash.ToLowerInvariant(); installed_at=(Get-Date -Format o); game_was_closed=$true; game_controlled=$false; saves_changed=$false; caches_changed=$false; in_game_tested=$false }
$taskRecord | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRelease 'installation.json') -Encoding UTF8
$taskRecord | ConvertTo-Json
