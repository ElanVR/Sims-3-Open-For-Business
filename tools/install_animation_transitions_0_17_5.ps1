$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.17.5'
$taskSource = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskPrevious = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.17.4\Elanvr_OpenForBusiness_TS3.package'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw | ConvertFrom-Json
function Assert-GameClosed {
 $taskLive = @(Get-Process | Where-Object { $_.ProcessName -match '^TS3|Sims3' -and ($_.Threads.Count -gt 0 -or $_.MainWindowHandle -ne 0) })
 if ($taskLive.Count) { throw 'TS3 sigue activo; cierra el juego normalmente antes de instalar.' }
}
Assert-GameClosed
$taskHash = (Get-FileHash -LiteralPath $taskSource).Hash.ToLowerInvariant()
$taskOldHash = (Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant()
if ($taskManifest.version -ne '0.17.5' -or $taskManifest.sha256 -ne $taskHash -or $taskManifest.test_suites -ne 21 -or $taskManifest.previous_resources_byte_identical -ne 1550 -or $taskManifest.changed_non_script_resources -ne 51 -or $taskManifest.new_resources -ne 0 -or $taskManifest.clips_changed -ne 0 -or $taskManifest.carry_resources_changed -ne 0 -or $taskManifest.in_game_tested) { throw 'Candidata no verificada.' }
if ($taskOldHash -ne 'ed7304a58645b6a026418645f6b4f7913da65de56d021a47fd313d9f494f7ff8' -or (Get-FileHash -LiteralPath $taskPrevious).Hash.ToLowerInvariant() -ne $taskOldHash) { throw 'Instalado y respaldo deben coincidir con 0.17.4.' }
$taskProbe = [System.IO.File]::Open($taskTarget,[System.IO.FileMode]::Open,[System.IO.FileAccess]::Read,[System.IO.FileShare]::None)
$taskProbe.Dispose()
$taskBackup = Join-Path 'D:\TS3_Modding_Backups' ('before_animation_transitions_0_17_5_' + (Get-Date -Format 'yyyyMMdd_HHmmss'))
New-Item -ItemType Directory -Path $taskBackup | Out-Null
$taskStaged = $taskTarget + '.pending'
if (Test-Path -LiteralPath $taskStaged) {
 if ((Get-FileHash -LiteralPath $taskStaged).Hash.ToLowerInvariant() -ne $taskHash) { throw 'Existe una copia temporal distinta; revísala antes de continuar.' }
} else { Copy-Item -LiteralPath $taskSource -Destination $taskStaged }
if ((Get-FileHash -LiteralPath $taskStaged).Hash.ToLowerInvariant() -ne $taskHash) { throw 'Copia temporal incorrecta.' }
Assert-GameClosed
# Replace on the destination volume, after both hashes and the process check.
# No partial installed package if D: disconnects during the staging copy.
[System.IO.File]::Replace($taskStaged,$taskTarget,[NullString]::Value)
if ((Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant() -ne $taskHash) { throw 'Copia instalada incorrecta.' }
$taskCache = 'D:\Sims 3 Saves\Los Sims 3\scriptCache.package'
$taskCacheMoved = Test-Path -LiteralPath $taskCache
if ($taskCacheMoved) { Move-Item -LiteralPath $taskCache -Destination (Join-Path $taskBackup 'scriptCache.package') }
$taskReceipt = [ordered]@{ version='0.17.5'; candidate=$true; installed_at=(Get-Date).ToString('s'); package=$taskTarget; sha256=$taskHash; previous_sha256=$taskOldHash; backup=$taskPrevious; backup_reused=$true; script_cache_archived=$taskCacheMoved; in_game_tested=$false; runtime_pass=$false; game_controlled=$false; saves_changed=$false }
$taskReceipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRelease 'instalacion.json') -Encoding UTF8
$taskReceipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskBackup 'instalacion.json') -Encoding UTF8
$taskReceipt | ConvertTo-Json
