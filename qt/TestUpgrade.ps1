param(
    [string]$Installer="$PSScriptRoot\..\dist\DML-Setup.exe",
    [string]$Runtime="$PSScriptRoot\..\dist\qt",
    [string]$Workspace="$PSScriptRoot\..\.build\work"
)
$ErrorActionPreference='Stop'
$expected=(Get-FileHash "$Runtime\DML.exe").Hash
$work=New-Item -ItemType Directory "$Workspace\upgrade-$([guid]::NewGuid().ToString('N'))" -Force
$qt="$work\Custom folder\DML"
$previous="$qt\NO-ModInstaller-Qt.exe"

function Install-DML {
    $p=Start-Process $Installer -ArgumentList "/S /D=$qt" -PassThru -Wait
    if($p.ExitCode -or (Get-FileHash "$qt\DML.exe").Hash -ne $expected){throw 'Setup failed'}
}

try {
    Install-DML
    if(Test-Path $previous){throw 'Unexpected earlier Qt executable on fresh install'}
    if(Test-Path "$qt\portable.flag"){throw 'Portable marker in installed runtime'}
    $p=Start-Process "$qt\DML.exe" -ArgumentList '--smoke-test' -PassThru -Wait
    if($p.ExitCode){throw 'Qt smoke test failed'}
    'Isolated install and Qt smoke test passed'

    # Simulate an earlier Qt installation with only the old shortcut target.
    Remove-Item "$qt\DML.exe"
    Set-Content -LiteralPath $previous -Value 'Earlier Qt executable' -Encoding ASCII
    Install-DML
    if((Get-FileHash $previous).Hash -ne $expected){throw 'Earlier Qt shortcut target was not updated'}
    'Earlier Qt executable replacement passed'
} finally {
    Remove-Item $work.FullName -Recurse -Force
}
