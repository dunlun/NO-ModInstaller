#requires -Version 5.1
param(
    [string]$ToolsRoot="$env:LOCALAPPDATA\DML-Build",
    [switch]$Build,
    [switch]$StockPlatformPlugin,
    [switch]$Test
)
$ErrorActionPreference='Stop'
if($env:OS -ne 'Windows_NT' -or ![Environment]::Is64BitOperatingSystem){throw 'Windows x64 is required.'}
foreach($tool in 'curl.exe'){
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
if(!(Test-Path "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe")){
    throw 'Install Windows .NET Framework 4.x for the compatibility launcher.'
}
$ToolsRoot=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ToolsRoot)
$cache="$ToolsRoot\downloads"
$sdk="$ToolsRoot\qt-6.11.3"
$nsis="$ToolsRoot\nsis-3.0.4.1"
New-Item -ItemType Directory -Force -Path $cache | Out-Null

function Get-Archive([string]$Name,[string[]]$Urls,[string]$Hash){
    $file="$cache\$Name"
    if((Test-Path -LiteralPath $file) -and (Get-FileHash -LiteralPath $file).Hash -eq $Hash){return $file}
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
        $staging=Join-Path $cache ("extract-"+[guid]::NewGuid().ToString('N'))
        try {
            New-Item -ItemType Directory -Path $staging | Out-Null
            Write-Host "Extracting $Name with $($extractor.Name)"
            try {
                if($extractor.Name -eq '7-Zip'){
                    & $extractor.Path x -y "-o$staging" $Archive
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

$mirrors='https://mirrors.dotsrc.org/qtproject','https://qt.mirror.constant.com','https://download.qt.io'
$modules=[ordered]@{
    qtbase='643531b7858fd8e0b4cd1ffe65bd5c134c4f6d246803c80a09c80e28796a6c83'
    qtdeclarative='1e50df78b08286d0e69cceca484e610e961340153a36677f1f694291b1655fe1'
    qtsvg='f9c7f9d1032b3a19a1f717608d26a46973dd2821f82a7af39574169d7f204fdf'
    qttools='3298a02a2e58172e3ea2dd29f5ca326076d0a2b72140896ff5ea357ee8cb65e4'
    qttranslations='4f3a3dce75b0df9a941ac34753cb23db659008079f2e183f896f50407b1829d1'
    mingw1310='A7B502294A903B64FCCD4A41BA39F48D3F6C9A5ECE167F0CFAEAC920D15B344F'
}
foreach($name in $modules.Keys){
    $path="qt6_6113/qt6_6113_mingw/qt.qt6.6113.win64_mingw/6.11.3-0-202610220312$name-Windows-Windows_11_24H2-Mingw-Windows-Windows_11_24H2-X86_64.7z"
    if($name -eq 'mingw1310'){$path='tools_mingw1310/qt.tools.win64_mingw1310/13.1.0-202407240918mingw1310.7z'}
    $urls=$mirrors | ForEach-Object {"$_/online/qtsdkrepository/windows_x86/desktop/$path"}
    $archive=Get-Archive ([IO.Path]::GetFileName($path)) $urls $modules[$name]
    Expand-ArchiveWithFallback $archive $sdk $name
}
$archive=Get-Archive 'nsis.7z' 'https://github.com/electron-userland/electron-builder-binaries/releases/download/nsis-3.0.4.1/nsis-3.0.4.1.7z' '9877DF902530F96357D13A7A31AE2B9DF67F48B11FFC9A1700A7C961574EC5FA'
Expand-ArchiveWithFallback $archive $nsis 'NSIS'
Get-Archive 'miniz-3.1.2.zip' 'https://github.com/richgel999/miniz/releases/download/3.1.2/miniz-3.1.2.zip' 'f0446d863f9c19926ad9483c523fdc42e42b8d4a6a431d27e09d49c79a140d9a' | Out-Null

$oldPath=$env:PATH
try {
    $env:PATH="$sdk\bin;$sdk\Tools\mingw1310_64\bin;$oldPath"
    & "$sdk\bin\qmake.exe" -v
    if($LASTEXITCODE){throw 'Qt check failed'}
    & "$sdk\Tools\mingw1310_64\bin\g++.exe" -dumpfullversion
    if($LASTEXITCODE){throw 'MinGW check failed'}
    & "$nsis\makensis.exe" /VERSION
    if($LASTEXITCODE){throw 'NSIS check failed'}
} finally {$env:PATH=$oldPath}
if(!$StockPlatformPlugin -and !$Build -and !$Test){
    & "$PSScriptRoot\platform-plugin\build.ps1" -ToolsRoot $ToolsRoot | Out-Null
}
Write-Host "`nBuild environment ready: $ToolsRoot"
if($Build -or $Test){& "$PSScriptRoot\build.ps1" -ToolsRoot $ToolsRoot -Package -Test:$Test -StockPlatformPlugin:$StockPlatformPlugin}
