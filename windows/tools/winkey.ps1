# Presses Win+<key> (e.g. winkey.ps1 W opens the Widgets board).
param([string]$Key = "W")
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class K { [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte sc, int f, IntPtr e); }
"@
$vk = [byte][char]$Key.ToUpper()
[K]::keybd_event(0x5B, 0, 0, [IntPtr]::Zero); [K]::keybd_event($vk, 0, 0, [IntPtr]::Zero)
[K]::keybd_event($vk, 0, 2, [IntPtr]::Zero); [K]::keybd_event(0x5B, 0, 2, [IntPtr]::Zero)
