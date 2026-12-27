#Requires -Version 7.0
# Build a local Windows preview. This script never creates a tag or uploads files.
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $project = 'src/AudioSwitch/AudioSwitch.csproj'
    $version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version
    $name = "AudioSwitch-$version-win-x64"
    $output = New-Item -ItemType Directory -Path "artifacts/$name-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
    $publish = Join-Path $output 'publish'
    $bundle = New-Item -ItemType Directory -Path (Join-Path $output 'bundle')

    dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -warnaserror -o $publish
    if ($LASTEXITCODE) { throw 'Publish failed' }

    Copy-Item "$publish/AudioSwitch.exe", 'LICENSE', 'docs/guide.md' -Destination $bundle
    $config = Get-Content 'src/AudioSwitch/bin/Release/net10.0-windows/win-x64/AudioSwitch.runtimeconfig.json' -Raw | ConvertFrom-Json
    $assets = Get-Content 'src/AudioSwitch/obj/project.assets.json' -Raw | ConvertFrom-Json
    $packages = $assets.project.restore.packagesPath
    $frameworks = $config.runtimeOptions.includedFrameworks
    if ($frameworks.Count -ne 2) { throw 'Review the included runtime licenses' }
    foreach ($framework in $frameworks) {
        $pack = Join-Path $packages "$($framework.name.ToLowerInvariant()).runtime.win-x64/$($framework.version)"
        $license = Get-ChildItem $pack -File | Where-Object BaseName -eq 'LICENSE'
        if ($license.Count -ne 1) { throw "Missing license for $($framework.name)" }
        Copy-Item $license.FullName (Join-Path $bundle "$($framework.name)-LICENSE.txt")
        Get-ChildItem $pack -File -Filter '*NOTICE*' | ForEach-Object {
            Copy-Item $_.FullName (Join-Path $bundle "$($framework.name)-$($_.Name)")
        }
    }

    $zip = Join-Path $output "$name.zip"
    Compress-Archive -Path "$bundle/*" -DestinationPath $zip -CompressionLevel NoCompression
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name.zip" | Set-Content "$zip.sha256" -Encoding ascii
    Write-Output $zip
}
finally {
    Pop-Location
}
