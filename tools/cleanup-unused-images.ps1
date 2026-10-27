param([switch]$Apply)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $root
if(Test-Path -LiteralPath (Join-Path $root '.work/image-cleanup-20261027/unused-images-backup.zip')){throw 'Cleanup backup already exists. Preserve its original manifest; use a new report directory for a new audit.'}
$extensions=@('.png','.jpg','.jpeg','.webp','.gif','.psd','.tga','.bmp','.aseprite','.svg','.tif','.tiff')
# Only repository-visible files; Unity caches, packages and local validation workspaces are excluded.
$paths=@(git -c core.quotepath=false ls-files --cached --others --exclude-standard)
$code=(Get-ChildItem -LiteralPath "$root/Rushitadel2D/Assets/Scripts" -Recurse -Filter '*.cs' | Where-Object {$_.FullName -notmatch '[\\/]Editor[\\/]|Probe\.cs$|Validation\.cs$'} | ForEach-Object {[IO.File]::ReadAllText($_.FullName)}) -join "`n"
$serialized=(Get-ChildItem -LiteralPath "$root/Rushitadel2D/Assets" -Recurse -File | Where-Object {$_.Extension -in @('.unity','.prefab','.asset','.mat','.controller','.anim','.spriteatlas')} | ForEach-Object {[IO.File]::ReadAllText($_.FullName)}) -join "`n"
$keep=@();$remove=@()
foreach($relative in $paths){
    if([IO.Path]::GetExtension($relative).ToLowerInvariant() -notin $extensions){continue}
    $path=[IO.Path]::GetFullPath((Join-Path $root $relative))
    if(!$path.StartsWith($root+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw "Outside repository: $path"}
    if(!(Test-Path -LiteralPath $path -PathType Leaf)){continue}
    $reason=$null
    if($relative.StartsWith('Rushitadel2D/Assets/')){
        if(Test-Path -LiteralPath "$path.meta"){
            $m=[regex]::Match([IO.File]::ReadAllText("$path.meta"),'(?m)^guid: ([a-f0-9]+)')
            if($m.Success -and $serialized.Contains($m.Groups[1].Value)){$reason='Serialized scene/prefab/material reference'}
        }
        $resource=$relative -replace '^Rushitadel2D/Assets/Resources/',''
        if($resource -ne $relative){
            $stem=[IO.Path]::GetFileNameWithoutExtension($resource)
            if($resource -match '^(EnemyArt|EnemyProjectiles|PlayerForms|PressureArt|ThemeCards|TitleUI)/' -or
               $resource -match '^ThemeContent/[A-D]/Boss/' -or
               $resource -match '^ThemeContent/[A-D]/Map/tile_type_[A-D]_[LMR]\.' -or
               $resource -match '^ProjectileArt/ROT-\d+\.'){$reason='Verified dynamic Resources family'}
            elseif($resource -match '^BossArt/.+/Body\.' -or $resource -eq 'BossArt/Butterfly/Drone.png'){$reason='BossArt dynamically selected body/satellite'}
            elseif($code.Contains('"'+$stem+'"') -or $code.Contains('"'+($resource -replace '\.[^.]+$','')+'"') -or ($resource.StartsWith('BossArt/') -and $code.Contains('"'+(($resource -replace '^BossArt/','') -replace '\.[^.]+$','')+'"'))){$reason='Runtime code asset key'}
        }
    }
    $entry=[pscustomobject]@{path=$relative;bytes=(Get-Item -LiteralPath $path).Length;reason=$reason;sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
    if($reason){$keep+=$entry}else{$remove+=$entry}
}
$reportDir=Join-Path $root '.work/image-cleanup-20261027'
New-Item -ItemType Directory -Path $reportDir -Force | Out-Null
$report=[pscustomobject]@{kept=$keep;removed=$remove}
$report | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $reportDir 'manifest.json') -Encoding utf8
Write-Output "KEEP $($keep.Count) / REMOVE $($remove.Count) / $([Math]::Round(($remove|Measure-Object bytes -Sum).Sum/1MB,1)) MiB"
$remove | Where-Object {$_.path.StartsWith('Rushitadel2D/Assets/')} | Select-Object -ExpandProperty path
if(!$Apply){return}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipPath=Join-Path $reportDir 'unused-images-backup.zip'
if(Test-Path -LiteralPath $zipPath){throw 'Backup already exists; refusing to overwrite'}
$targets=@($remove.path)
foreach($relative in $remove.path){if(Test-Path -LiteralPath (Join-Path $root ($relative+'.meta'))){$targets+=($relative+'.meta')}}
$archive=[IO.Compression.ZipFile]::Open($zipPath,[IO.Compression.ZipArchiveMode]::Create)
try{foreach($relative in $targets){[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Join-Path $root $relative),$relative,[IO.Compression.CompressionLevel]::Optimal)|Out-Null}}
finally{$archive.Dispose()}
# Verify every archived file byte-for-byte before removing any originals.
$archive=[IO.Compression.ZipFile]::OpenRead($zipPath)
try{
    foreach($relative in $targets){
        $entry=$archive.GetEntry($relative);if($null -eq $entry){throw "Missing backup: $relative"}
        $stream=$entry.Open();$sha=[Security.Cryptography.SHA256]::Create()
        try{$hash=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}finally{$stream.Dispose();$sha.Dispose()}
        if($hash -ne (Get-FileHash -LiteralPath (Join-Path $root $relative) -Algorithm SHA256).Hash){throw "Backup mismatch: $relative"}
    }
}finally{$archive.Dispose()}
foreach($relative in $targets){
    $target=[IO.Path]::GetFullPath((Join-Path $root $relative))
    if(!$target.StartsWith($root+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Invalid deletion target'}
    Remove-Item -LiteralPath $target
}
foreach($entry in $keep){if((Get-FileHash -LiteralPath (Join-Path $root $entry.path) -Algorithm SHA256).Hash -ne $entry.sha256){throw "Retained image changed: $($entry.path)"}}
Write-Output "Deleted $($remove.Count) images and companion metadata. Verified backup: $zipPath"
