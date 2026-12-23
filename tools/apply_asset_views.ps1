param([string]$PlanName='asset_views_pending.json')
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
if ([IO.Path]::GetFileName($PlanName) -ne $PlanName) { throw 'Plan must be a file within .project' }
$taskPlan=Get-Content -LiteralPath (Join-Path $taskRoot ('.project/'+$PlanName)) -Raw | ConvertFrom-Json
$taskStore=[IO.Path]::GetFullPath($taskPlan.external_store)
function ApprovedPath([string]$path) {
 $absolute=[IO.Path]::GetFullPath($path)
 if (-not $absolute.StartsWith($taskRoot+'\',[StringComparison]::OrdinalIgnoreCase) -and -not $absolute.StartsWith($taskStore+'\',[StringComparison]::OrdinalIgnoreCase)) { throw ('New link outside intended project/store: '+$absolute) }
 return $absolute
}
foreach ($entry in $taskPlan.junctions) {
 $path=ApprovedPath (Join-Path $taskRoot $entry.path);$target=[IO.Path]::GetFullPath($entry.target)
 if (-not (Test-Path -LiteralPath $target -PathType Container)) { throw ('Missing target: '+$target) }
 if (Test-Path -LiteralPath $path) { throw ('View directory already exists: '+$path) }
 New-Item -ItemType Directory -Path (Split-Path -Parent $path) -Force | Out-Null
 New-Item -ItemType Junction -Path $path -Target $target | Out-Null
}
foreach ($entry in $taskPlan.files) {
 $path=ApprovedPath $entry.path;$target=[IO.Path]::GetFullPath($entry.target)
 if ([IO.Path]::GetPathRoot($path) -ne [IO.Path]::GetPathRoot($target)) { throw 'Hard link must stay on the same volume' }
 if (-not (Test-Path -LiteralPath $target -PathType Leaf) -or (Test-Path -LiteralPath $path)) { throw ('Unexpected link state: '+$path) }
 New-Item -ItemType Directory -Path (Split-Path -Parent $path) -Force | Out-Null
 New-Item -ItemType HardLink -Path $path -Target $target | Out-Null
}
Write-Output ('Asset views linked: '+$taskPlan.files.Count)
