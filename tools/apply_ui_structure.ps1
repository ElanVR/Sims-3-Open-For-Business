$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$taskPlan=Get-Content -LiteralPath (Join-Path $taskRoot '.project/ui_asset_plan.json') -Raw | ConvertFrom-Json
if ([IO.Path]::GetFullPath($taskPlan.project) -ne $taskRoot) { throw 'Wrong project' }
function CheckedUIPath([string]$path) {
 $absolute=[IO.Path]::GetFullPath($path)
 if (-not $absolute.StartsWith($taskRoot+'\ui\',[StringComparison]::OrdinalIgnoreCase)) { throw ('Outside UI tree: '+$absolute) }
 return $absolute
}
function SameFile([string]$a,[string]$b) {
 # NTFS file IDs prove the paths are hardlinks, rather than equal-content copies.
 $first=(& fsutil file queryfileid $a);if($LASTEXITCODE -ne 0){throw ('Cannot inspect '+$a)}
 $second=(& fsutil file queryfileid $b);if($LASTEXITCODE -ne 0){throw ('Cannot inspect '+$b)}
 if ($first -ne $second) { throw ('Different NTFS file IDs: '+$a+' / '+$b) }
}
foreach ($entry in $taskPlan.files) {
 $path=CheckedUIPath $entry.path
 if (-not(Test-Path -LiteralPath $entry.target -PathType Leaf)) { throw ('Missing source: '+$entry.target) }
 if (Test-Path -LiteralPath $path) { SameFile $path $entry.target;continue }
 if ([IO.Path]::GetPathRoot($path) -ne [IO.Path]::GetPathRoot($entry.target)) { throw 'Cross-volume hardlink' }
 New-Item -ItemType Directory -Path (Split-Path -Parent $path) -Force | Out-Null
 New-Item -ItemType HardLink -Path $path -Target $entry.target | Out-Null
}
foreach ($entry in $taskPlan.junctions) {
 $path=CheckedUIPath (Join-Path $taskRoot $entry.path)
 if (Test-Path -LiteralPath $path) { throw ('Unexpected directory: '+$path) }
 New-Item -ItemType Junction -Path $path -Target $entry.target | Out-Null
}
# All new paths exist before removing superseded views. Sources in resources/
# and the assets/ compatibility hardlinks remain in place.
foreach ($entry in $taskPlan.remove_files) {
 $path=CheckedUIPath $entry.path
 SameFile $path $entry.target
 Remove-Item -LiteralPath $path
}
foreach ($entry in $taskPlan.remove_junctions) {
 $path=CheckedUIPath (Join-Path $taskRoot $entry.path)
 $item=Get-Item -LiteralPath $path -Force
 if ($item.LinkType -ne 'Junction' -or [IO.Path]::GetFullPath($item.Target) -ne [IO.Path]::GetFullPath($entry.target)) { throw 'Unexpected junction target' }
 # Directory.Delete without recursion removes ONLY the checked junction.
 [IO.Directory]::Delete($path)
 if (-not(Test-Path -LiteralPath $entry.target -PathType Container)) { throw 'Original UI extraction must remain available' }
}
Write-Output ('UI organized: '+$taskPlan.files.Count+' asset paths; '+$taskPlan.remove_files.Count+' obsolete view links removed.')
