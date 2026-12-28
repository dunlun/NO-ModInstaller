$manifest=Get-Content "$root\version.json" -Raw | ConvertFrom-Json
$version=$manifest.version
$channel=$manifest.channel
if($version -notmatch '^\d+\.\d+\.\d+$' -or $channel -cnotin 'development','beta','stable'){
    throw 'Expected version X.Y.Z and channel development, beta or stable.'
}
if(($channel -eq 'stable' -and $version.StartsWith('0.')) -or ($channel -eq 'beta' -and !$version.StartsWith('0.'))){
    throw 'Only pre-1.0 versions use the public beta channel.'
}
if($ReleaseTag){
    if($ReleaseTag -cne "v$version" -or $channel -eq 'development' -or $StockPlatformPlugin -or $Package -ne 'All' -or !$Test -or $Offline){
        throw 'Release requires matching vX.Y.Z tag, beta/stable manifest, patched plugin, both packages and -Test.'
    }
    $head=git -C $root rev-parse HEAD
    if($LASTEXITCODE){throw 'Release requires a Git checkout'}
    $tagCommit=git -C $root rev-parse "refs/tags/$ReleaseTag^{commit}"
    if($LASTEXITCODE -or $tagCommit -ne $head){throw 'Release tag must point to HEAD'}
    $changes=git -C $root status --porcelain --untracked-files=all
    if($LASTEXITCODE -or $changes){throw 'Release requires a clean working tree'}
}else{
    $channel='development'
}
$displayVersion=$version
if($channel -eq 'beta'){$displayVersion+=' Beta'}
if($channel -eq 'development'){
    $displayVersion+='-dev'
    if($env:GITHUB_RUN_NUMBER -match '^\d+$'){$displayVersion+=".$env:GITHUB_RUN_NUMBER"}
    if((Test-Path "$root\.git") -and (Get-Command git -ErrorAction SilentlyContinue)){
        $commit=git -C $root rev-parse --short=8 HEAD
        if(!$LASTEXITCODE -and $commit -match '^[a-f0-9]+$'){$displayVersion+="+$commit"}
    }
}
