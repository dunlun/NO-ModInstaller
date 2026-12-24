param([string]$Repository = 'dunlun/NO-ModInstaller', [version]$Version = '1.1.1', [switch]$Test)
$ErrorActionPreference = 'Stop'
if ($Repository -and $Repository -notmatch '^[\w.-]+/[\w.-]+$') { throw 'Use owner/repo' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
Push-Location $PSScriptRoot
try {
    $out = New-Item dist -ItemType Directory -Force
    $pack = "NO-ModPack-$Version.zip"
    $stage = New-Item ([IO.Path]::Combine($env:TEMP,'opencode',[guid]::NewGuid().ToString())) -ItemType Directory -Force
    try {
        [IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path '../CNO-Extensions/CNO-Extensions-0.3.3-test.zip').Path,$stage.FullName)
        $gpd = New-Item "$stage/BepInEx/plugins/NO-GPD" -ItemType Directory
        [IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path '../NO-GPD/dist/NO-GPD-0.6.3-CNO-EVIL.zip').Path,$gpd.FullName)
        $aryx = New-Item "$stage/Profiles/Aryx" -ItemType Directory -Force
        [IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path '../NO-GPD/dist/NO-GPD-0.6.3-Aryx-CNO-EVIL.zip').Path,$aryx.FullName)
        if (Test-Path "dist/$pack") { Remove-Item "dist/$pack" }
        [IO.Compression.ZipFile]::CreateFromDirectory($stage.FullName,"$out\$pack")
    } finally { Remove-Item $stage.FullName -Recurse -Force }
    "$Version`n$Repository" | Set-Content dist/feed.txt -Encoding ASCII
    $argsCsc = @('/nologo','/codepage:65001','/optimize+','/platform:x64','/r:System.IO.Compression.dll','/r:System.Web.Extensions.dll',"/resource:dist\$pack,pack",'/resource:dist\feed.txt,feed','Launcher.cs','Profiles.cs','Language.cs')
    $argsCsc += 'QuickGuide.cs','Theme.cs','ModLibrary.cs','Inventory.cs','WindowLayout.cs'
    $argsCsc += 'PackManagement.cs','PackManager.cs'
    # Embed the same delta emblem in Explorer, the taskbar and the title bar.
    $image = New-Object Drawing.Bitmap 64,64
    $canvas = [Drawing.Graphics]::FromImage($image)
    $mint = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(89,229,197))
    $png = New-Object IO.MemoryStream
    $ico = [IO.BinaryWriter]::new([IO.File]::Create("$out\launcher.ico"))
    try {
        $canvas.SmoothingMode = 'AntiAlias'
        $canvas.Clear([Drawing.Color]::FromArgb(12,17,25))
        $canvas.TranslateTransform(2,5)
        $canvas.ScaleTransform(1.25,1.25)
        $canvas.FillPolygon($mint,[Drawing.Point[]]@('24,0','47,39','28,30','24,14','20,30','1,39'))
        $canvas.FillPolygon($mint,[Drawing.Point[]]@('24,26','30,43','24,40','18,43'))
        $image.Save($png,[Drawing.Imaging.ImageFormat]::Png)
        $ico.Write([byte[]](0,0,1,0,1,0,64,64,0,0,1,0,32,0))
        $ico.Write([int]$png.Length)
        $ico.Write([int]22)
        $ico.Write($png.ToArray())
    } finally {
        $ico.Dispose(); $png.Dispose(); $mint.Dispose(); $canvas.Dispose(); $image.Dispose()
    }
    $argsCsc += '/win32icon:dist\launcher.ico'
    $compiler = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $compiler /target:winexe /out:dist\NO-ModInstaller.exe @argsCsc
    if ($LASTEXITCODE) { throw 'Compile failed' }
    if ($Test) {
        & $compiler /main:Tests /out:dist\Tests.exe @argsCsc Tests.cs
        if ($LASTEXITCODE) { throw 'Test compile failed' }
        & .\dist\Tests.exe
        if ($LASTEXITCODE) { throw 'Tests failed' }
    }
} finally { Pop-Location }
