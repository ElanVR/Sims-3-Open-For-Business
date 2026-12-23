param([int]$TimeoutSeconds=1200)
$ErrorActionPreference='Stop'
$lab='D:\TS3_Modding_Diagnostics\automation_lab'
$release='D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.11.2'
$data='D:\Sims 3 Saves\Los Sims 3'
$exe='D:\The Sims 3 Ultimate Collection\The Sims 3\Game\Bin\TS3W.exe'
$driver=Get-Content -LiteralPath (Join-Path $lab 'driver_manifest.json') -Raw | ConvertFrom-Json
$manifest=Get-Content -LiteralPath (Join-Path $release 'manifest.json') -Raw | ConvertFrom-Json
$installed=Join-Path $data 'Mods\Packages\Elanvr_OpenForBusiness_TS3.package'
$temporaryPackage=Join-Path $data 'Mods\Packages\ZZ_Elanvr_OFB_Automation_TEST_ONLY.package'
$fixture=[IO.Path]::GetFullPath((Join-Path (Join-Path $data 'Saves') $driver.fixture))
$sourceSave=Join-Path $data 'Saves\Prueba de Mods.sims3'
$savesRoot=[IO.Path]::GetFullPath((Join-Path $data 'Saves'))+'\'
if (!$fixture.StartsWith($savesRoot,[StringComparison]::OrdinalIgnoreCase) -or $driver.fixture -notmatch '^Elanvr_OFB_Auto_[A-Za-z0-9_]+\.sims3$') {throw 'Ruta de partida de prueba inválida.'}
if (@(Get-Process | Where-Object {$_.ProcessName -match '^TS3|Sims3' -and ($_.Threads.Count -gt 0 -or $_.MainWindowHandle -ne 0)}).Count) {throw 'No se puede iniciar una prueba mientras otra sesión de TS3 siga activa.'}
if ((Get-FileHash -LiteralPath $installed).Hash.ToLowerInvariant() -ne $manifest.sha256 -or $driver.main_assembly_sha256 -ne $manifest.assembly_sha256) {throw 'El controlador no corresponde al script instalado.'}
if ((Get-FileHash -LiteralPath $driver.package).Hash.ToLowerInvariant() -ne $driver.sha256) {throw 'Controlador de prueba cambiado después de compilar.'}
if (Test-Path -LiteralPath $temporaryPackage) {throw 'Ya existe un controlador de prueba; se conserva para revisarlo.'}
if (Test-Path -LiteralPath $fixture) {throw 'Ya existe la copia de prueba; usa un nombre nuevo para repetirla.'}
$sourceHashes=@(Get-ChildItem -LiteralPath $sourceSave -File | ForEach-Object {[ordered]@{file=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}})
Copy-Item -LiteralPath $sourceSave -Destination $fixture -Recurse
foreach($entry in $sourceHashes) {if ((Get-FileHash -LiteralPath (Join-Path $fixture $entry.file)).Hash -ne $entry.sha256) {throw 'La copia de la partida no coincide con el original.'}}
Copy-Item -LiteralPath $driver.package -Destination $temporaryPackage
if (Test-Path -LiteralPath (Join-Path $data 'scriptCache.package')) {Move-Item -LiteralPath (Join-Path $data 'scriptCache.package') -Destination (Join-Path $lab ('scriptCache_before_run_'+[DateTime]::UtcNow.ToString('yyyyMMdd_HHmmss')+'.package'))}
$started=[DateTime]::UtcNow
$process=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -WindowStyle Hidden -PassThru
$receipt=[ordered]@{fixture=$fixture;source_save=$sourceSave;source_hashes=$sourceHashes;started_utc=$started.ToString('o');process_id=$process.Id;package_sha256=$manifest.sha256;driver_sha256=$driver.sha256;result='RUNNING';normal_exit=$false;forced_termination=$false}
$receipt | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $lab 'run.json') -Encoding UTF8
Write-Output ('Started isolated TS3 integration run; PID='+$process.Id+'; fixture='+$driver.fixture)
$deadline=$started.AddSeconds([Math]::Max(60,$TimeoutSeconds));$resultSeen=$null
while([DateTime]::UtcNow -lt $deadline) {
    $process.Refresh()
    $logs=Get-ChildItem -LiteralPath $data -Filter 'ScriptError_*.xml' | Where-Object {$_.LastWriteTimeUtc -ge $started} | Sort-Object LastWriteTimeUtc -Descending
    foreach($log in $logs) {
        $text=Get-Content -LiteralPath $log.FullName -Raw
        if ($text -match '<OFB_Automation\b' -and $text.Contains('fixture="'+$driver.fixture+'"')) {
            if (!$resultSeen) {$resultSeen=[DateTime]::UtcNow;if($text -match '<OFB_Automation\b[^>]*\bresult="([^"]+)"'){$receipt.runtime_result=$Matches[1]};Copy-Item -LiteralPath $log.FullName -Destination $lab;Write-Output ('Runtime report: '+$log.Name)}
        }
    }
    if ($process.HasExited) {break}
    if ($resultSeen -and ([DateTime]::UtcNow-$resultSeen).TotalSeconds -gt 90) {break}
    Start-Sleep -Seconds 3
}
$process.Refresh();$receipt.normal_exit=$process.HasExited -and $process.ExitCode -eq 0
if($process.HasExited){$receipt.exit_code=$process.ExitCode}
if (!$process.HasExited) {
    # Terminate only this runner's disposable session after timeout/report.
    # Never target another TS3 process or save changes to the user's fixture.
    $receipt.forced_termination=$true
    Stop-Process -Id $process.Id
    Write-Output 'Owned test session terminated after deadline. Shutdown is unverified unless a native quit was requested in the runtime report.'
}
$receipt.result=if($resultSeen){'RUNTIME_REPORT_AVAILABLE'}else{'NO_RUNTIME_REPORT'}
$receipt.finished_utc=[DateTime]::UtcNow.ToString('o')
foreach($entry in $sourceHashes) {if((Get-FileHash -LiteralPath (Join-Path $sourceSave $entry.file)).Hash -ne $entry.sha256){throw 'La partida original cambió durante la prueba.'}}
$archive=[IO.Path]::GetFullPath((Join-Path $lab ('driver_retired_'+[DateTime]::UtcNow.ToString('yyyyMMdd_HHmmss')+'.package')))
if (!$archive.StartsWith(([IO.Path]::GetFullPath($lab)+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'Ruta de archivo inválida.'}
Move-Item -LiteralPath $temporaryPackage -Destination $archive
$receipt | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $lab 'run.json') -Encoding UTF8
$receipt | ConvertTo-Json -Depth 10
