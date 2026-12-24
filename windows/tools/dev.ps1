# Dev loop: quit the running app, build, (re-)register the loose package, start it.
#   pwsh windows/tools/dev.ps1 [-Config Debug|Release] [-NoStart] [-Register]
param([string]$Config = "Debug", [switch]$NoStart, [switch]$Register)
$proj = Resolve-Path "$PSScriptRoot\..\Svitlograph\Svitlograph.csproj"
Get-Process Svitlograph -ErrorAction SilentlyContinue | ForEach-Object {
    try { svitlograph.exe --cmd quit } catch { }
    Start-Sleep -Milliseconds 1500
    if (-not $_.HasExited) { Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue }
}
Start-Sleep -Milliseconds 500
dotnet build $proj -c $Config -p:Platform=x64 -v q -nologo 2>&1 | Select-String -Pattern "error|warn|Build succeeded" | Sort-Object -Unique
if ($LASTEXITCODE -ne 0) { exit 1 }
$out = Join-Path (Split-Path $proj) "bin\x64\$Config\net10.0-windows10.0.26100.0\win-x64"
$pkg = Get-AppxPackage dev.zgv2.zap
if ($Register -or -not $pkg -or $pkg.InstallLocation -ne $out) {
    Add-AppxPackage -Register (Join-Path $out "AppxManifest.xml") -ForceUpdateFromAnyVersion
    "registered $out"
}
if (-not $NoStart) {
    $pfn = (Get-AppxPackage dev.zgv2.zap).PackageFamilyName
    Start-Process "shell:AppsFolder\$pfn!App"
    "started"
}
