#requires -Version 5.1
[CmdletBinding(DefaultParameterSetName='Build')]
param(
    [Parameter(ParameterSetName='Build')][ValidateSet('All','Installer','Portable')][string]$Package='All',
    [Parameter(ParameterSetName='Compile',Mandatory)][switch]$BuildOnly,
    [Parameter(ParameterSetName='Setup',Mandatory)][switch]$SetupOnly,
    [Parameter(ParameterSetName='Clean',Mandatory)][switch]$Clean,
    [Parameter(ParameterSetName='Reset',Mandatory)][switch]$CleanAll,
    [Parameter(ParameterSetName='Build')][string]$ReleaseTag,
    [Parameter(ParameterSetName='Build')][Parameter(ParameterSetName='Compile')][switch]$Test,
    [Parameter(ParameterSetName='Build')][Parameter(ParameterSetName='Compile')][switch]$SmokeOnly,
    [switch]$Offline,
    [switch]$StockPlatformPlugin,
    [string]$ToolsRoot
)
$ErrorActionPreference='Stop'
if($SmokeOnly -and (!$Test -or $ReleaseTag)){throw 'Use -SmokeOnly with -Test on non-release builds.'}
$root=$PSScriptRoot
if(!$ToolsRoot){$ToolsRoot="$root\.build"}
$qt="$root\qt"
$dist="$root\dist"
if($StockPlatformPlugin){$dist="$dist\stock"}
$ToolsRoot=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ToolsRoot)
if($Clean -or $CleanAll){
    if($ToolsRoot -ne "$root\.build"){throw 'Clean only operates on the repository .build directory.'}
    $targets=if($CleanAll){'.build'}else{'.build\work','.build\logs'}
    foreach($path in $targets){
        if(Test-Path -LiteralPath "$root\$path"){Remove-Item -LiteralPath "$root\$path" -Recurse -Force}
    }
    return
}
. "$root\build\Version.ps1"
New-Item $ToolsRoot,"$ToolsRoot\logs" -ItemType Directory -Force | Out-Null
$oldPath=$env:PATH
$drive=$null
$work=$null
Start-Transcript -Path "$ToolsRoot\logs\build.log" -Force | Out-Null
try {
    # qmake's private-header build and MinGW make need short, space-free paths.
    if($ToolsRoot.Length -gt 48 -or $ToolsRoot -match '[^a-zA-Z0-9:\\._-]'){
        foreach($n in 90..68){
            $letter=[char]$n
            if(Get-PSDrive -Name $letter -ErrorAction SilentlyContinue){continue}
            subst.exe "${letter}:" $ToolsRoot
            if(!$LASTEXITCODE){$drive="${letter}:";break}
        }
        if(!$drive){throw 'No free drive letter for build tools. Pass a short -ToolsRoot path.'}
        $ToolsRoot=$drive
    }
    $tools=& "$root\build\Environment.ps1" -ToolsRoot "$ToolsRoot\." -Offline:$Offline
    $sdk=$tools.Sdk
    $mingw=$tools.Mingw
    $nsis=$tools.Nsis
    $sevenZip=$tools.SevenZip
    $env:PATH="$sdk\bin;$mingw\bin;$oldPath"
    if($StockPlatformPlugin){
        $file="$sdk\plugins\platforms\qwindows.dll"
        $plugin=[pscustomobject]@{Path=$file;Hash=(Get-FileHash $file).Hash}
    }else{
        $plugin=& "$qt\platform-plugin\build.ps1" -ToolsRoot "$ToolsRoot\." -Sdk $sdk -Mingw $mingw
    }
    if($SetupOnly){return}
    $work="$ToolsRoot\work\$([guid]::NewGuid().ToString('N').Substring(0,10))"
    $stage="$work\runtime"
    New-Item $stage,$dist -ItemType Directory -Force | Out-Null
    Push-Location $work
    try {
        . "$root\build\Compile.ps1"
        . "$root\build\Deploy.ps1"
        if(!$BuildOnly){. "$root\build\Package.ps1"}
        # Test against the deployed runtime, without the SDK masking missing DLLs.
        $env:PATH=$oldPath
        if($Test){. "$root\build\Test.ps1"}
        $out="$dist\qt"
        if(Test-Path $out){Remove-Item -LiteralPath $out -Recurse -Force}
        Copy-Item $stage $out -Recurse
        if(!$BuildOnly){
            foreach($file in $artifacts+@('SHA256SUMS.txt')){Copy-Item $file $dist -Force}
        }
        Write-Host "DML $displayVersion built in $dist"
    } finally {Pop-Location}
} finally {
    $env:PATH=$oldPath
    if($work -and (Test-Path $work)){Remove-Item -LiteralPath $work -Recurse -Force}
    if($drive){subst.exe $drive /D}
    Stop-Transcript | Out-Null
}
