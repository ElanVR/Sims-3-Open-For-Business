$ErrorActionPreference = 'Stop'
$taskRelease = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.14.3'
$taskSource = Join-Path $taskRelease 'Elanvr_OpenForBusiness_TS3.package'
$taskTarget = 'D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRelease 'manifest.json') -Raw | ConvertFrom-Json
function Assert-GameClosed {
    $taskLive = @(Get-Process | Where-Object { $_.ProcessName -match '^TS3|Sims3' -and ($_.Threads.Count -gt 0 -or $_.MainWindowHandle -ne 0) })
    if ($taskLive.Count) { throw 'TS3 sigue activo; cierra el juego normalmente antes de instalar.' }
}
Assert-GameClosed
$taskSourceHash = (Get-FileHash -LiteralPath $taskSource).Hash.ToLowerInvariant()
$taskOldHash = (Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant()
if ($taskManifest.version -ne '0.14.3' -or $taskManifest.sha256 -ne $taskSourceHash -or $taskManifest.previous_non_script_resources_byte_identical -ne 952 -or $taskManifest.resources -ne 953 -or $taskManifest.test_suites -ne 56 -or $taskManifest.in_game_tested) { throw 'Paquete candidato incorrecto.' }
if ($taskOldHash -ne 'cf6ccde93603edfe3937433579115f7c46edb78a87ec00be0098949e67201749') { throw 'La instalación ya no coincide con la 0.14.2 verificada.' }
$taskProbe = [System.IO.File]::Open($taskTarget, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::None)
$taskProbe.Dispose()
$taskBackup = Join-Path 'D:\TS3_Modding_Backups' ('before_business_fixes_0_14_3_' + (Get-Date -Format 'yyyyMMdd_HHmmss'))
New-Item -ItemType Directory -Path $taskBackup | Out-Null
$taskOldCopy = Join-Path $taskBackup 'Elanvr_OpenForBusiness_TS3_0.14.2.package'
Copy-Item -LiteralPath $taskTarget -Destination $taskOldCopy
if ((Get-FileHash -LiteralPath $taskOldCopy).Hash.ToLowerInvariant() -ne $taskOldHash) { throw 'Copia anterior incorrecta.' }
Assert-GameClosed
Copy-Item -LiteralPath $taskSource -Destination $taskTarget -Force
if ((Get-FileHash -LiteralPath $taskTarget).Hash.ToLowerInvariant() -ne $taskSourceHash) { throw 'Copia instalada incorrecta.' }
$taskCache = 'D:\Sims 3 Saves\Los Sims 3\scriptCache.package'
$taskCacheMoved = Test-Path -LiteralPath $taskCache
if ($taskCacheMoved) { Move-Item -LiteralPath $taskCache -Destination (Join-Path $taskBackup 'scriptCache.package') }
$taskReceipt = [ordered]@{ version='0.14.3'; candidate=$true; installed_at=(Get-Date).ToString('s'); package=$taskTarget; sha256=$taskSourceHash; previous_sha256=$taskOldHash; backup=$taskOldCopy; script_cache_archived=$taskCacheMoved; in_game_tested=$false; runtime_pass=$false; game_controlled=$false; saves_changed=$false }
$taskReceipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRelease 'instalacion.json') -Encoding UTF8
$taskReceipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskBackup 'instalacion.json') -Encoding UTF8
$taskReceipt | ConvertTo-Json
