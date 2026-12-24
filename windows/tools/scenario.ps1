# Debug builds only: writes LocalState\debug.json, reloads, and captures the panel and the tray icon.
#   scenario.ps1 '{"scenario":"off"}' <out-prefix>      ('{}' clears every switch)
param([string]$Json = "{}", [string]$Out = "$env:TEMP\svitlo")
$pfn = (Get-AppxPackage dev.zgv2.zap).PackageFamilyName
$ls = "$env:LOCALAPPDATA\Packages\$pfn\LocalState"
Set-Content "$ls\debug.json" $Json -Encoding utf8
svitlograph.exe --cmd debug-reload
Start-Sleep -Milliseconds 1500
svitlograph.exe --cmd panel
Start-Sleep -Milliseconds 1500
& "$PSScriptRoot\shot.ps1" "$Out-panel.png" -Window "Світлограф"
# tray icon, magnified: the icon rect from the shell, captured from the screen
$r = (& "$PSScriptRoot\trayclick.ps1" rect) -split ","
if ([int]$r[0] -le 24 -and 24 -le [int]$r[2] -and [int]$r[1] -le 846 -and 846 -le [int]$r[3]) {
    # hidden in the overflow: open it to see the icon
    & "$PSScriptRoot\click.ps1" 24 846 | Out-Null; Start-Sleep -Milliseconds 900
    $r = (& "$PSScriptRoot\trayclick.ps1" rect) -split ","
    $closeOverflow = $true
}
if ($r.Count -eq 4) {
    Add-Type -AssemblyName System.Drawing
    $x = [int]$r[0]; $y = [int]$r[1]; $w = [int]$r[2] - $x; $h = [int]$r[3] - $y
    $b = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($b); $g.CopyFromScreen($x, $y, 0, 0, $b.Size)
    $z = New-Object System.Drawing.Bitmap ($w * 4), ($h * 4)
    $gz = [System.Drawing.Graphics]::FromImage($z); $gz.InterpolationMode = "NearestNeighbor"; $gz.DrawImage($b, 0, 0, $w * 4, $h * 4)
    $z.Save("$Out-tray.png"); "$Out-tray.png"
    if ($closeOverflow) { & "$PSScriptRoot\click.ps1" 24 846 | Out-Null }
}
