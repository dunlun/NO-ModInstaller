Write-Host "Compiling DML $displayVersion"
tar.exe -xf "$ToolsRoot\downloads\miniz-3.1.2.zip" miniz.c miniz.h LICENSE
if($LASTEXITCODE){throw 'miniz extraction failed'}
foreach($pattern in '*.cpp','*.h','*.qml','*.svg','app.qrc','launcher.pro','launcher.rc','versions.json','setup.nsi','NOTICES.txt'){
    Copy-Item "$qt\$pattern" .
}
Copy-Item "$root\catalog.json","$root\dunlun.json" .
@"
#pragma once
#define DML_VERSION_NUMBERS $($version.Replace('.',',')),0
#define DML_FILE_VERSION "$version.0"
#define DML_DISPLAY_VERSION "$displayVersion"
#ifndef RC_INVOKED
namespace Build {
constexpr auto version="$version";
constexpr auto display=DML_DISPLAY_VERSION;
constexpr auto channel="$channel";
}
#endif
"@ | Set-Content BuildVersion.h -Encoding ASCII
g++ -std=c++17 -O2 icon.cpp "-I$sdk\include" "-I$sdk\include\QtCore" "-I$sdk\include\QtGui" "-I$sdk\include\QtSvg" "-L$sdk\lib" -lQt6Svg -lQt6Gui -lQt6Core -o render-icon.exe
if($LASTEXITCODE){throw 'Icon tool build failed'}
& .\render-icon.exe jet-icon.svg launcher.ico
if($LASTEXITCODE){throw 'Launcher icon failed'}
Copy-Item launcher.ico setup.ico
qmake launcher.pro
if($LASTEXITCODE){throw 'qmake failed'}
mingw32-make -s -j4
if($LASTEXITCODE){throw 'Compilation failed'}
Copy-Item release\DML.exe $stage
$metadata=(Get-Item "$stage\DML.exe").VersionInfo
if($metadata.FileVersion -ne "$version.0" -or $metadata.ProductVersion -ne $displayVersion){
    throw 'Windows executable version does not match the build manifest'
}
New-Item "$stage\translations" -ItemType Directory | Out-Null
foreach($ts in Get-ChildItem "$qt\translations\dml_*.ts"){
    lrelease -nounfinished -fail-on-invalid $ts.FullName -qm "$stage\translations\$($ts.BaseName).qm"
    if($LASTEXITCODE){throw "Translation compilation failed: $($ts.Name)"}
}
