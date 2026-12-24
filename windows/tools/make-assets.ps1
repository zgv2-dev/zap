# Makes the package images from the phones' app icon (ios/App/Assets.xcassets/AppIcon.appiconset/AppIcon.png).
# Run from anywhere: pwsh windows/tools/make-assets.ps1
Add-Type -AssemblyName System.Drawing
$root = Resolve-Path "$PSScriptRoot\..\.."
$src = Join-Path $root "ios\App\Assets.xcassets\AppIcon.appiconset\AppIcon.png"
$out = Join-Path $root "windows\Svitlograph\Assets"
New-Item -ItemType Directory -Force $out | Out-Null
$icon = [System.Drawing.Image]::FromFile($src)

function Save-Png([int]$w, [int]$h, [string]$name, [double]$fill = 1.0, [switch]$Rounded) {
    $bmp = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $s = [Math]::Min($w, $h) * $fill
    $x = ($w - $s) / 2; $y = ($h - $s) / 2
    if ($Rounded) {
        $r = $s * 0.22
        $p = New-Object System.Drawing.Drawing2D.GraphicsPath
        $p.AddArc($x, $y, 2*$r, 2*$r, 180, 90); $p.AddArc($x+$s-2*$r, $y, 2*$r, 2*$r, 270, 90)
        $p.AddArc($x+$s-2*$r, $y+$s-2*$r, 2*$r, 2*$r, 0, 90); $p.AddArc($x, $y+$s-2*$r, 2*$r, 2*$r, 90, 90); $p.CloseFigure()
        $g.SetClip($p)
    }
    $g.DrawImage($icon, [single]$x, [single]$y, [single]$s, [single]$s)
    $g.Dispose()
    $bmp.Save((Join-Path $out $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

# Every scale and target size Windows asks for, so Start, search, the taskbar, Alt+Tab, Settings,
# notifications and the Widgets picker each find a sharp icon. Old unqualified files are removed:
# MRT cannot have both "X.png" and "X.scale-100.png".
Get-ChildItem $out -Filter *.png | Where-Object Name -ne "WidgetScreenshot.png" | Remove-Item
foreach ($sc in 100, 125, 150, 200, 400) {
    $k = $sc / 100
    Save-Png ([int](150*$k)) ([int](150*$k)) "Square150x150Logo.scale-$sc.png" 0.8 -Rounded
    Save-Png ([int](44*$k)) ([int](44*$k)) "Square44x44Logo.scale-$sc.png" 1.0 -Rounded
    Save-Png ([int](310*$k)) ([int](150*$k)) "Wide310x150Logo.scale-$sc.png" 0.8 -Rounded
    Save-Png ([int](50*$k)) ([int](50*$k)) "StoreLogo.scale-$sc.png" 1.0 -Rounded
}
foreach ($ts in 16, 20, 24, 30, 32, 36, 40, 44, 48, 60, 64, 72, 80, 96, 256) {
    Save-Png $ts $ts "Square44x44Logo.targetsize-$ts.png" 1.0 -Rounded
    Save-Png $ts $ts "Square44x44Logo.targetsize-${ts}_altform-unplated.png" 1.0 -Rounded
    Save-Png $ts $ts "Square44x44Logo.targetsize-${ts}_altform-lightunplated.png" 1.0 -Rounded
}
# The Widgets picker preview (WidgetScreenshot.png) is a real screenshot of the small widget: not made here.
# app.ico: PNG-compressed entries
$sizes = 16, 24, 32, 48, 64, 256
$pngs = foreach ($z in $sizes) {
    $tmp = Join-Path $env:TEMP "svitlo-ico-$z.png"
    $bmp = New-Object System.Drawing.Bitmap $z, $z, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'; $g.SmoothingMode = 'AntiAlias'
    $r = $z * 0.22; $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc(0, 0, 2*$r, 2*$r, 180, 90); $p.AddArc($z-2*$r, 0, 2*$r, 2*$r, 270, 90)
    $p.AddArc($z-2*$r, $z-2*$r, 2*$r, 2*$r, 0, 90); $p.AddArc(0, $z-2*$r, 2*$r, 2*$r, 90, 90); $p.CloseFigure(); $g.SetClip($p)
    $g.DrawImage($icon, 0, 0, $z, $z); $g.Dispose()
    $bmp.Save($tmp, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    ,[System.IO.File]::ReadAllBytes($tmp)
    Remove-Item $tmp
}
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $ms
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $z = $sizes[$i]; $b = if ($z -ge 256) { 0 } else { $z }
    $bw.Write([byte]$b); $bw.Write([byte]$b); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$pngs[$i].Length); $bw.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
[System.IO.File]::WriteAllBytes((Join-Path $out "app.ico"), $ms.ToArray())
$icon.Dispose()
Get-ChildItem $out | Select-Object Name, Length
