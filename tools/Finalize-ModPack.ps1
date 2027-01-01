param([Parameter(Mandatory)][string]$PackPath, [string]$PatchPath)
$ErrorActionPreference = 'Stop'
# Godot 4.5 emits standalone-project globals even for --export-pack. A mod must
# not shadow the host game's configuration or global script/UID registries.
$stream = [IO.File]::Open($PackPath, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite)
try {
    $reader = [IO.BinaryReader]::new($stream, [Text.Encoding]::UTF8, $true)
    if ($reader.ReadUInt32() -ne 0x43504447 -or $reader.ReadUInt32() -ne 3) {
        throw 'Expected an unembedded Godot PCK v3.'
    }
    $stream.Position = 20
    if ($reader.ReadUInt32() -ne 2) { throw 'Expected an unencrypted PCK with a trailing directory.' }
    $fileBase = $reader.ReadUInt64()
    $directoryOffset = $reader.ReadUInt64()
    $stream.Position = $directoryOffset
    $count = $reader.ReadUInt32()
    $entries = [Collections.Generic.List[byte[]]]::new()
    $paths = [Collections.Generic.List[string]]::new()
    $removed = [Collections.Generic.List[string]]::new()
    $patchEntries = [Collections.Generic.List[byte[]]]::new()
    $patchPaths = [Collections.Generic.List[string]]::new()
    $patchData = [IO.MemoryStream]::new()
    for ($i = 0; $i -lt $count; $i++) {
        $entryStart = $stream.Position
        $pathLength = $reader.ReadUInt32()
        if ($pathLength -gt 65536) { throw 'Invalid PCK resource path length.' }
        $path = [Text.Encoding]::UTF8.GetString($reader.ReadBytes($pathLength)).TrimEnd([char]0)
        if ($path -match '\.(dll|pck|exe)$') { throw "Unexpected executable or nested pack: $path" }
        $offset = $reader.ReadUInt64()
        $size = $reader.ReadUInt64()
        $null = $reader.ReadBytes(20)
        if ($fileBase + $offset + $size -gt $directoryOffset) { throw "Invalid resource extent: $path" }
        $entryEnd = $stream.Position
        $stream.Position = $entryStart
        $bytes = $reader.ReadBytes([int]($entryEnd - $entryStart))
        if ($path -in @('project.binary', '.godot/extension_list.cfg', '.godot/global_script_class_cache.cfg', '.godot/uid_cache.bin')) {
            $removed.Add($path)
        } elseif ($PatchPath -and $path -match '^NagatoSpire2Code/Dread/|^NagatoSpire2/localization/[^/]+/ascension\.json$') {
            [BitConverter]::GetBytes([uint64]$patchData.Position).CopyTo($bytes, 4 + $pathLength)
            $stream.Position = $fileBase + $offset
            $patchData.Write($reader.ReadBytes([int]$size), 0, [int]$size)
            while ($patchData.Position % 16) { $patchData.WriteByte(0) }
            $patchEntries.Add($bytes)
            $patchPaths.Add($path)
            $stream.Position = $entryEnd
        } else {
            $entries.Add($bytes)
            $paths.Add($path)
        }
    }
    if ($stream.Position -ne $stream.Length) { throw 'Unexpected PCK trailer; refusing to rewrite.' }
    if ($PatchPath) {
        foreach ($lang in 'eng', 'zhs', 'jpn', 'kor') {
            if ("NagatoSpire2/localization/$lang/ascension.json" -cnotin $patchPaths) {
                throw "Missing game 0.115 Dread localization for $lang."
            }
        }
        foreach ($model in 'NagatoDominion', 'NagatoMetaDominion') {
            if ("NagatoSpire2Code/Dread/$model.cs" -cnotin $patchPaths) { throw "Missing $model script." }
        }
        $stream.Position = 0
        $header = $reader.ReadBytes([int]$fileBase)
        [BitConverter]::GetBytes([uint64]($fileBase + $patchData.Length)).CopyTo($header, 32)
        $patch = [IO.BinaryWriter]::new([IO.File]::Open($PatchPath, [IO.FileMode]::Create))
        try {
            $patch.Write($header)
            $patch.Write($patchData.ToArray())
            $patch.Write([uint32]$patchEntries.Count)
            foreach ($entry in $patchEntries) { $patch.Write($entry) }
        } finally {
            $patch.Dispose()
            $patchData.Dispose()
        }
        Write-Output "Separated $($patchEntries.Count) game 0.115 resources."
    }
    if ('NagatoSpire2/sfx/Nagato.bank' -notin $paths -or 'NagatoSpire2/sfx/Nagato.guids.txt' -notin $paths) {
        throw 'Nagato audio bank or GUID mappings are missing.'
    }
    if (@($paths | Where-Object { $_ -match '^(addons/fmod/|FMOD/|temp/|workshop/|build/|mod_manifest\.json$)|(^|/)Master(\.strings)?\.bank$|^NagatoSpire2/sfx/.*\.mp3(\.import)?$' }).Count) {
        throw 'Development-only resources are present in the pack.'
    }
    # Keep all resource bytes and offsets intact; rewrite only the final index.
    $stream.Position = $directoryOffset
    $writer = [IO.BinaryWriter]::new($stream, [Text.Encoding]::UTF8, $true)
    $writer.Write([uint32]$entries.Count)
    foreach ($entry in $entries) { $writer.Write($entry) }
    $writer.Flush()
    $stream.SetLength($stream.Position)
    Write-Output "Validated $($entries.Count) resources. Removed host-global entries: $($removed -join ', ')"
} finally { $stream.Dispose() }
