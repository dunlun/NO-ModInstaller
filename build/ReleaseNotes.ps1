param([string]$ReleaseTag)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$version=(Get-Content "$root\version.json" -Raw | ConvertFrom-Json).version
$commit=git -C $root rev-parse HEAD
if($LASTEXITCODE){throw 'Cannot determine release commit'}
$ref=$commit
if($ReleaseTag){
    if($ReleaseTag -cne "v$version"){throw 'Mismatched release notes'}
    $ref=$ReleaseTag
}
$notes="$root\docs\releases\$version.md"
if(Test-Path $notes){$body=Get-Content $notes -Raw -Encoding UTF8}
elseif($ReleaseTag){throw "Missing release notes: $notes"}
else{$body="Development preview $version"}
$dist="$root\dist"
$sums=foreach($name in 'DML-Setup.exe','DML-Portable.zip'){
    (Get-FileHash "$dist\$name").Hash.ToLowerInvariant()+'  '+$name
}
if(Compare-Object $sums (Get-Content "$dist\SHA256SUMS.txt")){throw 'Artifact checksum mismatch'}
$repo='https://github.com/dunlun/NO-ModInstaller'
$text=@"
$body

### Windows x64

- **DML-Setup.exe**: run the per-user installer.
- **DML-Portable.zip**: extract to a writable folder and run DML.exe. Close DML before extracting an update. Keep your data directory.

### SHA-256

    $($sums[0])
    $($sums[1])

Source: [$commit]($repo/commit/$commit)

Qt 6.11.3 (LGPLv3): [Qt sources](https://download.qt.io/archive/qt/6.11/6.11.3/submodules/)
(qtbase, qtdeclarative, qtsvg) and [modified Windows plugin and build instructions]($repo/tree/$ref/qt/platform-plugin).
Both distributions include the plugin source and license texts in the licenses directory.
"@
[IO.File]::WriteAllText("$dist\ReleaseNotes.md",$text)
