$ErrorActionPreference = 'Stop'
$workspace = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$release = 'D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.11.0'
$sourcePackage = Join-Path $release 'Elanvr_OpenForBusiness_TS3.package'
$gameData = 'D:\Sims 3 Saves\Los Sims 3'
$targetPackage = Join-Path $gameData 'Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$cacheFile = Join-Path $gameData 'scriptCache.package'
$backupRoot = 'D:\TS3_Modding_Backups'
$live = @(Get-Process | Where-Object { $_.ProcessName -match '^TS3|Sims3' -and ($_.Threads.Count -gt 0 -or $_.MainWindowHandle -ne 0) })
if ($live.Count -ne 0) { throw 'TS3 sigue activo; no se puede cambiar el paquete cargado.' }
if (!(Test-Path -LiteralPath $sourcePackage) -or !(Test-Path -LiteralPath $targetPackage)) { throw 'Falta el paquete de origen o la instalaciÃ³n anterior.' }
$manifestPath = Join-Path $release 'manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$verification = Get-Content -LiteralPath (Join-Path $release 'verificacion_paquete.json') -Raw | ConvertFrom-Json
$sourceHash = (Get-FileHash -LiteralPath $sourcePackage -Algorithm SHA256).Hash.ToLowerInvariant()
if ($manifest.version -ne '0.11.0' -or $sourceHash -ne $manifest.sha256 -or $sourceHash -ne $verification.package_sha256) { throw 'El paquete no coincide con su verificaciÃ³n.' }
$stamp = [DateTime]::UtcNow.AddHours(-6).ToString('yyyyMMdd_HHmmss')
$backupDirectory = [IO.Path]::GetFullPath((Join-Path $backupRoot ('OFB_0.10.6_a_0.11.0_' + $stamp)))
if (!$backupDirectory.StartsWith(([IO.Path]::GetFullPath($backupRoot) + '\'), [StringComparison]::OrdinalIgnoreCase)) { throw 'Ruta de copia invÃ¡lida.' }
if (Test-Path -LiteralPath $backupDirectory) { throw 'La copia de esta instalaciÃ³n ya existe.' }
New-Item -ItemType Directory -Path $backupDirectory | Out-Null
$oldHash = (Get-FileHash -LiteralPath $targetPackage -Algorithm SHA256).Hash.ToLowerInvariant()
if ($oldHash -ne $verification.baseline_sha256 -or $verification.approved_resources_unchanged -ne 429 -or $verification.changed_checkout_graphs.Count -ne 4) { throw 'La instalación anterior no coincide con los assets verificados.' }
$oldCopy = Join-Path $backupDirectory 'Elanvr_OpenForBusiness_TS3_0.10.6.package'
Copy-Item -LiteralPath $targetPackage -Destination $oldCopy
if ((Get-FileHash -LiteralPath $oldCopy -Algorithm SHA256).Hash.ToLowerInvariant() -ne $oldHash) { throw 'No se pudo verificar la copia anterior.' }
Copy-Item -LiteralPath $sourcePackage -Destination $targetPackage -Force
$installedHash = (Get-FileHash -LiteralPath $targetPackage -Algorithm SHA256).Hash.ToLowerInvariant()
if ($installedHash -ne $sourceHash) { throw 'La copia instalada no coincide con el paquete verificado.' }
$cacheMoved = $false
if (Test-Path -LiteralPath $cacheFile) { Move-Item -LiteralPath $cacheFile -Destination (Join-Path $backupDirectory 'scriptCache.package'); $cacheMoved = $true }
$receipt = [ordered]@{version='0.11.0';installed_at_guatemala=[DateTime]::UtcNow.AddHours(-6).ToString('yyyy-MM-dd HH:mm:ss');package=$targetPackage;sha256=$installedHash;previous_sha256=$oldHash;backup=$oldCopy;script_cache_archived=$cacheMoved;active_game=$false;in_game_tested=$false}
$receipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $release 'instalacion.json') -Encoding UTF8
$receipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $backupDirectory 'instalacion.json') -Encoding UTF8
$manifest.installed = $true
$manifest | Add-Member -NotePropertyName installation -NotePropertyValue $receipt -Force
$manifest | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
$receipt | ConvertTo-Json
