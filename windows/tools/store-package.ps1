# Builds the Microsoft Store upload: one .msixbundle with x64 and arm64, unsigned (the Store signs it).
#   pwsh windows/tools/store-package.ps1 -Name <Package/Identity/Name> -Publisher "CN=..." -PublisherDisplayName "..." [-Version 1.0.3.0]
# The three identity values come from Partner Center › the app › Product identity. Given, they are written
# into Package.appxmanifest (commit that change); left out, the manifest's current values are used.
param([string]$Name, [string]$Publisher, [string]$PublisherDisplayName, [string]$Version)
$ErrorActionPreference = "Stop"
$root = Resolve-Path "$PSScriptRoot\..\.."
$proj = Join-Path $root "windows\Svitlograph\Svitlograph.csproj"
$manifest = Join-Path $root "windows\Svitlograph\Package.appxmanifest"
$out = Join-Path $root "release\store"
$kit = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin\10.*\x64\makeappx.exe" | Sort-Object FullName | Select-Object -Last 1

[xml]$m = Get-Content $manifest -Raw
$ns = @{ p = "http://schemas.microsoft.com/appx/manifest/foundation/windows10" }
$id = (Select-Xml -Xml $m -XPath "/p:Package/p:Identity" -Namespace $ns).Node
$pdn = (Select-Xml -Xml $m -XPath "/p:Package/p:Properties/p:PublisherDisplayName" -Namespace $ns).Node
$text = [IO.File]::ReadAllText($manifest)
function Set-Attr($old, $new) { if ($new -and $old -ne $new) { $script:text = $script:text.Replace($old, $new) } }
if ($Name) { Set-Attr "Name=`"$($id.Name)`"" "Name=`"$Name`"" }
if ($Publisher) { Set-Attr "Publisher=`"$($id.Publisher)`"" "Publisher=`"$Publisher`"" }
if ($Version) { Set-Attr "Version=`"$($id.Version)`"" "Version=`"$Version`"" }
if ($PublisherDisplayName) { Set-Attr "<PublisherDisplayName>$($pdn.InnerText)</PublisherDisplayName>" "<PublisherDisplayName>$PublisherDisplayName</PublisherDisplayName>" }
[IO.File]::WriteAllText($manifest, $text, (New-Object Text.UTF8Encoding $false))
[xml]$m = $text
$id = (Select-Xml -Xml $m -XPath "/p:Package/p:Identity" -Namespace $ns).Node
"identity: $($id.Name) | $($id.Publisher) | $($id.Version)"

# Clear only build output: release\store\screenshots holds the Store listing images.
foreach ($d in "build", "obj", "packages", "bundle") { if (Test-Path "$out\$d") { Remove-Item "$out\$d" -Recurse -Force } }
Get-ChildItem $out -Filter *.msixbundle -ErrorAction SilentlyContinue | Remove-Item -Force
New-Item -ItemType Directory -Force "$out\bundle" | Out-Null
foreach ($plat in "x64", "ARM64") {
    $rid = if ($plat -eq "x64") { "win-x64" } else { "win-arm64" }
    # Built apart from bin\ and obj\, which the dev build runs (and is registered) from.
    # Self-contained: Store users have no .NET runtime installed (the Windows App SDK runtime
    # does come from the Store as a framework package).
    dotnet build $proj -c Release -p:Platform=$plat -p:RuntimeIdentifier=$rid -p:SelfContained=true `
        -p:OutputPath="$out\build\$plat\" -p:IntermediateOutputPath="$out\obj\$plat\" -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=false `
        -p:UapAppxPackageBuildMode=StoreUpload -p:AppxBundle=Never -p:AppxPackageDir="$out\packages\" -v q -nologo |
        Select-String -Pattern "error|Build succeeded" | Sort-Object -Unique
    if ($LASTEXITCODE -ne 0) { throw "build failed for $plat" }
    $msix = Get-ChildItem "$out\packages" -Recurse -Filter "*_$($plat.ToLower())*.msix" | Where-Object Name -notlike "*.appxsym*" | Select-Object -First 1
    if (-not $msix) { $msix = Get-ChildItem "$out\packages" -Recurse -Filter "*_$plat*.msix" | Select-Object -First 1 }
    Copy-Item $msix.FullName "$out\bundle\"
}
$bundle = Join-Path $out "Svitlograph_$($id.Version)_x64_arm64.msixbundle"
& $kit.FullName bundle /d "$out\bundle" /p $bundle /bv $id.Version /o | Select-String "succeeded|error"
Get-Item $bundle | Select-Object Name, @{ n = "MB"; e = { [math]::Round($_.Length / 1MB, 1) } }
