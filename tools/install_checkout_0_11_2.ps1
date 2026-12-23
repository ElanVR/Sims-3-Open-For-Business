$ErrorActionPreference = 'Stop'
$release = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.11.2'
$sourcePackage = Join-Path $release 'Elanvr_OpenForBusiness_TS3.package'
$gameData = 'D:\Sims 3 Saves\Los Sims 3'
$targetPackage = Join-Path $gameData 'Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$cacheFile = Join-Path $gameData 'scriptCache.package'
$backupRoot = 'D:\TS3_Modding_Backups'
function Assert-GameClosed {
    $live = @(Get-Process | Where-Object { $_.ProcessName -match '^TS3|Sims3' -and ($_.Threads.Count -gt 0 -or $_.MainWindowHandle -ne 0) })
    if ($live.Count -ne 0) { throw 'TS3 sigue activo; cierra el juego normalmente antes de sustituir el paquete.' }
}
Assert-GameClosed
if (!(Test-Path -LiteralPath $sourcePackage) -or !(Test-Path -LiteralPath $targetPackage)) { throw 'Falta el paquete candidato o la instalación anterior.' }
$manifestPath = Join-Path $release 'manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$verification = Get-Content -LiteralPath (Join-Path $release 'verificacion_paquete.json') -Raw | ConvertFrom-Json
$sourceHash = (Get-FileHash -LiteralPath $sourcePackage -Algorithm SHA256).Hash.ToLowerInvariant()
if ($manifest.version -ne '0.11.2' -or $sourceHash -ne $manifest.sha256 -or $sourceHash -ne $verification.package_sha256) { throw 'El paquete no coincide con la verificación final.' }
$oldHash = (Get-FileHash -LiteralPath $targetPackage -Algorithm SHA256).Hash.ToLowerInvariant()
if ($oldHash -ne '5093d3c4124da189bc49dfc74dddaec43a10fb533be6a1652bcdedba50f9756a' -or $oldHash -ne $verification.baseline_sha256 -or $verification.approved_resources_unchanged -ne 433 -or $verification.changed_checkout_graphs.Count -ne 0) { throw 'No coincide la versión anterior o la conservación de los 433 recursos.' }
$stamp = [DateTime]::UtcNow.AddHours(-6).ToString('yyyyMMdd_HHmmss')
$backupDirectory = [IO.Path]::GetFullPath((Join-Path $backupRoot ('OFB_0.11.1_a_0.11.2_' + $stamp)))
if (!$backupDirectory.StartsWith(([IO.Path]::GetFullPath($backupRoot) + '\'), [StringComparison]::OrdinalIgnoreCase)) { throw 'Ruta de copia inválida.' }
if (Test-Path -LiteralPath $backupDirectory) { throw 'La copia de esta instalación ya existe.' }
New-Item -ItemType Directory -Path $backupDirectory | Out-Null
$oldCopy = Join-Path $backupDirectory 'Elanvr_OpenForBusiness_TS3_0.11.1.package'
Copy-Item -LiteralPath $targetPackage -Destination $oldCopy
if ((Get-FileHash -LiteralPath $oldCopy -Algorithm SHA256).Hash.ToLowerInvariant() -ne $oldHash) { throw 'Falló la verificación de la copia anterior.' }
Assert-GameClosed
Copy-Item -LiteralPath $sourcePackage -Destination $targetPackage -Force
$installedHash = (Get-FileHash -LiteralPath $targetPackage -Algorithm SHA256).Hash.ToLowerInvariant()
if ($installedHash -ne $sourceHash) { throw 'La copia instalada no coincide con la candidata verificada.' }
$cacheMoved = $false
if (Test-Path -LiteralPath $cacheFile) { Move-Item -LiteralPath $cacheFile -Destination (Join-Path $backupDirectory 'scriptCache.package'); $cacheMoved = $true }
$receipt = [ordered]@{version='0.11.2';installed_at_guatemala=[DateTime]::UtcNow.AddHours(-6).ToString('yyyy-MM-dd HH:mm:ss');package=$targetPackage;sha256=$installedHash;previous_sha256=$oldHash;backup=$oldCopy;script_cache_archived=$cacheMoved;active_game=$false;in_game_tested=$false;runtime_pass=$false;diagnostic_command='ofbtest start 3'}
$receipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $release 'instalacion.json') -Encoding UTF8
$receipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $backupDirectory 'instalacion.json') -Encoding UTF8
$manifest.installed = $true
$manifest | Add-Member -NotePropertyName installation -NotePropertyValue $receipt -Force
$manifest | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
$receipt | ConvertTo-Json
