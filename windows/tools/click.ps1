# Real mouse click at screen coordinates: click.ps1 <x> <y> [left|right|move]
param([int]$X, [int]$Y, [string]$Button = "left")
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class M {
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(int f, int x, int y, int d, IntPtr e);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
"@
[M]::SetProcessDPIAware() | Out-Null
[M]::SetCursorPos($X, $Y) | Out-Null
Start-Sleep -Milliseconds 250
switch ($Button) {
  "left"  { [M]::mouse_event(0x02, 0, 0, 0, [IntPtr]::Zero); [M]::mouse_event(0x04, 0, 0, 0, [IntPtr]::Zero) }
  "right" { [M]::mouse_event(0x08, 0, 0, 0, [IntPtr]::Zero); [M]::mouse_event(0x10, 0, 0, 0, [IntPtr]::Zero) }
}
"$Button $X,$Y"
