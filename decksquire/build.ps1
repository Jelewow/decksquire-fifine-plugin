param(
    [Parameter(Mandatory)][string]$Compiler,
    [Parameter(Mandatory)][string[]]$References
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist\decksquire'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$dist = (Resolve-Path -LiteralPath $dist).Path
$stage = Join-Path $dist ([Guid]::NewGuid().ToString('N'))
$pluginId = 'local.fifine.micmute'
$packageName = "$pluginId.sdPlugin"
$package = Join-Path $stage $packageName
$manifest = Get-Content -LiteralPath (Join-Path $root 'plugin\manifest.json') -Encoding UTF8 -Raw | ConvertFrom-Json
$manifest.Author = 'DeckSquire contributors'
$manifest.Name = 'DeckSquire'
$manifest.Category = 'DeckSquire'
$manifest.Version = '1.4.1'
$manifest.CodePath = 'DeckSquire.exe'
$manifest.Description = 'Windows audio, Caps Lock, device batteries, and Unity Editor controls for the D6.'

New-Item -ItemType Directory -Path $package -Force | Out-Null
try {
    Copy-Item -LiteralPath (Join-Path $root 'plugin\images') -Destination $package -Recurse
    Copy-Item -LiteralPath (Join-Path $root 'inspector') -Destination $package -Recurse
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'images\plugin.png'), (Join-Path $PSScriptRoot 'images\category.png') -Destination (Join-Path $package 'images') -Force
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'inspector\unity.html') -Destination (Join-Path $package 'inspector')

    $sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -File -Filter '*.cs' | Select-Object -ExpandProperty FullName)
    foreach ($feature in @('battery', 'unity')) {
        $featureRoot = Join-Path $root $feature
        $featureManifest = Get-Content -LiteralPath (Join-Path $featureRoot 'plugin\manifest.json') -Encoding UTF8 -Raw | ConvertFrom-Json
        $featureDestination = Join-Path $package $feature
        New-Item -ItemType Directory -Path $featureDestination | Out-Null
        Copy-Item -LiteralPath (Join-Path $featureRoot 'plugin\images') -Destination $featureDestination -Recurse
        $sources += @(Get-ChildItem -LiteralPath (Join-Path $featureRoot 'src') -File -Filter '*.cs' | Select-Object -ExpandProperty FullName)

        foreach ($action in $featureManifest.Actions) {
            $suffix = ($action.UUID -split '\.')[-1]
            $action.UUID = "$pluginId.$feature.$suffix"
            $action.Icon = "$feature/$($action.Icon)"
            foreach ($state in $action.States) {
                $state.Image = "$feature/$($state.Image)"
            }
            if ($feature -eq 'unity') {
                Add-Member -InputObject $action -NotePropertyName 'PropertyInspectorPath' -NotePropertyValue 'inspector/unity.html'
            }
            $manifest.Actions += $action
        }
    }

    $editorPackage = Join-Path $root 'unity\package'
    Copy-Item -LiteralPath $editorPackage -Destination (Join-Path $package 'unity-package') -Recurse
    $sources += Join-Path $editorPackage 'Editor\UnityCommandProtocol.cs'
    $sources += Join-Path $PSScriptRoot 'Program.cs'
    $executable = Join-Path $package $manifest.CodePath
    & $Compiler /nologo /target:winexe /platform:anycpu /codepage:65001 /optimize+ /warnaserror+ /main:FifineTools.DeckSquire.Program $References "/out:$executable" $sources
    if ($LASTEXITCODE -ne 0) {
        throw "C# compilation failed with exit code $LASTEXITCODE."
    }

    $manifestFile = Join-Path $package 'manifest.json'
    [IO.File]::WriteAllText($manifestFile, ($manifest | ConvertTo-Json -Depth 10), [Text.UTF8Encoding]::new($false))
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $stagedArchive = Join-Path $stage 'DeckSquire.zip'
    $archive = [IO.Compression.ZipFile]::Open($stagedArchive, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in (Get-ChildItem -LiteralPath $package -Recurse -File)) {
            $entry = $file.FullName.Substring($stage.Length + 1).Replace('\', '/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $file.FullName, $entry, [IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally {
        $archive.Dispose()
    }

    $installer = Join-Path $dist $packageName
    Move-Item -LiteralPath $stagedArchive -Destination $installer -Force
    Write-Output $installer
} finally {
    $resolvedStage = (Resolve-Path -LiteralPath $stage).Path
    if ((Split-Path -Parent $resolvedStage) -eq $dist) {
        Remove-Item -LiteralPath $resolvedStage -Recurse -Force
    }
}
