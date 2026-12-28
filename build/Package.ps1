$artifacts=@()
if($Package -in 'All','Installer'){
    Get-ChildItem $stage -Recurse | Sort-Object FullName -Descending | ForEach-Object {
        $cmd=if($_.PSIsContainer){'RMDir'}else{'Delete'}
        $cmd+' "$INSTDIR'+$_.FullName.Substring($stage.Length)+'"'
    } | Set-Content remove.nsh -Encoding ASCII
    & "$nsis\makensis.exe" /V2 /INPUTCHARSET UTF8 "/DAPP=$stage" "/DVERSION=$version" "/DDISPLAY_VERSION=$displayVersion" setup.nsi
    if($LASTEXITCODE){throw 'Packaging failed'}
    if($sevenZip){
        $listing=& $sevenZip l -ba .\DML-Setup.exe
        if($LASTEXITCODE){throw 'Cannot inspect NSIS installer'}
        $paths=$listing | ForEach-Object {($_ -split '\s+')[-1].Replace('\','/')}
        foreach($file in $runtimeFiles){
            if($paths -notcontains $file){throw "Missing from NSIS installer: $file"}
        }
    } elseif($ReleaseTag){throw 'Install 7-Zip to verify release installer contents.'}
    $artifacts+='DML-Setup.exe'
}
if($Package -in 'All','Portable'){
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive="$work\DML-Portable.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($stage,$archive)
    $zip=[IO.Compression.ZipFile]::Open($archive,'Update')
    try {
        $null=$zip.CreateEntry('portable.flag')
        $entries=$zip.Entries | Where-Object Name | ForEach-Object {$_.FullName.Replace('\','/')}
        if(Compare-Object ($runtimeFiles+@('portable.flag')) $entries){throw 'Invalid portable package contents'}
    } finally {$zip.Dispose()}
    $artifacts+='DML-Portable.zip'
}
$artifacts | ForEach-Object {
    (Get-FileHash $_).Hash.ToLowerInvariant()+'  '+$_
} | Set-Content SHA256SUMS.txt -Encoding ASCII
