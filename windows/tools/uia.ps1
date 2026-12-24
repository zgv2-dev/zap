# UI Automation helper for testing (Windows PowerShell 5.1):
#   powershell -File uia.ps1 list  "<window title>"
#   powershell -File uia.ps1 click "<window title>" "<element name>"
#   powershell -File uia.ps1 type  "<window title>" "<element name>" "<text>"
#   powershell -File uia.ps1 toggle "<window title>" "<element name>"
param([string]$Cmd, [string]$Window, [string]$Name = "", [string]$Text = "")
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$A = [System.Windows.Automation.AutomationElement]
$root = $A::RootElement
$cond = New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $Window)
$win = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $cond)
if (-not $win) { Write-Error "window not found: $Window"; exit 1 }

function Find([string]$n) {
  $c = New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $n)
  $all = $win.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c)
  $e = $null
  foreach ($x in $all) { if ($x.Current.ControlType.ProgrammaticName -ne "ControlType.Text") { $e = $x; break } }
  if (-not $e -and $all.Count -gt 0) { $e = $all[0] }
  if (-not $e) { Write-Error "element not found: $n"; exit 2 }
  return $e
}

switch ($Cmd) {
  "list" {
    $all = $win.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($e in $all) {
      $nm = $e.Current.Name; if (-not $nm) { continue }
      "{0} | {1} | {2}" -f $e.Current.ControlType.ProgrammaticName.Replace("ControlType.", ""), $nm, $e.Current.AutomationId
    }
  }
  "click" {
    $e = Find $Name
    $p = $null
    if ($e.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$p)) { $p.Invoke(); "invoked $Name" }
    elseif ($e.TryGetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern, [ref]$p)) { $p.Select(); "selected $Name" }
    elseif ($e.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$p)) { $p.Toggle(); "toggled $Name" }
    else { Write-Error "no invoke pattern: $Name"; exit 3 }
  }
  "toggle" {
    $e = Find $Name; $p = $null
    $e.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$p) | Out-Null; $p.Toggle(); "toggled $Name -> $($p.Current.ToggleState)"
  }
  "type" {
    $e = Find $Name; $p = $null
    $e.SetFocus()
    if ($e.TryGetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern, [ref]$p)) { $p.SetValue($Text); "set $Name = $Text" }
    else { Write-Error "no value pattern: $Name"; exit 3 }
  }
  "expand" {
    $e = Find $Name; $p = $null
    $e.TryGetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern, [ref]$p) | Out-Null; $p.Expand(); "expanded $Name"
  }
}
