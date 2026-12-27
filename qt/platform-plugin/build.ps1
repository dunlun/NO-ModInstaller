#requires -Version 5.1
param(
    [string]$ToolsRoot="$env:LOCALAPPDATA\DNL-Build",
    [string]$Sdk="$ToolsRoot\qt-6.11.3",
    [string]$Mingw="$Sdk\Tools\mingw1310_64"
)
$ErrorActionPreference='Stop'
$ToolsRoot=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ToolsRoot)
$downloads="$ToolsRoot\downloads"
$patch="$PSScriptRoot\qt-6.11.3-caption-alpha.patch"
$project="$PSScriptRoot\plugin.pro"
$stock="$Sdk\plugins\platforms\qwindows.dll"
$qtArchive="$downloads\qtbase-everywhere-src-6.11.3.tar.xz"
$vkArchive="$downloads\Vulkan-Headers-1.4.321.tar.gz"

function Fetch($file,$url,$hash){
    if(Test-Path -LiteralPath $file){
        if((Get-FileHash -LiteralPath $file).Hash -ne $hash){throw "Invalid archive; remove and retry: $file"}
        return
    }
    $part="$file.$([guid]::NewGuid()).part"
    try {
        curl.exe -q -fsSL --proto '=https' --retry 2 --connect-timeout 15 --max-time 900 -o $part $url
        if($LASTEXITCODE -or (Get-FileHash $part).Hash -ne $hash){throw "Cannot verify $url"}
        Move-Item $part $file
    } finally {Remove-Item $part -Force -ErrorAction SilentlyContinue}
}

function Build-Plugin {
    $base='qtbase-everywhere-src-6.11.3'
    $win="$base/src/plugins/platforms/windows"
    $files=@($win,"$base/src/3rdparty/wintab","$base/LICENSES")
    $seven=Get-Command 7z.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
    if(!$seven -and (Test-Path "$env:ProgramFiles\7-Zip\7z.exe")){$seven="$env:ProgramFiles\7-Zip\7z.exe"}
    if($seven){
        & $seven x -y $qtArchive | Out-Host
        if($LASTEXITCODE){throw 'Qt source decompression failed'}
        tar.exe -xf "$base.tar" @files
    } else {
        tar.exe -xf $qtArchive @files
    }
    if($LASTEXITCODE){throw 'Cannot extract Qt source. Install 7-Zip if tar.exe lacks xz support.'}
    tar.exe -xf $vkArchive Vulkan-Headers-1.4.321/include Vulkan-Headers-1.4.321/LICENSE.md Vulkan-Headers-1.4.321/LICENSES
    if($LASTEXITCODE){throw 'Vulkan header extraction failed'}

    # Apply the two one-line replacements without requiring Git or patch.exe.
    $diff=Get-Content -LiteralPath $patch
    if($diff.Count -ne 8){throw 'Expected two caption patch hunks'}
    $file=Join-Path $PWD "$win/qwindowswindow.cpp"
    $lines=[IO.File]::ReadAllLines($file)
    foreach($i in 2,5){
        if($diff[$i] -notmatch '^@@ -(\d+) \+\1 @@$' -or $diff[$i+1][0] -ne '-' -or $diff[$i+2][0] -ne '+'){
            throw 'Invalid caption patch hunk'
        }
        $line=[int]$Matches[1]-1
        if($lines[$line] -cne $diff[$i+1].Substring(1)){throw 'Qt caption patch does not match the pinned source'}
        $lines[$line]=$diff[$i+2].Substring(1)
    }
    [IO.File]::WriteAllLines($file,$lines)

    @('<RCC><qresource prefix="/qt-project.org/windows/openglblacklists">',
        "<file alias='default.json'>$win/openglblacklists/default.json</file>",
        '</qresource></RCC>') | Set-Content openglblacklists.qrc -Encoding ASCII
    $resources=@('<RCC><qresource prefix="/qt-project.org/windows/cursors">')
    Get-ChildItem "$win/images/*cursor_*.png" | Sort-Object Name | ForEach-Object {
        $resources+="<file alias='images/$($_.Name)'>$win/images/$($_.Name)</file>"
    }
    $resources+='</qresource></RCC>'
    $resources | Set-Content cursors.qrc -Encoding ASCII
    Copy-Item $project .
    qmake plugin.pro | Out-Host
    if($LASTEXITCODE){throw 'Plugin qmake failed'}
    mingw32-make -s -j4 | Out-Host
    if($LASTEXITCODE){throw 'Plugin compilation failed'}
}

