$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..')).Path
$releaseRoot = Join-Path $projectRoot 'outputs\Abren_Negocios_TS3_0.8.0'
$sourceFile = Join-Path $releaseRoot 'Elanvr_OpenForBusiness_TS3.package'
$manifest = Get-Content -LiteralPath (Join-Path $releaseRoot 'manifest.json') -Raw | ConvertFrom-Json
$sourceHash = (Get-FileHash -LiteralPath $sourceFile -Algorithm SHA256).Hash
if ($manifest.version -ne '0.8.0' -or $sourceHash -ne $manifest.sha256) { throw 'Release version/hash mismatch.' }
foreach ($reportName in @('verificacion_paquete.json','verificacion_carteles.json','verificacion_abierto_cerrado.json')) {
    $report = Get-Content -LiteralPath (Join-Path $releaseRoot $reportName) -Raw | ConvertFrom-Json
    if ($report.result -ne 'passed' -or $report.package_sha256 -ne $sourceHash) { throw ('Verification missing for current package: ' + $reportName) }
}
$activeGame = @(Get-Process TS3,TS3W -ErrorAction SilentlyContinue | Where-Object { $_.Threads.Count -gt 0 -or $_.MainWindowHandle -ne 0 })
if ($activeGame.Count -gt 0) { throw 'TS3 is still running. Close it normally before installing.' }
$userRoot = (Resolve-Path -LiteralPath 'D:\Sims 3 Saves\Los Sims 3').Path
$targetFile = Join-Path $userRoot 'Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
if (-not (Test-Path -LiteralPath $targetFile)) { throw 'Expected installed package not found.' }
$backupRoot = (Resolve-Path -LiteralPath 'D:\Sims 3 Saves\Elanvr_Mod_Backups').Path
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$backupDir = [IO.Path]::GetFullPath((Join-Path $backupRoot ('Instalacion_OFB_0.8.0_' + $stamp)))
if (-not $backupDir.StartsWith($backupRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Backup outside named backup root.' }
New-Item -ItemType Directory -Path $backupDir | Out-Null
$previousHash = (Get-FileHash -LiteralPath $targetFile -Algorithm SHA256).Hash
$backupFile = Join-Path $backupDir 'Elanvr_OpenForBusiness_TS3_anterior.package'
Copy-Item -LiteralPath $targetFile -Destination $backupFile
if ((Get-FileHash -LiteralPath $backupFile -Algorithm SHA256).Hash -ne $previousHash) { throw 'Previous package backup mismatch.' }
$caches = @()
foreach ($cacheName in @('scriptCache.package', 'compositorCache.package')) {
    $cacheFile = [IO.Path]::GetFullPath((Join-Path $userRoot $cacheName))
    $cacheBackup = [IO.Path]::GetFullPath((Join-Path $backupDir $cacheName))
    if (-not $cacheFile.StartsWith($userRoot + '\', [StringComparison]::OrdinalIgnoreCase) -or -not $cacheBackup.StartsWith($backupDir + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Cache move outside allowed roots.' }
    if (Test-Path -LiteralPath $cacheFile) {
        $cacheHash = (Get-FileHash -LiteralPath $cacheFile -Algorithm SHA256).Hash
        Move-Item -LiteralPath $cacheFile -Destination $cacheBackup
        if ((Get-FileHash -LiteralPath $cacheBackup -Algorithm SHA256).Hash -ne $cacheHash) { throw 'Cache backup mismatch.' }
        $caches += @{ Original = $cacheFile; Backup = $cacheBackup; SHA256 = $cacheHash }
    }
}
Copy-Item -LiteralPath $sourceFile -Destination $targetFile -Force
if ((Get-FileHash -LiteralPath $targetFile -Algorithm SHA256).Hash -ne $sourceHash) { throw 'Installed package hash mismatch.' }
$receiptDir = Join-Path $projectRoot ('outputs\Instalacion_OFB_0.8.0_' + $stamp)
New-Item -ItemType Directory -Path $receiptDir | Out-Null
$receipt = @{ installed = $true; version = '0.8.0'; installed_at = (Get-Date).ToString('o'); source = $sourceFile; target = $targetFile; sha256 = $sourceHash; previous_sha256 = $previousHash; backup_package = $backupFile; backed_up_caches = $caches; game_threads_active = 0; in_game_tested = $false }
$receipt | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $receiptDir 'instalacion.json') -Encoding UTF8
$receipt | ConvertTo-Json -Depth 5
