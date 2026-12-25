# Refresh the offline picker from the catalog's approved GitHub repositories.
param([string]$Fixtures)
$ErrorActionPreference='Stop'
$history=[ordered]@{}
$mods=Get-Content "$PSScriptRoot\..\catalog.json" -Raw -Encoding UTF8 | ConvertFrom-Json
foreach($mod in $mods){
    if($mod.name -eq 'Frame Generation'){continue}
    $repo=([uri]$mod.url).Segments[1]+([uri]$mod.url).Segments[2].TrimEnd('/')
    if($Fixtures){
        $json=Get-Content "$Fixtures\versions-$($mod.name).json" -Raw
    }else{
        $json=gh api "repos/$repo/releases?per_page=30" --jq '[.[]|select(.prerelease==false and .draft==false)|{tag_name,published_at,assets:[.assets[]|{name,size,digest}]}]'
        if($LASTEXITCODE){throw "Cannot load $repo"}
    }
    $items=@()
    $releases=$json | ConvertFrom-Json
    foreach($release in $releases){
        if($release.tag_name -notmatch '^[vV]?(\d+(\.\d+){1,3})$'){continue}
        $version=$Matches[1]
        $assets=@()
        foreach($url in @($mod.url,$mod.aryxUrl)){
            if(!$url){continue}
            $filename=($url.Split('/')[-1]).Replace($mod.version,$version)
            $assets+=@($release.assets | Where-Object {$_.name -ceq $filename -and $_.digest -cmatch '^sha256:[a-f0-9]{64}$'} )
        }
        if(!$assets.Count){continue}
        $items+=[ordered]@{tag_name=$release.tag_name;assets=$assets}
    }
    $history[$mod.name]=$items
}
if(!$history['NO-GPD'].Count){throw 'Empty version history'}
[IO.File]::WriteAllText("$PSScriptRoot\versions.json",($history|ConvertTo-Json -Depth 8 -Compress)+"`n")