$oldPath=$env:PATH
try {
    $env:PATH="$Sdk\bin;$Mingw\bin;$oldPath"
    if((& "$Sdk\bin\qmake.exe" -query QT_VERSION) -ne '6.11.3' -or
       (& "$Mingw\bin\g++.exe" -dumpfullversion) -ne '13.1.0' -or
       (& "$Mingw\bin\g++.exe" -dumpmachine) -ne 'x86_64-w64-mingw32'){
        throw 'The caption patch requires Qt 6.11.3 and MinGW 13.1.0 x64.'
    }
    New-Item $downloads -ItemType Directory -Force | Out-Null
    Fetch $qtArchive 'https://download.qt.io/archive/qt/6.11/6.11.3/submodules/qtbase-everywhere-src-6.11.3.tar.xz' '46de0710b594945a5d446ae44354daa386141c6903c53781b2ca547bc62f8f8f'
    Fetch $vkArchive 'https://codeload.github.com/KhronosGroup/Vulkan-Headers/tar.gz/refs/tags/v1.4.321' '7c1874f9186d9e7d5245e279cdccaa77a66ed8f52871b428630aeb771dc7623c'
    $inputs=@($PSCommandPath,$project,$patch,$stock,"$Sdk\bin\Qt6Gui.dll","$Sdk\bin\Qt6Core.dll","$Mingw\bin\g++.exe")
    $identity=($inputs | ForEach-Object {(Get-FileHash -LiteralPath $_).Hash}) -join ':'
    $sha=[Security.Cryptography.SHA256]::Create()
    try {$key=[BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::ASCII.GetBytes($identity))).Replace('-','')}
    finally {$sha.Dispose()}
    $parent="$ToolsRoot\patched-plugins\qt-6.11.3-mingw1310-x64"
    $cache="$parent\$($key.Substring(0,20))"
    if(!(Test-Path $cache)){
        Write-Host "Building patched Qt Windows plugin: $cache"
        $work=New-Item -ItemType Directory "$env:TEMP\opencode\qp-$([guid]::NewGuid().ToString('N').Substring(0,10))" -Force
        $pending="$parent\$([guid]::NewGuid())"
        Push-Location $work
        try {
            Build-Plugin
            New-Item "$pending\licenses" -ItemType Directory -Force | Out-Null
            Copy-Item release\qwindows.dll $pending
            Copy-Item qtbase-everywhere-src-6.11.3\LICENSES\LGPL-3.0-only.txt,qtbase-everywhere-src-6.11.3\LICENSES\GPL-3.0-only.txt "$pending\licenses"
            Copy-Item Vulkan-Headers-1.4.321\LICENSE.md "$pending\licenses\Vulkan-Headers.md"
            Copy-Item Vulkan-Headers-1.4.321\LICENSES "$pending\licenses\Vulkan-Headers" -Recurse
            (Get-FileHash "$pending\qwindows.dll").Hash | Set-Content "$pending\sha256.txt" -Encoding ASCII
            Move-Item $pending $cache
        } finally {
            Pop-Location
            Remove-Item $work.FullName -Recurse -Force
            if(Test-Path $pending){Remove-Item $pending -Recurse -Force}
        }
    }
    $hash=Get-Content "$cache\sha256.txt" -First 1
    if((Get-FileHash "$cache\qwindows.dll").Hash -ne $hash -or $hash -eq (Get-FileHash $stock).Hash){
        throw "Invalid patched plugin. Remove this cache entry and rebuild: $cache"
    }
    Write-Host "Verified patched qwindows.dll: $hash"
    [pscustomobject]@{Path="$cache\qwindows.dll"; Hash=$hash; Licenses="$cache\licenses"; Archives=@($qtArchive,$vkArchive)}
} finally {$env:PATH=$oldPath}
