param([Parameter(Mandatory)][string]$JdkBin)
$ErrorActionPreference='Stop'
$root=Join-Path $env:TEMP ([guid]::NewGuid().ToString("N"))
foreach($name in 'Fabric','Forge','Forge8','Forge7','Neo'){
    if($env:BUILD_ONLY_NEO -eq '1' -and $name -ne 'Neo'){continue}
    $dest=Join-Path $root $name
    $code=Join-Path $dest 'classes'
    $meta=Join-Path $dest 'meta'
    New-Item "$meta/META-INF" -ItemType Directory -Force|Out-Null
    # Compile-time declarations only. The loader supplies these types.
    $api=if($name -eq 'Forge7'){'cpw.mods.fml.common'}elseif($name -eq 'Neo'){'net.neoforged.fml.common'}else{'net.minecraftforge.fml.common'}
    $entry='package eighttoone.lan; '
    $stub="$dest/Mod.java"
    if($name -eq 'Fabric'){
        $stub="$dest/ClientModInitializer.java"
        'package net.fabricmc.api; public interface ClientModInitializer { void onInitializeClient(); }'|Set-Content $stub -Encoding ascii
        $entry+='public final class Entry implements net.fabricmc.api.ClientModInitializer {public void onInitializeClient(){Invite.start();}}'
        '{"schemaVersion":1,"id":"eighttooneinvite","version":"2.0.0","name":"8to1 Invite","environment":"client","entrypoints":{"client":["eighttoone.lan.Entry"]}}'|Set-Content "$meta/fabric.mod.json" -Encoding ascii
    }else{
        ("package $api; "+'import java.lang.annotation.*; @Retention(RetentionPolicy.RUNTIME) public @interface Mod { String value() default ""; String modid() default ""; String name() default ""; String version() default ""; String acceptableRemoteVersions() default ""; }')|Set-Content $stub -Encoding ascii
        $entry+="import $api.Mod; "
        if($name -in 'Forge','Neo'){
            $entry+='@Mod("eighttooneinvite") '
            @'
modLoader="javafml"
loaderVersion="[1,)"
license="GPL-3.0-only"
[[mods]]
modId="eighttooneinvite"
version="2.0.0"
displayName="8to1 Invite"
displayTest="IGNORE_ALL_VERSION"
description="Open a local world after accepting an 8to1 invitation."
'@|Set-Content "$meta/META-INF/mods.toml" -Encoding ascii
        }else{
            $entry+='@Mod(modid="eighttooneinvite",name="8to1 Invite",version="2.0.0",acceptableRemoteVersions="*") '
        }
        if($name -eq 'Neo'){Rename-Item -LiteralPath "$meta/META-INF/mods.toml" -NewName 'neoforge.mods.toml'}
        $entry+='public final class Entry {public Entry(){'
        if($name -eq 'Forge7'){$entry+='Invite.registerTick();'}
        $entry+='Invite.start();}}'
    }
    $entry|Set-Content "$dest/Entry.java" -Encoding ascii
    & "$JdkBin/javac.exe" --release 8 -Xlint:-options -proc:none -d $code $stub "$dest/Entry.java" "$PSScriptRoot/Invite.java"
    if($LASTEXITCODE){throw "javac $name"}
    & "$JdkBin/jar.exe" cf "$PSScriptRoot/Lan$name.jar" -C $code eighttoone -C $meta .
    if($LASTEXITCODE){throw "jar $name"}
}
