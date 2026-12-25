param($Sdk,$Mingw,$Nsis,[switch]$Package,[switch]$Test,[string]$ToolsRoot="$env:LOCALAPPDATA\DNL-Build")
$ErrorActionPreference='Stop'
$ToolsRoot=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ToolsRoot)
if(!$Sdk){$Sdk="$ToolsRoot\qt-6.8.2"}
if(!$Mingw){$Mingw="$Sdk\Tools\mingw1310_64"}
if(!$Nsis){$Nsis="$ToolsRoot\nsis-3.0.4.1"}
if(!(Test-Path "$Sdk\bin\qmake.exe") -or !(Test-Path "$Mingw\bin\g++.exe") -or ($Package -and !(Test-Path "$Nsis\makensis.exe"))){
    throw 'Missing build tools. Run .\qt\setup-build.ps1 first or specify -Sdk, -Mingw and -Nsis.'
}
$root=Split-Path $PSScriptRoot
$out="$root\dist\qt"
$work="$env:TEMP\opencode\dnl-$([guid]::NewGuid().ToString('N'))"
New-Item $work,$out,"$ToolsRoot\downloads" -ItemType Directory -Force | Out-Null
$oldPath=$env:PATH
Push-Location $work
try {
    $env:PATH="$Sdk\bin;$Mingw\bin;$oldPath"
    $zip="$ToolsRoot\downloads\miniz-3.1.2.zip"
    $digest='f0446d863f9c19926ad9483c523fdc42e42b8d4a6a431d27e09d49c79a140d9a'
    if(!(Test-Path $zip) -or (Get-FileHash $zip).Hash -ne $digest){
        curl.exe -q -fsSL --proto '=https' --retry 2 https://github.com/richgel999/miniz/releases/download/3.1.2/miniz-3.1.2.zip -o miniz.zip
        if($LASTEXITCODE -or (Get-FileHash miniz.zip).Hash -ne $digest){throw 'Cannot download verified miniz'}
        Move-Item miniz.zip $zip -Force
    }
    tar -xf $zip miniz.c miniz.h LICENSE
    if($LASTEXITCODE){throw 'Cannot extract miniz'}
    Copy-Item "$PSScriptRoot\*","$root\catalog.json","$root\dunlun.json" .
    g++ -std=c++17 -O2 icon.cpp "-I$Sdk\include" "-I$Sdk\include\QtCore" "-I$Sdk\include\QtGui" "-I$Sdk\include\QtSvg" "-L$Sdk\lib" -lQt6Svg -lQt6Gui -lQt6Core -o render-icon.exe
    if($LASTEXITCODE){throw 'Icon tool build failed'}
    & .\render-icon.exe ifrit-logo.svg launcher.ico
    if($LASTEXITCODE){throw 'Launcher icon failed'}
    Copy-Item launcher.ico setup.ico -Force
    qmake launcher.pro
    if($LASTEXITCODE){throw 'qmake failed'}
    mingw32-make -s -j4
    if($LASTEXITCODE){throw 'Compilation failed'}
    Copy-Item release\DNL.exe $out
    if($Package){
        $stage=New-Item -ItemType Directory -Path "$work\package-$([guid]::NewGuid().ToString('N'))"
        Copy-Item "$out\DNL.exe" $stage.FullName
        windeployqt --release --no-translations --qmldir . "$stage\DNL.exe"
        if($LASTEXITCODE){throw 'Deployment failed'}
        Copy-Item LICENSE "$stage\miniz-LICENSE.txt"
        Copy-Item NOTICES.txt $stage.FullName
        New-Item "$stage\licenses" -ItemType Directory -Force | Out-Null
        Copy-Item "$Mingw\licenses\gcc\COPYING*" "$stage\licenses"
        Get-ChildItem $stage.FullName -Recurse | Sort-Object FullName -Descending | ForEach-Object {
            $cmd=if($_.PSIsContainer){'RMDir'}else{'Delete'}
            $cmd+' "$INSTDIR'+$_.FullName.Substring($stage.FullName.Length)+'"'
        } | Set-Content remove.nsh -Encoding ASCII
        & "$Nsis\makensis.exe" /V2 /INPUTCHARSET UTF8 "/DAPP=$stage" setup.nsi
        if($LASTEXITCODE){throw 'Packaging failed'}
        Copy-Item .\NO-ModInstaller-Qt-Setup.exe "$root\dist"
        Copy-Item .\NO-ModInstaller-Qt-Setup.exe "$root\dist\DNL-Setup.exe"
        New-Item "$root\dist\upgrade" -ItemType Directory -Force | Out-Null
        & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /define:QT_BRIDGE /win32icon:launcher.ico /resource:NO-ModInstaller-Qt-Setup.exe,setup "/out:$root\dist\upgrade\NO-ModInstaller.exe" "$root\LauncherUpdate.cs" QtBridge.cs
        if($LASTEXITCODE){throw 'Compatibility launcher failed'}
        Copy-Item "$stage\*" $out -Recurse -Force
        Remove-Item $stage.FullName -Recurse -Force
    }
    if($Test){
        $p=Start-Process "$out\DNL.exe" -ArgumentList '--test' -PassThru -Wait
        Get-Content "$env:TEMP\opencode\no-qt-test.log" -Encoding UTF8
        if($p.ExitCode){throw 'Tests failed'}
    }
} finally {
    $env:PATH=$oldPath
    Pop-Location
    Remove-Item -LiteralPath $work -Recurse -Force
}
