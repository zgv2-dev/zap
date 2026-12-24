# Opens the tray overflow (the icon is hidden there by default) and clicks Світлограф's icon: overflowclick.ps1 left|right|hover
param([string]$Button = "left", [int]$ChevronX = 24, [int]$ChevronY = 846)
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class O {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] public struct NII { public int cb; public IntPtr h; public int id; public Guid g; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowW(string c, string n);
  [DllImport("shell32.dll")] public static extern int Shell_NotifyIconGetRect(ref NII id, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(int f, int x, int y, int d, IntPtr e);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
"@
[O]::SetProcessDPIAware() | Out-Null
function Click($x, $y, $b) {
  [O]::SetCursorPos($x, $y) | Out-Null; Start-Sleep -Milliseconds 120
  if ($b -eq "right") { [O]::mouse_event(0x08,0,0,0,[IntPtr]::Zero); [O]::mouse_event(0x10,0,0,0,[IntPtr]::Zero) }
  elseif ($b -eq "left") { [O]::mouse_event(0x02,0,0,0,[IntPtr]::Zero); [O]::mouse_event(0x04,0,0,0,[IntPtr]::Zero) }
}
$h = [O]::FindWindowW("SvitlographTray", [NullString]::Value)
$id = New-Object O+NII; $id.cb = [Runtime.InteropServices.Marshal]::SizeOf($id); $id.h = $h; $id.id = 1
$r = New-Object O+RECT
[O]::Shell_NotifyIconGetRect([ref]$id, [ref]$r) | Out-Null
if ($r.L -le $ChevronX -and $ChevronX -le $r.R -and $r.T -le $ChevronY -and $ChevronY -le $r.B) {
  Click $ChevronX $ChevronY "left"
  for ($i = 0; $i -lt 20; $i++) {
    Start-Sleep -Milliseconds 100
    [O]::Shell_NotifyIconGetRect([ref]$id, [ref]$r) | Out-Null
    if (-not ($r.L -le $ChevronX -and $ChevronX -le $r.R -and $r.T -le $ChevronY -and $ChevronY -le $r.B)) { break }
  }
  Start-Sleep -Milliseconds 300
}
$x = [int](($r.L + $r.R) / 2); $y = [int](($r.T + $r.B) / 2)
Click $x $y $Button
if ($Button -eq "hover") { Start-Sleep -Milliseconds 2000 }
"$Button at $x,$y (icon $($r.L),$($r.T),$($r.R),$($r.B))"
