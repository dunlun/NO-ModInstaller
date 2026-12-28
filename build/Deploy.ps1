Add-Type -AssemblyName System.IO.Compression.FileSystem
function New-DistributionZip([string]$Directory,[string]$Archive,[switch]$Portable){
    # Windows PowerShell 5.1's CreateFromDirectory writes backslashes. ZIP names
    # must use forward slashes even when the archive was built on Windows.
    $zip=[IO.Compression.ZipFile]::Open($Archive,'Create')
    try {
        foreach($file in Get-ChildItem -LiteralPath $Directory -Recurse -File){
            $name=$file.FullName.Substring($Directory.Length+1).Replace('\','/')
            $null=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$name)
        }
        if($Portable){$null=$zip.CreateEntry('portable.flag')}
    } finally {$zip.Dispose()}
}

windeployqt --release --no-translations --qmldir . "$stage\DML.exe"
if($LASTEXITCODE){throw 'Deployment failed'}
Copy-Item $plugin.Path "$stage\platforms\qwindows.dll" -Force
if((Get-FileHash "$stage\platforms\qwindows.dll").Hash -ne $plugin.Hash){throw 'Platform plugin mismatch'}
Copy-Item LICENSE "$stage\miniz-LICENSE.txt"
Copy-Item NOTICES.txt $stage
New-Item "$stage\licenses" -ItemType Directory | Out-Null
Copy-Item "$mingw\licenses\gcc\COPYING*" "$stage\licenses"
Copy-Item "$qt\platform-plugin\LICENSES\*.txt","$qt\licenses\Qt-6.11-third-party.txt" "$stage\licenses"
$required=@('DML.exe','translations/dml_ru.qm','NOTICES.txt','miniz-LICENSE.txt',
    'licenses/GPL-3.0-only.txt','licenses/LGPL-3.0-only.txt','licenses/Qt-6.11-third-party.txt',
    'licenses/COPYING.RUNTIME','licenses/COPYING3','licenses/COPYING3.LIB')
if(!$StockPlatformPlugin){
    Copy-Item "$($plugin.Licenses)\*" "$stage\licenses" -Recurse
    Get-Content "$qt\platform-plugin\NOTICE.txt" | Add-Content "$stage\NOTICES.txt" -Encoding ASCII
    if($ReleaseTag){
        "https://github.com/dunlun/NO-ModInstaller/tree/$ReleaseTag/qt/platform-plugin" | Add-Content "$stage\NOTICES.txt" -Encoding ASCII
    }
    # Mirror the checkout layout so the bundled plugin can be rebuilt separately.
    $source="$work\qwindows-source"
    New-Item "$source\qt\platform-plugin","$source\build" -ItemType Directory -Force | Out-Null
    foreach($item in 'src','LICENSES','build.ps1','plugin.pro','NOTICE.txt','README.md','qt-6.11.3-caption-alpha.patch'){
        Copy-Item "$qt\platform-plugin\$item" "$source\qt\platform-plugin" -Recurse
    }
    Copy-Item "$root\build\Environment.ps1","$root\build\dependencies.json" "$source\build"
    Copy-Item $plugin.VulkanArchive $source
    New-DistributionZip $source "$stage\licenses\qwindows-source.zip"
    $required+=@('licenses/qwindows-source.zip','licenses/Vulkan-Headers.md','licenses/Vulkan-Headers/MIT.txt','licenses/Vulkan-Headers/Apache-2.0.txt')
}
foreach($file in $required){
    if(!(Get-Item -LiteralPath "$stage\$file").Length){throw "Missing or empty runtime file: $file"}
}
$approved=Get-Content "$qt\licenses\runtime-dlls.txt"
$runtimeFiles=Get-ChildItem $stage -Recurse -File | ForEach-Object {
    $_.FullName.Substring($stage.Length+1).Replace('\','/')
}
$delta=Compare-Object $approved @($runtimeFiles -like '*.dll')
if($delta){throw "Review Qt deployment and licensing before packaging: $($delta.InputObject -join ', ')"}
