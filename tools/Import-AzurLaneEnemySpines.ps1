param(
    [string]$BundleRoot = 'C:\Users\15832\Documents\MuMu共享文件夹\AssetBundles\char',
    [string]$Workspace = 'D:\GitClone',
    [string]$Batch = '20261101'
)
$ErrorActionPreference = 'Stop'
$models = @(
    @{ Id = 'changmen_alter'; Name = '长门 META' },
    @{ Id = 'jiangfeng_alter'; Name = '江风 META' },
    @{ Id = 'xili_alter'; Name = '夕立 META' },
    @{ Id = 'canglong_alter'; Name = '苍龙 META' },
    @{ Id = 'feilong_alter'; Name = '飞龙 META' },
    @{ Id = 'dafeng_alter'; Name = '大凤 META' },
    @{ Id = 'lei'; Name = '雷' },
    @{ Id = 'dian'; Name = '电' },
    @{ Id = 'jiangfeng'; Name = '江风' },
    @{ Id = 'luao'; Name = '陆奥' }
)
$assetStudio = Join-Path $Workspace 'AssetStudio2\AssetStudio.CLI.exe'
$converterRoot = Join-Path $Workspace 'SpineSkeletonDataConverter-main'
$converter = Join-Path $converterRoot 'build-mingw\SpineSkeletonDataConverter.exe'
$extractedRoot = Join-Path $Workspace "AssetStudio2\extracted_enemy_spines_$Batch"
$conversionRoot = Join-Path $converterRoot "data\nagato_enemy_candidates_$Batch"
$projectRoot = Join-Path $Workspace 'NagatoSpire2'
$runtimeRoot = Join-Path $projectRoot 'NagatoSpire2\animations\enemies'
$utf8 = [System.Text.UTF8Encoding]::new($false)
$manifest = @()

function Run-Checked([string]$Executable, [string[]]$Arguments) {
    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Command failed ($LASTEXITCODE): $Executable" }
}

foreach ($model in $models) {
    $id = $model.Id
    $bundle = Join-Path $BundleRoot $id
    if (-not (Test-Path -LiteralPath $bundle -PathType Leaf)) { throw "Missing bundle: $bundle" }
    $extracted = Join-Path $extractedRoot $id
    $source = Join-Path $conversionRoot "source\$id"
    $converted = Join-Path $conversionRoot "4.2.43\$id"
    $runtime = Join-Path $runtimeRoot $id
    # Never replace an existing project's character model on a repeated import.
    if (Test-Path -LiteralPath $runtime) { throw "Runtime target already exists; inspect it before importing: $runtime" }
    New-Item -ItemType Directory -Path $source,$converted,$runtime -Force | Out-Null
    if (-not (Test-Path -LiteralPath (Join-Path $extracted "TextAsset\$id.skel.asset"))) {
        Run-Checked $assetStudio @($bundle,$extracted,'--game','Normal','--group_assets','ByType')
    }
    Copy-Item -LiteralPath (Join-Path $extracted "TextAsset\$id.skel.asset") -Destination (Join-Path $source "$id.skel")
    Copy-Item -LiteralPath (Join-Path $extracted "TextAsset\$id.atlas.asset") -Destination (Join-Path $source "$id.atlas")
    $atlas = [System.IO.File]::ReadAllText((Join-Path $source "$id.atlas"))
    $pages = @([regex]::Matches($atlas,'(?m)^[^\r\n]+\.png\r?$') | ForEach-Object { $_.Value.Trim() })
    if ($pages.Count -eq 0) { throw "Atlas has no PNG pages: $id" }
    foreach ($page in $pages) {
        Copy-Item -LiteralPath (Join-Path $extracted "Texture2D\$page") -Destination (Join-Path $source $page)
        Copy-Item -LiteralPath (Join-Path $source $page) -Destination (Join-Path $converted $page)
        Copy-Item -LiteralPath (Join-Path $source $page) -Destination (Join-Path $runtime $page)
    }
    Copy-Item -LiteralPath (Join-Path $source "$id.atlas") -Destination (Join-Path $converted "$id.atlas")
    Copy-Item -LiteralPath (Join-Path $source "$id.atlas") -Destination (Join-Path $runtime "$id.atlas")
    Run-Checked $converter @((Join-Path $source "$id.skel"),(Join-Path $source "$id.json"))
    Run-Checked $converter @((Join-Path $source "$id.skel"),(Join-Path $converted "$id.skel"),'-v','4.2.43')
    Run-Checked $converter @((Join-Path $converted "$id.skel"),(Join-Path $converted "$id.json"))
    $before = Get-Content -LiteralPath (Join-Path $source "$id.json") -Raw | ConvertFrom-Json -Depth 100
    $after = Get-Content -LiteralPath (Join-Path $converted "$id.json") -Raw | ConvertFrom-Json -Depth 100
    if ($after.skeleton.spine -ne '4.2.43') { throw "Wrong output version: $id" }
    $animations = @($after.animations.PSObject.Properties.Name | Sort-Object)
    $beforeAnimations = @($before.animations.PSObject.Properties.Name | Sort-Object)
    if (($animations -join '|') -ne ($beforeAnimations -join '|')) { throw "Animations changed: $id" }
    if ($before.bones.Count -ne $after.bones.Count -or $before.slots.Count -ne $after.slots.Count) { throw "Skeleton topology changed: $id" }
    Copy-Item -LiteralPath (Join-Path $converted "$id.skel") -Destination (Join-Path $runtime "$id.skel")
    Copy-Item -LiteralPath (Join-Path $converted "$id.skel") -Destination (Join-Path $runtime "$id.spskel")
    $resource = "res://NagatoSpire2/animations/enemies/$id"
    # Same native Spine-Godot wrappers as existing Nagato character resources.
    $atlasWrapper = [ordered]@{ atlas_data = $atlas; normal_texture_prefix = 'n'; source_path = "$resource/$id.atlas"; specular_texture_prefix = 's' }
    [System.IO.File]::WriteAllText((Join-Path $runtime "$id.spatlas"),($atlasWrapper | ConvertTo-Json -Depth 10 -Compress),$utf8)
    $dataResource = @"
[gd_resource type="SpineSkeletonDataResource" load_steps=3 format=3]

[ext_resource type="SpineAtlasResource" path="$resource/$id.spatlas" id="1_atlas"]
[ext_resource type="SpineSkeletonFileResource" path="$resource/$id.spskel" id="2_skel"]

[resource]
atlas_res = ExtResource("1_atlas")
skeleton_file_res = ExtResource("2_skel")
"@
    [System.IO.File]::WriteAllText((Join-Path $runtime "${id}_spine.tres"),$dataResource,$utf8)
    $record = [ordered]@{
        id = $id; name = $model.Name; bundle = $bundle
        bundle_sha256 = (Get-FileHash -LiteralPath $bundle -Algorithm SHA256).Hash.ToLowerInvariant()
        extracted = $extracted; original_version = $before.skeleton.spine; converted_version = $after.skeleton.spine
        bones = $after.bones.Count; slots = $after.slots.Count; animations = $animations
        atlas_pages = $pages; resource = "$resource/${id}_spine.tres"
        skeleton_sha256 = (Get-FileHash -LiteralPath (Join-Path $runtime "$id.skel") -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    $manifest += $record
    Write-Output "READY $id $($record.original_version) -> 4.2.43, $($animations.Count) animations"
}
$manifestPath = Join-Path $conversionRoot 'manifest.json'
[System.IO.File]::WriteAllText($manifestPath,($manifest | ConvertTo-Json -Depth 15),$utf8)
Write-Output "Manifest: $manifestPath"
