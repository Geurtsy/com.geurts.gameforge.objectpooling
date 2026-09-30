param(
    [Parameter(Mandatory=$true)][string]$LicensedProject,
    [Parameter(Mandatory=$true)][string]$Destination,
    [Parameter(Mandatory=$true)][string]$GodSource,
    [Parameter(Mandatory=$true)][string]$PoolingSource,
    [Parameter(Mandatory=$true)][string]$SceneLoadingSource
)
$ErrorActionPreference = 'Stop'
# Creates a NEW isolated fixture; never modifies the licensed source project or an existing destination.
$poolSource = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$fixture = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $fixture) { throw 'Choose a new, nonexistent destination directory.' }
if (-not (Test-Path -LiteralPath $LicensedProject -PathType Container)) { throw 'The licensed template project is missing.' }
foreach ($source in @($GodSource,$PoolingSource,$SceneLoadingSource)) {
    if ($source -notmatch '^https://github\.com/[^/]+/[^/#]+\.git(?:\?path=/[^#]+)?#[0-9a-fA-F]{40}$') {
        throw 'Validation requires immutable HTTPS Git commit sources. Local folders and moving branches are unsupported.'
    }
}
$manifest = Get-Content -LiteralPath (Join-Path $LicensedProject 'Packages/manifest.json') -Raw | ConvertFrom-Json
foreach ($property in @($manifest.dependencies.PSObject.Properties)) { if ($property.Name.StartsWith('com.geurts.')) { $manifest.dependencies.PSObject.Properties.Remove($property.Name) } }
$manifest.dependencies | Add-Member -NotePropertyName 'com.geurts.gameforge.god' -NotePropertyValue $GodSource
$manifest.dependencies | Add-Member -NotePropertyName 'com.geurts.gameforge.objectpooling' -NotePropertyValue $PoolingSource
$manifest.dependencies | Add-Member -NotePropertyName 'com.geurts.gameforge.sceneloading' -NotePropertyValue $SceneLoadingSource
$manifest | Add-Member -NotePropertyName testables -NotePropertyValue @('com.geurts.gameforge.objectpooling','com.geurts.gameforge.sceneloading') -Force
foreach ($dir in @('Assets','Packages','ProjectSettings','Assets/_Project/Testing/ObjectPooling/Editor/Tests','Assets/_Project/Testing/ObjectPooling/Samples')) { New-Item -ItemType Directory -Path (Join-Path $fixture $dir) -Force | Out-Null }
Copy-Item -LiteralPath (Join-Path $LicensedProject 'Assets/Plugins') -Destination (Join-Path $fixture 'Assets/Plugins') -Recurse
Copy-Item -LiteralPath (Join-Path $LicensedProject 'ProjectSettings/ProjectVersion.txt') -Destination (Join-Path $fixture 'ProjectSettings/ProjectVersion.txt')
$manifest | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath (Join-Path $fixture 'Packages/manifest.json')
Set-Content -LiteralPath (Join-Path $fixture 'OBJECT_POOLING_VALIDATION_ONLY.txt') -Value 'Isolated Object Pooling validation. Contains locally licensed plugins; do not publish this project.'
$target = Join-Path $fixture 'Assets/_Project/Testing/ObjectPooling'
foreach ($name in @('ObjectPoolingPlayerProbe.cs','PoolProbeLifecycle.cs','ObjectPooling.Validation.Runtime.asmdef')) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $target }
foreach ($name in @('ObjectPoolingValidationSetup.cs','ObjectPoolingVisual.cs','ObjectPooling.Validation.Editor.asmdef')) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $target 'Editor') }
foreach ($name in @('ObjectPoolingPlayValidation.cs','ObjectPooling.Validation.Editor.Tests.asmdef')) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $target 'Editor/Tests') }
Get-ChildItem -LiteralPath (Join-Path $poolSource 'Samples~/Basic Pooling') -Filter '*.cs' | Copy-Item -Destination (Join-Path $target 'Samples')
Write-Output "Created isolated fixture: $fixture"
Write-Output 'Run ObjectPoolingValidationSetup.Setup once using Unity 6000.3.24f1. Keep the fixture and licensed plugins out of public source control.'
