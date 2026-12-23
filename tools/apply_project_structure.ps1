$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$taskPlan=Get-Content -LiteralPath (Join-Path $taskRoot '.project/structure.json') -Raw | ConvertFrom-Json
if ($taskPlan.project.Replace('/','\').TrimEnd('\') -ne $taskRoot.TrimEnd('\')) { throw 'Plan belongs to another workspace' }
function LocalPath([string]$path) {
 $absolute=[IO.Path]::GetFullPath((Join-Path $taskRoot $path))
 if (-not $absolute.StartsWith($taskRoot+'\',[StringComparison]::OrdinalIgnoreCase)) { throw ('Path outside intended workspace: '+$absolute) }
 return $absolute
}
$taskLog=Join-Path $taskRoot '.project/applied.jsonl'
foreach ($entry in @($taskPlan.directories)) {
 $source=LocalPath $entry.old; $destination=LocalPath $entry.new
 if (Test-Path -LiteralPath $destination) { throw ('Destination exists: '+$destination) }
 if (-not (Test-Path -LiteralPath $source)) { throw ('Source missing: '+$source) }
 $resolved=[IO.Path]::GetFullPath((Resolve-Path -LiteralPath $source).Path)
 # External roots are pre-existing junctions, never moved or deleted here.
 if ($entry.existing_junction) {
  $target=[IO.Path]::GetFullPath($entry.resolved)
  $sourceLink=Get-Item -LiteralPath $source -Force
  if ($sourceLink.LinkType -ne 'Junction' -or [IO.Path]::GetFullPath([string]$sourceLink.Target) -ne $target) { throw 'External junction target differs from the inspected plan' }
  New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
  New-Item -ItemType Junction -Path $destination -Target $target | Out-Null
 } else {
  if (-not $resolved.StartsWith($taskRoot+'\',[StringComparison]::OrdinalIgnoreCase)) { throw ('Move source resolves outside workspace: '+$resolved) }
  New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
  Move-Item -LiteralPath $source -Destination $destination
  try { New-Item -ItemType Junction -Path $source -Target $destination | Out-Null }
  catch { Move-Item -LiteralPath $destination -Destination $source; throw }
 }
 $entry | ConvertTo-Json -Compress | Add-Content -LiteralPath $taskLog -Encoding utf8
}
foreach ($entry in @($taskPlan.sources)+@($taskPlan.ui_sources)) {
 $source=LocalPath $entry.old; $destination=LocalPath $entry.new
 if (-not (Test-Path -LiteralPath $source) -or (Test-Path -LiteralPath $destination)) { throw ('Unexpected file state: '+$source) }
 if ([IO.Path]::GetPathRoot($source) -ne [IO.Path]::GetPathRoot($destination)) { throw 'Source moves must remain on the same volume' }
 New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
 Move-Item -LiteralPath $source -Destination $destination
 try { New-Item -ItemType HardLink -Path $source -Target $destination | Out-Null }
 catch { Move-Item -LiteralPath $destination -Destination $source; throw }
 $entry | ConvertTo-Json -Compress | Add-Content -LiteralPath $taskLog -Encoding utf8
}
Write-Output 'Directory moves and same-file compatibility links completed.'
