param(
    [Parameter(Mandatory)][string]$BundlePath,
    [Parameter(Mandatory)][string]$ModsPath,
    [Parameter(Mandatory)][string]$GameRoot
)
$ErrorActionPreference = 'Stop'
$id = 'NagatoSpire2'
$release = Join-Path $GameRoot 'release_info.json'
if (!(Test-Path -LiteralPath $release)) {
    $release = Join-Path $GameRoot 'SlayTheSpire2.app/Contents/Resources/release_info.json'
}
$game = (Get-Content -LiteralPath $release -Raw -Encoding UTF8 | ConvertFrom-Json).version
if ($game -notmatch '^v?0\.(111|115)\.') { throw "Unsupported game version: $game" }
if (Get-Process -Name SlayTheSpire2,SlayTheSpire2.x86_64 -ErrorAction SilentlyContinue) {
    Write-Warning "Game is running. Built $BundlePath without installing."
    return
}

$files = @("$id.Modern.dll", "$id.pck", "$id.115.pck", "$id.dll", 'mod_manifest.json')
$retiredFiles = @("$id.json", "$id.111.dll", "$id.Impl.dll")
$mods = [IO.Path]::GetFullPath($ModsPath).TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar)
$destination = Join-Path $mods $id
$source = (Resolve-Path -LiteralPath $BundlePath).ProviderPath
$manifest = Get-Content -LiteralPath (Join-Path $source 'mod_manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.id -cne $id -or ($manifest.extra_dlls -join ',') -cne "$id.Modern.dll" -or
    ($manifest.extra_pcks -join ',') -cne "$id.115.pck" -or !$manifest.has_dll -or !$manifest.has_pck) {
    throw "Unexpected mod manifest at $source."
}
foreach ($file in $files) {
    if (!(Test-Path -LiteralPath (Join-Path $source $file) -PathType Leaf)) { throw "Missing $file." }
}
foreach ($path in @($mods, $destination)) {
    if (Test-Path -LiteralPath $path) {
        $item = Get-Item -LiteralPath $path -Force
        if (!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Invalid mod directory: $path"
        }
    }
}
$backup = Join-Path (Split-Path -Parent $mods) (".$id-backup-" + [guid]::NewGuid().ToString('N'))
$lock = [Threading.Mutex]::new($false, "$id.Install")
$acquired = $false
$written = [Collections.Generic.List[string]]::new()
try {
    try { $acquired = $lock.WaitOne(0) } catch [Threading.AbandonedMutexException] { $acquired = $true }
    if (!$acquired) { throw "Another installation is in progress." }
    [IO.Directory]::CreateDirectory($destination) | Out-Null
    [IO.Directory]::CreateDirectory($backup) | Out-Null
    try {
        foreach ($file in ($files + $retiredFiles)) {
            $path = Join-Path $destination $file
            if (Test-Path -LiteralPath $path -PathType Leaf) {
                [IO.File]::Move($path, (Join-Path $backup $file))
            }
        }
        foreach ($file in $files) {
            $path = Join-Path $destination $file
            $written.Add($path)
            [IO.File]::Copy((Join-Path $source $file), $path)
        }
    } catch {
        foreach ($path in $written) {
            if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path -Force }
        }
        foreach ($old in Get-ChildItem -LiteralPath $backup -File) {
            [IO.File]::Move($old.FullName, (Join-Path $destination $old.Name))
        }
        throw
    }
    $saved = Get-Item -LiteralPath $backup -Force
    if ($saved.FullName -eq [IO.Path]::GetFullPath($backup) -and
        $saved.Parent.FullName -eq (Split-Path -Parent $mods) -and !($saved.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $saved.FullName -Recurse -Force
    }
    Write-Host "Installed $id for $game at $destination"
} finally {
    if ($acquired) { $lock.ReleaseMutex() }
    $lock.Dispose()
}
