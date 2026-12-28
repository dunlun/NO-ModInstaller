#requires -Version 5.1
param([string]$ToolsRoot="$PSScriptRoot\..\.build",[switch]$Offline)
$ErrorActionPreference='Stop'
if($env:OS -ne 'Windows_NT' -or ![Environment]::Is64BitOperatingSystem){throw 'Windows x64 is required.'}
foreach($tool in 'curl.exe','tar.exe'){
    if(!(Get-Command $tool -CommandType Application -ErrorAction SilentlyContinue)){throw "Missing Windows tool: $tool"}
}
$sevenZip=Get-Command '7z.exe' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
if(!$sevenZip){
    foreach($candidate in @("${env:ProgramFiles}\7-Zip\7z.exe","${env:ProgramFiles(x86)}\7-Zip\7z.exe")){
        if(Test-Path -LiteralPath $candidate -PathType Leaf){$sevenZip=$candidate;break}
    }
}
$tar=Get-Command 'tar.exe' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
if(!$sevenZip -and !$tar){throw 'Install 7-Zip or make tar.exe available on PATH to extract the build tools.'}
$ToolsRoot=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ToolsRoot)
$cache="$ToolsRoot\downloads"
$manifest="$PSScriptRoot\dependencies.json"
$deps=Get-Content $manifest -Raw | ConvertFrom-Json
$sdk="$ToolsRoot\tools\qt-$($deps.qt)"
$mingw="$sdk\Tools\mingw1310_64"
$nsis="$ToolsRoot\tools\nsis-$($deps.nsis)"
New-Item -ItemType Directory -Force -Path $cache | Out-Null

function Get-Archive([string]$Name,[string[]]$Urls,[string]$Hash){
    $file="$cache\$Name"
    if((Test-Path -LiteralPath $file) -and (Get-FileHash -LiteralPath $file).Hash -eq $Hash){return $file}
    if($Offline){throw "Missing or invalid offline dependency: $file"}
    $part="$file.$([guid]::NewGuid()).part"
    try {
        foreach($url in $Urls){
            Write-Host "Downloading $Name from $(([uri]$url).Host)"
            curl.exe -q -fsSL --proto '=https' --retry 2 --connect-timeout 15 --max-time 900 -o $part $url
            if($LASTEXITCODE){continue}
            if((Get-FileHash -LiteralPath $part).Hash -ne $Hash){
                Write-Warning "SHA-256 mismatch: $url"
                continue
            }
            Move-Item -LiteralPath $part -Destination $file -Force
            return $file
        }
        throw "Cannot download a verified copy of $Name."
    } finally {Remove-Item -LiteralPath $part -Force -ErrorAction SilentlyContinue}
}

function Expand-ArchiveWithFallback([string]$Archive,[string]$Destination,[string]$Name){
    $extractors=@()
    if($sevenZip){$extractors+=@{Name='7-Zip';Path=$sevenZip}}
    if($tar){$extractors+=@{Name='tar.exe';Path=$tar}}
    foreach($extractor in $extractors){
        $staging=Join-Path $ToolsRoot ("x-"+[guid]::NewGuid().ToString('N').Substring(0,8))
        try {
            New-Item -ItemType Directory -Path $staging | Out-Null
            Write-Host "Extracting $Name with $($extractor.Name)"
            try {
                if($extractor.Name -eq '7-Zip'){
                    & $extractor.Path x -y "-o$staging" $Archive | Out-Host
                } else {
                    & $extractor.Path -xf $Archive -C $staging
                }
            } catch {
                Write-Warning "$($extractor.Name) could not extract ${Name}: $_"
                continue
            }
            if($LASTEXITCODE -ne 0){
                Write-Warning "$($extractor.Name) could not extract $Name."
                continue
            }
            New-Item -ItemType Directory -Force -Path $Destination | Out-Null
            Get-ChildItem -LiteralPath $staging -Force | Copy-Item -Destination $Destination -Recurse -Force
            return
        } finally {
            Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
    throw "Cannot extract $Name with the available archive tools."
}

$stamp="$ToolsRoot\tools\manifest.sha256"
$hash=(Get-FileHash $manifest).Hash
$ready=(Test-Path $stamp) -and (Get-Content $stamp -First 1) -eq $hash
foreach($exe in "$sdk\bin\qmake.exe","$mingw\bin\g++.exe","$nsis\makensis.exe"){
    if(!(Test-Path $exe)){$ready=$false}
}
foreach($module in $deps.modules.PSObject.Properties){
    $name=$module.Name
    $path=$deps.modulePath -f $name
    if($name -eq 'mingw1310'){$path=$deps.compilerPath}
    $urls=$deps.mirrors | ForEach-Object {"$_/online/qtsdkrepository/windows_x86/desktop/$path"}
    $archive=Get-Archive "$name.7z" $urls $module.Value
    if(!$ready){Expand-ArchiveWithFallback $archive $sdk $name}
}
foreach($item in $deps.archives){
    $archive=Get-Archive $item.name $item.url $item.sha256
    if(!$ready -and $item.name -eq 'nsis.7z'){Expand-ArchiveWithFallback $archive $nsis 'NSIS'}
}

$oldPath=$env:PATH
try {
    $env:PATH="$sdk\bin;$sdk\Tools\mingw1310_64\bin;$oldPath"
    if((& "$sdk\bin\qmake.exe" -query QT_VERSION) -ne $deps.qt){throw 'Qt check failed'}
    if((& "$mingw\bin\g++.exe" -dumpfullversion) -ne $deps.mingw){throw 'MinGW check failed'}
    & "$nsis\makensis.exe" /VERSION | Out-Host
    if($LASTEXITCODE){throw 'NSIS check failed'}
} finally {$env:PATH=$oldPath}
if(!$ready){$hash | Set-Content $stamp -Encoding ASCII}
Write-Host "`nBuild environment ready: $ToolsRoot"
[pscustomobject]@{Sdk=$sdk;Mingw=$mingw;Nsis=$nsis;SevenZip=$sevenZip}
