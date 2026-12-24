param(
    [string]$FmodCli = 'D:\FMOD SoundSystem\FMOD Studio 2.03.14\fmodstudiocl.exe'
)
$ErrorActionPreference = 'Stop'
$projectPath = Join-Path $PSScriptRoot 'Nagato.fspro'
& $FmodCli -build -banks Nagato -platforms Desktop -export-guids -log-dir (Join-Path $PSScriptRoot 'Logs') $projectPath
if ($LASTEXITCODE -ne 0) { throw "FMOD build failed: $LASTEXITCODE" }
$resourceDirectory = Join-Path (Split-Path $PSScriptRoot -Parent) 'NagatoSpire2\sfx'
$mappings = @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Build\GUIDs.txt') |
    Where-Object { $_ -match '\} (bank:/Nagato|event:/sfx/nagato/[^\s]+|event:/music/nagato_mirror_sea)$' })
if ($mappings.Count -ne 14 -or !($mappings -match ' event:/music/nagato_mirror_sea$') -or !($mappings -match ' event:/sfx/nagato/meta_death$')) {
    throw 'Expected one Nagato bank, twelve voice events and the Mirror Sea music event.'
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build\desktop\Nagato.bank') -Destination (Join-Path $resourceDirectory 'Nagato.bank') -Force
[System.IO.File]::WriteAllLines((Join-Path $resourceDirectory 'Nagato.guids.txt'), $mappings, [System.Text.UTF8Encoding]::new($false))
Write-Output 'Published Nagato.bank and Nagato-only GUID mappings. Master banks remain authoring-only.'
