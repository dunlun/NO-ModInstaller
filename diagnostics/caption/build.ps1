param([string]$Sdk="$PSScriptRoot\..\..\.build\tools\qt-6.11.3",[switch]$ComparePlugin)
$ErrorActionPreference='Stop'
$lab="$env:TEMP\opencode\dml-qt6113-caption-lab"
$oldPath=$env:PATH
Push-Location (New-Item -ItemType Directory -Force "$lab\probe")
try {
    $env:PATH="$Sdk\bin;$Sdk\Tools\mingw1310_64\bin;$oldPath"
    if((qmake -query QT_VERSION) -ne '6.11.3'){throw 'Expected Qt 6.11.3'}
    qmake "$PSScriptRoot\caption.pro"
    if($LASTEXITCODE){throw 'qmake failed'}
    mingw32-make -s -j3
    if($LASTEXITCODE){throw 'Probe build failed'}
    $variants=@('stock')
    if($ComparePlugin){$variants+='patched'}
    $hashes=@("stock=$((Get-FileHash "$Sdk\plugins\platforms\qwindows.dll").Hash)")
    if($ComparePlugin){
        $patched=& "$PSScriptRoot\..\..\qt\platform-plugin\build.ps1" -Sdk $Sdk
        $hashes+="patched=$($patched.Hash)"
    }
    foreach($variant in $variants){
        $dest="$lab\$variant"
        New-Item "$dest\platforms" -ItemType Directory -Force | Out-Null
        $plugin=if($variant -eq 'stock'){"$Sdk\plugins\platforms\qwindows.dll"}else{$patched.Path}
        Copy-Item $plugin "$dest\platforms" -Force
        Copy-Item release\CaptionProbe.exe $dest -Force
        $hashes | Set-Content "$dest\plugins.txt" -Encoding ASCII
        @"
[Paths]
Prefix=$($Sdk.Replace('\','/'))
Plugins=$($dest.Replace('\','/'))
"@ | Set-Content "$dest\qt.conf" -Encoding ASCII
        @"
@echo off
setlocal
set "PATH=$Sdk\bin;$Sdk\Tools\mingw1310_64\bin;%PATH%"
set "QT_PLUGIN_PATH="
set "QT_QPA_PLATFORM_PLUGIN_PATH="
"%~dp0CaptionProbe.exe" %*
"@ | Set-Content "$dest\run.cmd" -Encoding ASCII
        Write-Host "Run $dest\run.cmd"
    }
} finally {
    Pop-Location
    $env:PATH=$oldPath
}
