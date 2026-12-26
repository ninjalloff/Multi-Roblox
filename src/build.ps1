# Compile Multi-Roblox.exe avec le compilateur C# deja fourni par Windows
$ErrorActionPreference = 'Stop'
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$lib = Join-Path $PSScriptRoot 'lib'
$out = Join-Path (Split-Path $PSScriptRoot) 'Multi-Roblox.exe'
$ico = Join-Path $PSScriptRoot 'app.ico'

# Logo : une mosaique d'ecrans, dont un en lecture
Add-Type -AssemblyName System.Drawing
function New-RoundPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return , $p
}
function Get-LogoPng([int]$size) {
    $bmp = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($size / 64, $size / 64)
    $back = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point 0, 0), (New-Object Drawing.Point 64, 64), ([Drawing.Color]::FromArgb(92, 72, 255)), ([Drawing.Color]::FromArgb(0, 168, 255))
    $g.FillPath($back, (New-RoundPath 0 0 64 64 15))
    $soft = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(150, 255, 255, 255))
    $g.FillPath([Drawing.Brushes]::White, (New-RoundPath 11 12 42 24 5))
    $g.FillPath($soft, (New-RoundPath 11 40 19.5 13 4))
    $g.FillPath($soft, (New-RoundPath 33.5 40 19.5 13 4))
    $play = [Drawing.PointF[]]@((New-Object Drawing.PointF 28, 17.5), (New-Object Drawing.PointF 28, 30.5), (New-Object Drawing.PointF 39, 24))
    $g.FillPolygon((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(62, 92, 255))), $play)
    $g.Dispose()
    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    return , $ms.ToArray()
}
$logo = Join-Path $PSScriptRoot 'logo.png'
[IO.File]::WriteAllBytes($logo, (Get-LogoPng 256))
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
    (Join-Path $PSScriptRoot 'MultiRoblox.cs') (Join-Path $PSScriptRoot 'WindowGrid.cs') (Join-Path $PSScriptRoot 'Interface.cs') (Join-Path $PSScriptRoot 'RobloxSettings.cs') (Join-Path $PSScriptRoot 'Launcher.cs') (Join-Path $PSScriptRoot 'EventCloser.cs') (Join-Path $PSScriptRoot 'Lang.cs')
if ($LASTEXITCODE -ne 0) { throw 'Echec de la compilation' }
Get-Item $out | Select-Object Name, Length
