# Focus an element (by window title + element name) and type keys with SendKeys: keys.ps1 "<window>" "<element>" "<keys>"
param([string]$Window, [string]$Name, [string]$Keys)
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
$A = [System.Windows.Automation.AutomationElement]
$win = $A::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children,
  (New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $Window)))
if (-not $win) { Write-Error "window not found"; exit 1 }
if ($Name) {
  $all = $win.FindAll([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $Name)))
  $e = $null
  foreach ($x in $all) { if ($x.Current.IsKeyboardFocusable) { $e = $x; break } }
  if (-not $e) { Write-Error "element not found"; exit 2 }
  $e.SetFocus()
  Start-Sleep -Milliseconds 200
}
[System.Windows.Forms.SendKeys]::SendWait($Keys)
"sent"
