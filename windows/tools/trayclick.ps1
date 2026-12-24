# Real mouse click on Світлограф's tray icon: trayclick.ps1 left|right|hover|rect
param([string]$Button = "left")
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class T {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] public struct NII { public int cb; public IntPtr h; public int id; public Guid g; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowW(string c, string n);
  [DllImport("shell32.dll")] public static extern int Shell_NotifyIconGetRect(ref NII id, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(int f, int x, int y, int d, IntPtr e);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
"@
[T]::SetProcessDPIAware() | Out-Null
$h = [T]::FindWindowW("SvitlographTray", [NullString]::Value)
if ($h -eq [IntPtr]::Zero) { Write-Error "tray window not found"; exit 1 }
$id = New-Object T+NII; $id.cb = [Runtime.InteropServices.Marshal]::SizeOf($id); $id.h = $h; $id.id = 1
$r = New-Object T+RECT
$hr = [T]::Shell_NotifyIconGetRect([ref]$id, [ref]$r)
if ($hr -ne 0) { Write-Error ("icon rect failed 0x{0:X}" -f $hr); exit 2 }
$x = [int](($r.L + $r.R) / 2); $y = [int](($r.T + $r.B) / 2)
if ($Button -eq "rect") { "$($r.L),$($r.T),$($r.R),$($r.B)"; exit 0 }
[T]::SetCursorPos($x, $y) | Out-Null
Start-Sleep -Milliseconds 300
switch ($Button) {
  "left"  { [T]::mouse_event(0x02, 0, 0, 0, [IntPtr]::Zero); [T]::mouse_event(0x04, 0, 0, 0, [IntPtr]::Zero) }
  "right" { [T]::mouse_event(0x08, 0, 0, 0, [IntPtr]::Zero); [T]::mouse_event(0x10, 0, 0, 0, [IntPtr]::Zero) }
  "hover" { Start-Sleep -Milliseconds 1500 }
}
"$Button at $x,$y"
