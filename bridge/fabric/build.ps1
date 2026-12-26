param([Parameter(Mandatory)] [string]$JdkBin,[Parameter(Mandatory)] [string]$FabricLoader)
$ErrorActionPreference="Stop"
$classes=Join-Path $env:TEMP ([guid]::NewGuid().ToString("N"))
& "$JdkBin/javac.exe" --release 21 -proc:none -cp $FabricLoader -d $classes "$PSScriptRoot/WorldInvite.java"
if($LASTEXITCODE){throw "javac"}
& "$JdkBin/jar.exe" --create --file "$PSScriptRoot/../InviteFabric.jar" -C $classes . -C $PSScriptRoot fabric.mod.json
if($LASTEXITCODE){throw "jar"}
