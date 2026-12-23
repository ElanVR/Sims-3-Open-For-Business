$ErrorActionPreference='Stop'
$taskRoot='D:\TS3_Modding_Build\OFB\storage_cleanup_20261105'
$taskPlan=Get-Content -LiteralPath "$taskRoot/package_dedup_plan.json" -Raw | ConvertFrom-Json
$taskAllowed=@('D:\TS3_Modding_Build\OFB\','D:\TS3_Modding_Releases\','D:\TS3_Modding_Backups\','D:\TS3_Modding_Archives_20261008\')
function Test-TaskPath([string]$path){
 $full=[IO.Path]::GetFullPath($path)
 if(!($taskAllowed | Where-Object {$full.StartsWith($_,[StringComparison]::OrdinalIgnoreCase)}) -or $full.Contains('\pet_buy_ui_0_32_3\') -or [IO.Path]::GetExtension($full) -ne '.package'){throw "Outside reviewed archive scope: $full"}
 if((Get-Item -LiteralPath $full).LinkType){throw 'Unexpected link'}
 return $full
}
$taskBeforeC=(Get-PSDrive C).Free;$taskBeforeD=(Get-PSDrive D).Free;$taskRows=@();$taskSaved=0
function Test-VerifiedSnapshot($record){
 $info=Get-Item -LiteralPath $record.path
 $ns=([decimal]$info.LastWriteTimeUtc.Ticks-621355968000000000)*100
 if($info.Length -ne $record.bytes -or $ns -ne [decimal]$record.mtime_ns){throw "Snapshot changed since full SHA256 verification: $($record.path)"}
}
foreach($taskGroup in $taskPlan.groups){
 $taskMaster=Test-TaskPath $taskGroup[0].path;$taskHash=$taskGroup[0].sha256
 Test-VerifiedSnapshot $taskGroup[0]
 (Get-Item -LiteralPath $taskMaster).IsReadOnly=$true
 foreach($taskDuplicate in $taskGroup | Select-Object -Skip 1){
  $taskPath=Test-TaskPath $taskDuplicate.path;$taskBackup=$taskPath+'.dedup-retained'
  if(Test-Path -LiteralPath $taskBackup){throw 'Retained file exists'}
  Test-VerifiedSnapshot $taskDuplicate
  (Get-Item -LiteralPath $taskPath).IsReadOnly=$true
  Move-Item -LiteralPath $taskPath -Destination $taskBackup -ErrorAction Stop
  try{New-Item -ItemType HardLink -Path $taskPath -Target $taskMaster -ErrorAction Stop | Out-Null;if((Get-Item -LiteralPath $taskPath).Length -ne $taskDuplicate.bytes){throw 'Hardlink verification failed'}}catch{if(Test-Path -LiteralPath $taskPath){Remove-Item -LiteralPath $taskPath -Force};Move-Item -LiteralPath $taskBackup -Destination $taskPath;throw}
  # Only this verified duplicate leaf is removed; all original paths remain.
  Remove-Item -LiteralPath $taskBackup -Force -ErrorAction Stop
  $taskRows+=@{path=$taskPath;canonical=$taskMaster;sha256=$taskHash;bytes=$taskDuplicate.bytes};$taskSaved+=$taskDuplicate.bytes
  @{rows=$taskRows;logical_duplicate_bytes=$taskSaved;before_C=$taskBeforeC;before_D=$taskBeforeD} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath "$taskRoot/package_dedup_progress.json" -Encoding utf8
 }
 Write-Output "Consolidated $($taskRows.Count) duplicate snapshots"
}
@{rows=$taskRows;logical_duplicate_bytes=$taskSaved;before_C=$taskBeforeC;before_D=$taskBeforeD;after_C=(Get-PSDrive C).Free;after_D=(Get-PSDrive D).Free;preserved_paths=$true;archives_read_only=$true} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath "$taskRoot/package_dedup_result.json" -Encoding utf8
Write-Output "Consolidated $($taskRows.Count) snapshots; $([math]::Round($taskSaved/1GB,2)) GiB of duplicate content removed."
