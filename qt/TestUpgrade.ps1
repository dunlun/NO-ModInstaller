param([Parameter(Mandatory=$true)][string]$Legacy)
$ErrorActionPreference='Stop'
if((Get-FileHash $Legacy).Hash -ne '3300f64037823214e834e2bfe4e7c5fb2e1c5ee98c52dd541db0f53a4331ffd3'){throw 'Expected public 1.5.0 EXE'}
$dist="$(Split-Path $PSScriptRoot)\dist"
$file="$dist\upgrade\NO-ModInstaller.exe"
$work=New-Item -ItemType Directory "$env:TEMP\opencode\upgrade-$([guid]::NewGuid().ToString('N'))"
$qt=New-Item -ItemType Directory "$work\Programs\DNL"
$installed=[Microsoft.Win32.Registry]::GetValue('HKEY_CURRENT_USER\Software\dunlun\DNL','InstallDir',$null)
Copy-Item $Legacy "$work\legacy.exe"
Copy-Item $file "$work\next.exe"
if((Get-Item $file).Length -gt 33554432){throw 'Too large for v1.5'}
$event=New-Object Threading.EventWaitHandle($false,[Threading.EventResetMode]::AutoReset,$work.Name)
Push-Location $work.FullName
try {
    $src=@'
using System;
using System.IO;
using System.Reflection;
using System.Threading;
[assembly:AssemblyVersion("0.9.1.0")]
class Test {
    [STAThread] static void Main() {
        string dir=Directory.GetCurrentDirectory();
        if(Path.GetFileName(Assembly.GetExecutingAssembly().Location)=="DNL.exe") {
            string path=Environment.GetEnvironmentVariable("NO_UPDATE_FOLDER");
            EventWaitHandle.OpenExisting(Path.GetFileName(path)).Set();
            return;
        }
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir);
        var type=Assembly.LoadFrom("legacy.exe").GetType("LauncherSwap");
        using(var stream=new MemoryStream(File.ReadAllBytes("next.exe")))
            type.GetMethod("Start",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{stream,"v0.9.1",dir});
    }
}
'@
    $src | Set-Content Test.cs -Encoding ASCII
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /out:Launcher.exe Test.cs
    if($LASTEXITCODE){throw 'Fixture build failed'}
    Copy-Item Launcher.exe "$qt\DNL.exe"
    if($installed){
        'Skipped v1.5.0 launcher swap: DNL installed on this account.'
    }else{
        $p=Start-Process .\Launcher.exe -Wait -PassThru -WorkingDirectory $work.FullName
        if($p.ExitCode -or !$event.WaitOne(12000) -or (Get-FileHash Launcher.exe).Hash -ne (Get-FileHash $file).Hash){throw 'Launcher swap failed'}
        'v1.5.0 handshake, EXE replacement, folder handoff and restart into Qt stand-in passed'
    }
    $stream=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($file)).GetManifestResourceStream('setup')
    if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash "$dist\NO-ModInstaller-Qt-Setup.exe").Hash){throw 'Embedded setup mismatch'}
    $stream.Dispose()
    $qt="$work\Custom folder\DNL"
    $p=Start-Process "$dist\NO-ModInstaller-Qt-Setup.exe" -ArgumentList "/S /D=$qt" -PassThru -Wait
    if($p.ExitCode -or (Get-FileHash "$qt\DNL.exe").Hash -ne (Get-FileHash "$dist\qt\DNL.exe").Hash){throw 'Setup failed'}
    $p=Start-Process "$qt\DNL.exe" -ArgumentList '--test' -PassThru -Wait
    if($p.ExitCode){throw 'Qt smoke test failed'}
    Copy-Item Launcher.exe "$qt\NO-ModInstaller-Qt.exe"
    $p=Start-Process "$dist\NO-ModInstaller-Qt-Setup.exe" -ArgumentList "/S /D=$qt" -PassThru -Wait
    if($p.ExitCode -or (Get-FileHash "$qt\NO-ModInstaller-Qt.exe").Hash -ne (Get-FileHash "$qt\DNL.exe").Hash){throw 'Legacy shortcut update failed'}
    'Embedded setup verified; isolated install and Qt smoke test passed'
} finally {
    Pop-Location
    $event.Dispose()
    Remove-Item $work.FullName -Recurse -Force
}
