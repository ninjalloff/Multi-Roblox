# Compile Multi-Roblox.exe avec le compilateur C# deja fourni par Windows
$ErrorActionPreference = 'Stop'
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$lib = Join-Path $PSScriptRoot 'lib'
$out = Join-Path (Split-Path $PSScriptRoot) 'Multi-Roblox.exe'
$ico = Join-Path $PSScriptRoot 'app.ico'

# Icone : logo.png reduit a chaque taille utile
Add-Type -AssemblyName System.Drawing
$logo = Join-Path $PSScriptRoot 'logo.png'
$source = [Drawing.Image]::FromFile($logo)
function Get-LogoPng([int]$size) {
    $bmp = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($source, 0, 0, $size, $size)
    $g.Dispose()
    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    return , $ms.ToArray()
}
$sizes = 16, 24, 32, 48, 64, 256
$images = @{}
foreach ($s in $sizes) { $images[$s] = Get-LogoPng $s }
$w = New-Object IO.BinaryWriter ([IO.File]::Create($ico))
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
foreach ($s in $sizes) {
    $w.Write([byte]($s % 256)); $w.Write([byte]($s % 256)); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$images[$s].Length); $w.Write([uint32]$offset); $offset += $images[$s].Length
}
foreach ($s in $sizes) { $w.Write([byte[]]$images[$s]) }
$w.Close()
$source.Dispose()

# Un .exe ouvert ne peut pas etre ecrase, mais il peut etre renomme
if (Test-Path $out) {
    try { Remove-Item $out } catch { Move-Item $out ("$out." + (Get-Date -Format HHmmss) + '.old') }
}

& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$out" "/win32icon:$ico" `
    "/r:$lib\Microsoft.Web.WebView2.Core.dll" "/r:$lib\Microsoft.Web.WebView2.WinForms.dll" `
    /r:System.Net.Http.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    "/resource:$lib\Microsoft.Web.WebView2.Core.dll,Microsoft.Web.WebView2.Core.dll" `
    "/resource:$lib\Microsoft.Web.WebView2.WinForms.dll,Microsoft.Web.WebView2.WinForms.dll" `
    "/resource:$lib\WebView2Loader.dll,WebView2Loader.dll" `
    "/resource:$logo,logo.png" `
    (Join-Path $PSScriptRoot 'MultiRoblox.cs') (Join-Path $PSScriptRoot 'WindowGrid.cs') (Join-Path $PSScriptRoot 'Interface.cs') (Join-Path $PSScriptRoot 'RobloxSettings.cs') (Join-Path $PSScriptRoot 'Launcher.cs') (Join-Path $PSScriptRoot 'EventCloser.cs') (Join-Path $PSScriptRoot 'Lang.cs') (Join-Path $PSScriptRoot 'Security.cs') (Join-Path $PSScriptRoot 'Updates.cs')
if ($LASTEXITCODE -ne 0) { throw 'Echec de la compilation' }
Get-Item $out | Select-Object Name, Length
