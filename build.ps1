#Requires -Version 7.0
[CmdletBinding()]
param(
    [string]$VsGamePath = (Join-Path $PSScriptRoot '..\vs_client_linux-x64_1.22.7\vintagestory')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$game = (Resolve-Path -LiteralPath $VsGamePath).Path
Push-Location -LiteralPath $PSScriptRoot
try {
    $metadata = Get-Content -LiteralPath modinfo.json -Raw | ConvertFrom-Json
    dotnet build src -c Release --nologo "-p:VsGamePath=$game"
    if ($LASTEXITCODE) { throw 'HUD build failed.' }
    $dll = Join-Path $PSScriptRoot "src\bin\Release\net10.0\$($metadata.modid).dll"
    if ([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3) -ne $metadata.version) {
        throw 'Assembly and package versions differ.'
    }
    $files = [ordered]@{
        "$($metadata.modid).dll" = $dll
        'modinfo.json' = (Join-Path $PSScriptRoot 'modinfo.json')
        'LICENSE' = (Join-Path $PSScriptRoot 'LICENSE')
        'NOTICE.txt' = (Join-Path $PSScriptRoot 'NOTICE.txt')
    }
    foreach ($notice in 'CC0-1.0.txt','Status-Icons-MIT.txt') {
        $files["THIRD-PARTY-NOTICES/$notice"] = Join-Path $PSScriptRoot "THIRD-PARTY-NOTICES/$notice"
    }
    foreach ($author in 'ch4ver','hansjack','slowtox','downed','progressivebleeding','smokescent') {
        $prefix = "assets/seraphstatushud/textures/gui/status/$author"
        $files["$prefix/COPYRIGHT.txt"] = Join-Path $PSScriptRoot "$prefix/COPYRIGHT.txt"
        $files["$prefix/attribution.json"] = Join-Path $PSScriptRoot "$prefix/attribution.json"
        $folder = if ($author -eq 'hansjack') { 'HansJack' } else { $author }
        if (Test-Path -LiteralPath "icons/status/$folder/models.json") {
            $files["THIRD-PARTY-NOTICES/$author/models.json"] = Join-Path $PSScriptRoot "icons/status/$folder/models.json"
        }
        $credits = Get-Content -LiteralPath "$prefix/attribution.json" -Raw | ConvertFrom-Json
        foreach ($icon in $credits.files) {
            $name = "$prefix/$($icon.file)"
            if ((Get-FileHash -LiteralPath $name).Hash -ine $icon.sha256) { throw "Icon hash mismatch for $name" }
            $files[$name] = Join-Path $PSScriptRoot $name
        }
    }

    $herbal = Join-Path $PSScriptRoot 'icons/herbalinfusions'
    $icons = Get-Content -LiteralPath (Join-Path $herbal 'index.json') -Raw | ConvertFrom-Json -AsHashtable
    foreach ($id in $icons.Keys) {
        $files["assets/seraphstatushud/textures/gui/status/herbalinfusions/$id.png"] = Join-Path $herbal "png/$id.png"
    }
    foreach ($locale in 'en','zh-cn') {
        $name = "assets/seraphstatushud/lang/$locale.json"
        $files[$name] = Join-Path $PSScriptRoot $name
    }
    foreach ($name in 'models.json','CREDITS.txt') {
        $files["THIRD-PARTY-NOTICES/herbalinfusions/$name"] = Join-Path $herbal $name
    }

    New-Item -ItemType Directory -Path artifacts -Force | Out-Null
    $package = Join-Path $PSScriptRoot "artifacts/$($metadata.modid)-$($metadata.version).zip"
    $stream = [IO.File]::Create($package)
    try {
        $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($entry in $files.GetEnumerator()) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $entry.Value, $entry.Key)
            }
        } finally { $zip.Dispose() }
    } finally { $stream.Dispose() }
    Write-Output "Built $package"
    Get-FileHash -LiteralPath $package
} finally { Pop-Location }
