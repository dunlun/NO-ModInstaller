function Invoke-LauncherTest([string]$Exe,[string[]]$Arguments){
    Write-Host "Testing $Exe $Arguments"
    $process=Start-Process $Exe -ArgumentList $Arguments -PassThru -WorkingDirectory (Split-Path $Exe)
    if(!$process.WaitForExit(600000)){
        $process.Kill()
        throw "Timed out: $Exe"
    }
    $log="$env:TEMP\opencode\no-qt-test.log"
    if(Test-Path $log){Get-Content $log -Encoding UTF8}
    if($process.ExitCode){throw "Test failed: $Exe ($($process.ExitCode))"}
}
Invoke-LauncherTest "$stage\DML.exe" '--smoke-test'
if(!$BuildOnly -and $Package -in 'All','Installer'){
    & "$qt\TestUpgrade.ps1" -Installer "$work\DML-Setup.exe" -Runtime $stage -Workspace $work
}
if(!$BuildOnly -and $Package -in 'All','Portable'){
    $portable="$work\portable test"
    [IO.Compression.ZipFile]::ExtractToDirectory("$work\DML-Portable.zip",$portable)
    foreach($file in $runtimeFiles){
        if((Get-FileHash -LiteralPath "$portable\$file").Hash -ne (Get-FileHash -LiteralPath "$stage\$file").Hash){
            throw "Unexpected portable file: $file"
        }
    }
    Invoke-LauncherTest "$portable\DML.exe" @('--smoke-test','--portable')
    if(!(Test-Path "$portable\data\settings.ini")){throw 'Missing portable preferences'}
    Move-Item $portable "$work\moved"
    Invoke-LauncherTest "$work\moved\DML.exe" @('--smoke-test','--portable','--relocated')
}
if(!$Offline -and !$SmokeOnly){Invoke-LauncherTest "$stage\DML.exe" '--test'}
