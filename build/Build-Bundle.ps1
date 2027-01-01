$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$id = 'NagatoSpire2'
$manifestPath = Join-Path $root 'mod_manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.id -cne $id -or $manifest.min_game_version -ne '0.111.0' -or !$manifest.has_dll -or !$manifest.has_pck -or
    ($manifest.extra_dlls -join ',') -cne "$id.Modern.dll" -or ($manifest.extra_pcks -join ',') -cne "$id.115.pck") {
    throw "Invalid dual-version manifest at $manifestPath."
}

$version = [version]$manifest.version.TrimStart('v', 'V')
$expected = [version]::new($version.Major, $version.Minor, $version.Build, [Math]::Max(0, $version.Revision))
$config = $env:NAGATO_CONFIGURATION
if ($config -notmatch '^[A-Za-z0-9][A-Za-z0-9_.-]*$') { throw "Invalid configuration: $config" }
$work = Join-Path $root "temp/bundle/$config"
$bundle = Join-Path $work $id
$stage = Join-Path $work ('staging-' + [guid]::NewGuid().ToString('N'))
$content = Join-Path $stage 'content'
$stable = (Resolve-Path -LiteralPath $env:NAGATO_STABLE_DATA).ProviderPath
$current = (Resolve-Path -LiteralPath $env:NAGATO_CURRENT_DATA).ProviderPath
$env:IsInnerGodotExport = 'true'
$env:BuildBundle = 'false'
$env:MSBUILDDISABLENODEREUSE = '1'
$project = Join-Path $root "$id.csproj"

function Build-Assembly([string]$ProjectPath, [string]$Configuration, [string[]]$Properties) {
    & dotnet build $ProjectPath -c $Configuration -v:q -p:NuGetAudit=false -p:UseSharedCompilation=false @Properties
    if ($LASTEXITCODE) { throw "Build failed: $ProjectPath ($Configuration)" }
}

function Copy-Assembly([string]$Source, [string]$AssemblyName, [string]$FileName) {
    $identity = [Reflection.AssemblyName]::GetAssemblyName($Source)
    if ($identity.Name -cne $AssemblyName -or $identity.Version -ne $expected) {
        throw "Invalid assembly identity: $identity. Expected $AssemblyName $expected."
    }
    Copy-Item -LiteralPath $Source -Destination (Join-Path $content $FileName)
}

New-Item -ItemType Directory -Force -Path $content | Out-Null
New-Item -ItemType File -Force -Path (Join-Path $root 'temp/.gdignore') | Out-Null
Build-Assembly (Join-Path $PSScriptRoot "Modern/$id.Modern.csproj") $config @("-p:Sts2DataDir=$current", "-p:MainDll=$env:NAGATO_MAIN_DLL", "-p:Version=$version")
if ($config -ne 'Debug') {
    Build-Assembly $project Debug @("-p:StableSts2DataDir=$stable")
}
Copy-Assembly $env:NAGATO_MAIN_DLL $id "$id.dll"
Copy-Assembly (Join-Path $PSScriptRoot "Modern/bin/$config/net9.0/$id.Modern.dll") "$id.Modern" "$id.Modern.dll"
Copy-Item -LiteralPath $manifestPath -Destination $content
& dotnet run --project (Join-Path $PSScriptRoot 'VerifyWorkshop/VerifyWorkshop.csproj') -c Release -p:NuGetAudit=false -p:UseSharedCompilation=false -- (Join-Path $content "$id.dll") (Join-Path $content "$id.Modern.dll")
if ($LASTEXITCODE) { throw 'Workshop assembly verification failed.' }

$basePack = Join-Path $content "$id.pck"
$patchPack = Join-Path $content "$id.115.pck"
$log = Join-Path $work 'godot-export.log'
& {
    $ErrorActionPreference = 'Continue'
    & $env:NAGATO_GODOT --headless --editor --path $root --export-pack 'Windows Desktop' $basePack 2>&1
} | ForEach-Object { $_.ToString() } | Set-Content -LiteralPath $log -Encoding UTF8
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $basePack) -or
    (Select-String -LiteralPath $log -Quiet -Pattern '^ERROR:|^SCRIPT ERROR:|^System\.[\w.]+Exception:')) {
    throw "Godot export failed. See $log."
}
& (Join-Path $root 'tools/Finalize-ModPack.ps1') -PackPath $basePack -PatchPath $patchPack
[IO.File]::WriteAllText((Join-Path $stage 'workshop.json'), '{}')

$previous = Join-Path $work ('previous-' + [guid]::NewGuid().ToString('N'))
if (Test-Path -LiteralPath $bundle) { [IO.Directory]::Move($bundle, $previous) }
try {
    [IO.Directory]::Move($stage, $bundle)
} catch {
    if (Test-Path -LiteralPath $previous) { [IO.Directory]::Move($previous, $bundle) }
    throw
}
if (Test-Path -LiteralPath $previous) {
    $saved = Get-Item -LiteralPath $previous -Force
    if ($saved.Parent.FullName -eq (Get-Item -LiteralPath $work).FullName -and
        !($saved.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $saved.FullName -Recurse -Force
    }
}
$package = Join-Path $bundle 'content'
Write-Host "NagatoSpire2 0.111 / 0.115 bundle: $package"
if ($env:NAGATO_DEPLOY -eq 'true') {
    & (Join-Path $PSScriptRoot 'Install-Bundle.ps1') -BundlePath $package -ModsPath $env:NAGATO_MODS -GameRoot $env:NAGATO_GAME
}
