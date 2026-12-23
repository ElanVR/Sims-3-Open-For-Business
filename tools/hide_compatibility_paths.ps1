$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$taskPlan=Get-Content -LiteralPath (Join-Path $taskRoot '.project/structure.json') -Raw | ConvertFrom-Json
function LocalPath([string]$relative) {
 $full=[IO.Path]::GetFullPath((Join-Path $taskRoot $relative))
 if (-not $full.StartsWith($taskRoot+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Visibility path outside workspace' }
 return $full
}
# Prove this filesystem changes the junction entry, never its target.
$taskProbe=LocalPath 'infrastructure/organization/link_attribute_probe'
$taskProbeTarget=Join-Path $taskProbe 'target'
$taskProbeAlias=Join-Path $taskProbe 'alias'
New-Item -ItemType Directory -Path $taskProbeTarget -Force | Out-Null
if (-not (Test-Path -LiteralPath $taskProbeAlias)) { New-Item -ItemType Junction -Path $taskProbeAlias -Target $taskProbeTarget | Out-Null }
$taskOriginal=[IO.File]::GetAttributes($taskProbeTarget)
[IO.File]::SetAttributes($taskProbeAlias,([IO.File]::GetAttributes($taskProbeAlias) -bor [IO.FileAttributes]::Hidden))
if ([IO.File]::GetAttributes($taskProbeTarget) -ne $taskOriginal) { [IO.File]::SetAttributes($taskProbeTarget,$taskOriginal); throw 'Filesystem does not isolate junction attributes; compatibility paths left visible' }
$taskRecords=@()
foreach ($entry in $taskPlan.directories) {
 $path=LocalPath $entry.old
 $target=if($entry.existing_junction){[IO.Path]::GetFullPath($entry.resolved)}else{LocalPath $entry.new}
 $original=[IO.File]::GetAttributes($path);$physical=[IO.File]::GetAttributes($target)
 if ((Get-Item -LiteralPath $path -Force).LinkType -ne 'Junction') { throw 'Expected an inspected compatibility junction' }
 [IO.File]::SetAttributes($path,($original -bor [IO.FileAttributes]::Hidden))
 if ([IO.File]::GetAttributes($target) -ne $physical) { [IO.File]::SetAttributes($path,$original);[IO.File]::SetAttributes($target,$physical);throw 'Target attributes changed; visibility action reverted' }
 $taskRecords+=@{path=$entry.old;before=[int]$original;target_attributes_preserved=$true}
}
foreach ($name in @('src','assets')) {
 $path=LocalPath $name;$original=[IO.File]::GetAttributes($path)
 [IO.File]::SetAttributes($path,($original -bor [IO.FileAttributes]::Hidden))
 $taskRecords+=@{path=$name;before=[int]$original;target_attributes_preserved=$true}
}
$taskRecords | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRoot '.project/compatibility_visibility.json') -Encoding utf8
Write-Output ('Compatibility aliases hidden without changing target attributes: '+$taskRecords.Count)
