$ErrorActionPreference = 'Stop'
$taskGameData = 'D:\Sims 3 Saves\Los Sims 3'
$taskArchiveRoot = 'D:\TS3_Modding_Diagnostics\manual_0_11_7'
$taskStamp = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
$taskFolder = Join-Path $taskArchiveRoot $taskStamp
New-Item -ItemType Directory -Path $taskFolder -Force | Out-Null
$taskFiles = @(Get-ChildItem -LiteralPath $taskGameData -Filter 'ScriptError_*.xml' -File | Where-Object { $_.LastWriteTime -ge (Get-Date).AddHours(-4) } | Sort-Object LastWriteTime -Descending)
$taskCopied = 0
$taskTotalBytes = 0
$taskSkipped = @()
foreach ($taskFile in $taskFiles) {
    if ($taskCopied -ge 300) { break }
    if ($taskFile.Length -gt 4MB -or $taskTotalBytes + $taskFile.Length -gt 16MB) { $taskSkipped += $taskFile.Name; continue }
    try {
        $taskText = [IO.File]::ReadAllText($taskFile.FullName)
        if ($taskText -notmatch 'OpenForBusiness') { continue }
        Copy-Item -LiteralPath $taskFile.FullName -Destination (Join-Path $taskFolder $taskFile.Name)
        $taskCopied++
        $taskTotalBytes += $taskFile.Length
    } catch { $taskSkipped += $taskFile.Name }
}
$taskCrashFiles = @(Get-ChildItem -LiteralPath $taskGameData -Filter 'xcpt *' -File | Where-Object { $_.LastWriteTime -ge (Get-Date).AddHours(-4) -and $_.Extension -in '.txt','.mdmp' } | Sort-Object LastWriteTime -Descending | Select-Object -First 4)
$taskCrashCopied = 0
foreach ($taskFile in $taskCrashFiles) {
    if ($taskFile.Length -gt 4MB -or $taskTotalBytes + $taskFile.Length -gt 16MB) { $taskSkipped += $taskFile.Name; continue }
    try {
        Copy-Item -LiteralPath $taskFile.FullName -Destination (Join-Path $taskFolder $taskFile.Name)
        $taskCrashCopied++
        $taskTotalBytes += $taskFile.Length
    } catch { $taskSkipped += $taskFile.Name }
}
$taskSummary = [ordered]@{ candidate='0.11.7'; collected_at=(Get-Date).ToString('s'); copied=$taskCopied; crash_files=$taskCrashCopied; bytes=$taskTotalBytes; skipped=$taskSkipped; source=$taskGameData; game_controlled=$false; saves_modified=$false }
$taskSummary | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $taskFolder 'recopilacion.json') -Encoding UTF8
$taskZip = $taskFolder + '.zip'
Compress-Archive -LiteralPath $taskFolder -DestinationPath $taskZip
Write-Host ('Informes copiados: ' + $taskCopied)
Write-Host ('Archivos de crash copiados: ' + $taskCrashCopied)
Write-Host ('Adjunta este ZIP: ' + $taskZip)
if ($taskCopied -eq 0 -and $taskCrashCopied -eq 0) { Write-Host 'No hubo informes ni crashes recientes. Si TS3 sigue abierto, ejecuta ofbtest dump y vuelve a abrir esta herramienta.' }
