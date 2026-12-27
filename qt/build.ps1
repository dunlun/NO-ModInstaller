param($Sdk,$Mingw,$Nsis,[switch]$Package,[switch]$Test,[string]$ToolsRoot="$env:LOCALAPPDATA\DML-Build",[switch]$StockPlatformPlugin,[string]$ReleaseTag)
$ErrorActionPreference='Stop'
$ToolsRoot=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ToolsRoot)
if(!$Sdk){$Sdk="$ToolsRoot\qt-6.11.3"}
if(!$Mingw){$Mingw="$Sdk\Tools\mingw1310_64"}
if(!$Nsis){$Nsis="$ToolsRoot\nsis-3.0.4.1"}
if(!(Test-Path "$Sdk\bin\qmake.exe") -or !(Test-Path "$Mingw\bin\g++.exe") -or ($Package -and !(Test-Path "$Nsis\makensis.exe"))){
    throw 'Missing build tools. Run .\qt\setup-build.ps1 first or specify -Sdk, -Mingw and -Nsis.'
}
$root=Split-Path $PSScriptRoot
if($ReleaseTag){
    if(!$Package -or $StockPlatformPlugin -or $ReleaseTag -notmatch '^v\d+\.\d+\.\d+$' -or
       !(Select-String -Path "$PSScriptRoot\launcher.pro" -SimpleMatch "VERSION = $($ReleaseTag.Substring(1)).0" -Quiet)){
        throw 'Use -Package and the matching vX.Y.Z release tag for a patched release.'
    }
    $changes=git -C $root status --porcelain --untracked-files=all -- qt
    if($LASTEXITCODE -or $changes){throw 'Release builds require a clean qt directory.'}
    git -C $root diff --quiet "refs/tags/$ReleaseTag" -- qt
    if($LASTEXITCODE){throw "Qt sources must match the local release tag $ReleaseTag"}
}
$dist="$root\dist"
$platform="$Sdk\plugins\platforms\qwindows.dll"
if($StockPlatformPlugin){
    $dist="$dist\stock"
    $expected=(Get-FileHash $platform).Hash
} else {
    $plugin=& "$PSScriptRoot\platform-plugin\build.ps1" -ToolsRoot $ToolsRoot -Sdk $Sdk -Mingw $Mingw
    $platform=$plugin.Path
    $expected=$plugin.Hash
}
function Deploy-Platform($destination){
    New-Item "$destination\platforms" -ItemType Directory -Force | Out-Null
    $dll="$destination\platforms\qwindows.dll"
    Copy-Item $platform $dll -Force
    if((Get-FileHash $dll).Hash -ne $expected){throw "Platform plugin mismatch: $dll"}
    Write-Host "Deployed $dll SHA256 $expected"
}
$out="$dist\qt"
$work="$env:TEMP\opencode\dml-$([guid]::NewGuid().ToString('N'))"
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
    $sevenZip=Get-Command '7z.exe' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
    if(!$sevenZip){
        foreach($candidate in @("${env:ProgramFiles}\7-Zip\7z.exe","${env:ProgramFiles(x86)}\7-Zip\7z.exe")){
            if(Test-Path -LiteralPath $candidate -PathType Leaf){$sevenZip=$candidate;break}
        }
    }
    $tar=Get-Command 'tar.exe' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
    $extractors=@()
    if($sevenZip){$extractors+=@{Name='7-Zip';Path=$sevenZip}}
    if($tar){$extractors+=@{Name='tar.exe';Path=$tar}}
    if(!$extractors.Count){throw 'Install 7-Zip or make tar.exe available on PATH to extract miniz.'}
    $extracted=$false
    foreach($extractor in $extractors){
        $staging=Join-Path $work ("miniz-"+[guid]::NewGuid().ToString('N'))
        try {
            New-Item -ItemType Directory -Path $staging | Out-Null
            Write-Host "Extracting miniz with $($extractor.Name)"
            try {
                if($extractor.Name -eq '7-Zip'){
                    & $extractor.Path x -y "-o$staging" $zip miniz.c miniz.h LICENSE
                } else {
                    & $extractor.Path -xf $zip -C $staging miniz.c miniz.h LICENSE
                }
            } catch {
                Write-Warning "$($extractor.Name) could not extract miniz: $_"
                continue
            }
            if($LASTEXITCODE -ne 0 -or @('miniz.c','miniz.h','LICENSE').Where({!(Test-Path -LiteralPath (Join-Path $staging $_) -PathType Leaf)}).Count){
                Write-Warning "$($extractor.Name) could not extract all miniz files."
                continue
            }
            foreach($file in 'miniz.c','miniz.h','LICENSE'){
                Copy-Item -LiteralPath (Join-Path $staging $file) -Destination $work -Force
            }
            $extracted=$true
            break
        } finally {
            Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
    if(!$extracted){throw 'Cannot extract miniz with the available archive tools.'}
    Copy-Item "$PSScriptRoot\*","$root\catalog.json","$root\dunlun.json" .
    g++ -std=c++17 -O2 icon.cpp "-I$Sdk\include" "-I$Sdk\include\QtCore" "-I$Sdk\include\QtGui" "-I$Sdk\include\QtSvg" "-L$Sdk\lib" -lQt6Svg -lQt6Gui -lQt6Core -o render-icon.exe
    if($LASTEXITCODE){throw 'Icon tool build failed'}
    & .\render-icon.exe jet-icon.svg launcher.ico
    if($LASTEXITCODE){throw 'Launcher icon failed'}
    Copy-Item launcher.ico setup.ico -Force
    qmake launcher.pro
    if($LASTEXITCODE){throw 'qmake failed'}
    mingw32-make -s -j4
    if($LASTEXITCODE){throw 'Compilation failed'}
    Copy-Item release\DML.exe $out
    $translationDir=New-Item -ItemType Directory "$work\compiled-translations"
    foreach($ts in Get-ChildItem "$PSScriptRoot\translations\dml_*.ts"){
        lrelease -nounfinished -fail-on-invalid $ts.FullName -qm "$translationDir\$($ts.BaseName).qm"
        if($LASTEXITCODE){throw "Translation compilation failed: $($ts.Name)"}
    }
    if(!(Test-Path "$translationDir\dml_ru.qm")){throw 'Missing Russian translation'}
    if(!$Package){
        Deploy-Platform $out
        New-Item -ItemType Directory "$out\translations" -Force | Out-Null
        Copy-Item "$translationDir\*.qm" "$out\translations" -Force
    }
    if($Package){
        $stage=New-Item -ItemType Directory -Path "$work\package-$([guid]::NewGuid().ToString('N'))"
        Copy-Item "$out\DML.exe" $stage.FullName
        windeployqt --release --no-translations --qmldir . "$stage\DML.exe"
        if($LASTEXITCODE){throw 'Deployment failed'}
        Copy-Item $translationDir.FullName "$stage\translations" -Recurse
        Deploy-Platform $stage.FullName
        Copy-Item LICENSE "$stage\miniz-LICENSE.txt"
        Copy-Item NOTICES.txt $stage.FullName
        New-Item "$stage\licenses" -ItemType Directory -Force | Out-Null
        Copy-Item "$Mingw\licenses\gcc\COPYING*" "$stage\licenses"
        Copy-Item "$PSScriptRoot\platform-plugin\LICENSES\*.txt","$PSScriptRoot\licenses\Qt-6.11-third-party.txt" "$stage\licenses"
        if(!$StockPlatformPlugin){
            Copy-Item "$($plugin.Licenses)\*" "$stage\licenses" -Recurse
            Get-Content "$PSScriptRoot\platform-plugin\NOTICE.txt" | Add-Content "$stage\NOTICES.txt" -Encoding ASCII
            $source=New-Item -ItemType Directory "$work\qwindows-source"
            if($ReleaseTag){
                "https://github.com/dunlun/NO-ModInstaller/tree/$ReleaseTag/qt/platform-plugin" | Add-Content "$stage\NOTICES.txt" -Encoding ASCII
            }
            foreach($item in 'src','LICENSES','build.ps1','plugin.pro','NOTICE.txt','README.md','qt-6.11.3-caption-alpha.patch'){
                Copy-Item "$PSScriptRoot\platform-plugin\$item" $source.FullName -Recurse
            }
            Copy-Item $plugin.VulkanArchive,"$PSScriptRoot\setup-build.ps1" $source.FullName
            Compress-Archive "$source\*" "$stage\licenses\qwindows-source.zip"
        }
        $required=@('NOTICES.txt','miniz-LICENSE.txt','licenses/GPL-3.0-only.txt','licenses/LGPL-3.0-only.txt',
            'licenses/Qt-6.11-third-party.txt','licenses/COPYING.RUNTIME','licenses/COPYING3','licenses/COPYING3.LIB')
        if(!$StockPlatformPlugin){
            $required+=@('licenses/qwindows-source.zip','licenses/Vulkan-Headers.md','licenses/Vulkan-Headers/MIT.txt','licenses/Vulkan-Headers/Apache-2.0.txt')
        }
        foreach($qm in Get-ChildItem "$translationDir\*.qm"){$required+="translations/$($qm.Name)"}
        foreach($file in $required){
            if(!(Get-Item -LiteralPath "$stage\$file").Length){throw "Empty required notice or source: $file"}
        }
        $approved=Get-Content "$PSScriptRoot\licenses\runtime-dlls.txt"
        $actual=Get-ChildItem $stage.FullName -Recurse -File -Filter '*.dll' | ForEach-Object {
            $_.FullName.Substring($stage.FullName.Length+1).Replace('\','/')
        }
        $delta=Compare-Object $approved $actual
        if($delta){throw "Review Qt deployment and licensing before packaging: $($delta.InputObject -join ', ')"}
        Get-ChildItem $stage.FullName -Recurse | Sort-Object FullName -Descending | ForEach-Object {
            $cmd=if($_.PSIsContainer){'RMDir'}else{'Delete'}
            $cmd+' "$INSTDIR'+$_.FullName.Substring($stage.FullName.Length)+'"'
        } | Set-Content remove.nsh -Encoding ASCII
        & "$Nsis\makensis.exe" /V2 /INPUTCHARSET UTF8 "/DAPP=$stage" setup.nsi
        if($LASTEXITCODE){throw 'Packaging failed'}
        if($sevenZip){
            $listing=& $sevenZip l -ba .\DML-Setup.exe
            if($LASTEXITCODE){throw 'Cannot inspect NSIS installer'}
            $paths=$listing | ForEach-Object {($_ -split '\s+')[-1].Replace('\','/')}
            foreach($file in ($required+$approved)){
                if($paths -notcontains $file){throw "Missing from NSIS installer: $file"}
            }
        } elseif($ReleaseTag){throw 'Install 7-Zip to verify release installer contents.'}
        Copy-Item .\DML-Setup.exe $dist
        New-Item "$dist\upgrade" -ItemType Directory -Force | Out-Null
        & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /define:QT_BRIDGE /win32icon:launcher.ico /resource:DML-Setup.exe,setup "/out:$dist\upgrade\NO-ModInstaller.exe" "$root\LauncherUpdate.cs" QtBridge.cs
        if($LASTEXITCODE){throw 'Compatibility launcher failed'}
        Copy-Item "$stage\*" $out -Recurse -Force
        if((Get-FileHash "$out\platforms\qwindows.dll").Hash -ne $expected){throw 'Output plugin mismatch'}
        Remove-Item $stage.FullName -Recurse -Force
    }
    if($Test){
        $p=Start-Process "$out\DML.exe" -ArgumentList '--test' -PassThru -Wait
        Get-Content "$env:TEMP\opencode\no-qt-test.log" -Encoding UTF8
        if($p.ExitCode){throw 'Tests failed'}
    }
} finally {
    $env:PATH=$oldPath
    Pop-Location
    Remove-Item -LiteralPath $work -Recurse -Force
}
