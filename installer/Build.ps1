param([string]$Wix = "wix", [string]$ReleaseRepository = "", [string]$MinecraftClientId = "")
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/Launcher/LauncherLab.csproj'
$version = ([xml](Get-Content -Raw -LiteralPath $project)).Project.PropertyGroup.Version
if (([xml](Get-Content -Raw -LiteralPath "$PSScriptRoot/Launcher.wxs")).Wix.Package.Version -ne $version) { throw 'MSI version mismatch' }
$work = Join-Path $root ("out/" + $version + "-" + [guid]::NewGuid().ToString("N").Substring(0,8))
$payload = Join-Path $work 'publish'
New-Item $payload -ItemType Directory -Force | Out-Null
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None "-p:ReleaseRepository=$ReleaseRepository" "-p:MinecraftClientId=$MinecraftClientId" -o $payload
if ($LASTEXITCODE) { throw 'Publish failed' }
Copy-Item "$PSScriptRoot/ThirdParty.txt" $payload -Force
Copy-Item "$root/README.md" "$payload/README.txt"
$target = Join-Path $work "8to1-Setup-$version-x64.msi"
Push-Location $PSScriptRoot
try {
    & $Wix build Launcher.wxs -arch x64 -d "Payload=$payload" -intermediateFolder "$work/obj" -o $target
    if ($LASTEXITCODE) { throw 'WiX failed' }
} finally { Pop-Location }
Get-FileHash -LiteralPath $target
