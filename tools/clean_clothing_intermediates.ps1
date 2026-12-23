$ErrorActionPreference = 'Stop'
$taskBase = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$clothingOutput = [System.IO.Path]::GetFullPath((Join-Path $taskBase 'local_ts3_clothing_objects'))
$clothingManifest = Get-Content -LiteralPath (Join-Path $clothingOutput 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$clothingTargets = @()
foreach ($clothingObject in $clothingManifest.objects) {
    if ($clothingObject.label -notmatch '^[A-Za-z0-9]+$') { throw 'Unexpected generated clothing label' }
    foreach ($clothingEnding in @('.json', '.skin.json', '.slots.json')) {
        $clothingTarget = [System.IO.Path]::GetFullPath((Join-Path $clothingOutput ($clothingObject.label + $clothingEnding)))
        if (-not $clothingTarget.StartsWith($clothingOutput + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) { throw 'Intermediate escaped clothing output directory' }
        $clothingTargets += $clothingTarget
    }
}
$clothingTargets += @(
    (Join-Path $taskBase 'tools\ClothingResourceTypes.cs'),
    (Join-Path $taskBase 'build\object_tools\ClothingResourceTypes.exe')
)
$clothingFreed = 0L
foreach ($clothingTarget in $clothingTargets) {
    if (-not $clothingTarget.StartsWith($taskBase + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) { throw 'Cleanup escaped workspace' }
    if (Test-Path -LiteralPath $clothingTarget -PathType Leaf) {
        $clothingFreed += (Get-Item -LiteralPath $clothingTarget).Length
        Remove-Item -LiteralPath $clothingTarget
    }
}
# Keep all packaged resources, PNG atlas sources, rig scenes, morph mappings,
# manifests, provenance, audit reports and the pinned reusable DDS encoder.
Write-Output (ConvertTo-Json @{removed_intermediate_bytes = $clothingFreed; packaged_resources_preserved = $clothingManifest.resources.Count} -Compress)
