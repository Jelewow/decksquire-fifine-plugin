param(
    [ValidateSet('Microphone', 'Unity', 'Battery', 'DeckSquire')]
    [string]$Plugin = 'Microphone'
)

$ErrorActionPreference = 'Stop'

$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The Windows .NET Framework C# compiler was not found.'
}

$references = @('/r:System.Web.Extensions.dll')
if ($Plugin -ne 'Unity') {
    $references += '/r:System.Drawing.dll'
}
if ($Plugin -eq 'Battery' -or $Plugin -eq 'DeckSquire') {
    $metadata = Join-Path $env:WINDIR 'System32\WinMetadata'
    $framework = Split-Path -Parent $compiler
    foreach ($assembly in @('System.Runtime', 'System.Runtime.WindowsRuntime', 'System.Runtime.InteropServices.WindowsRuntime')) {
        $references += '/r:' + (Join-Path $framework "$assembly.dll")
    }
    foreach ($assembly in @('Windows.Devices', 'Windows.Foundation', 'Windows.Gaming', 'Windows.Storage', 'Windows.System')) {
        $references += '/r:' + (Join-Path $metadata "$assembly.winmd")
    }
}
if ($Plugin -eq 'DeckSquire') {
    & (Join-Path $PSScriptRoot 'decksquire\build.ps1') -Compiler $compiler -References $references
    return
}

$sourceRoot = $PSScriptRoot
$pluginId = 'local.fifine.micmute'
$archiveName = 'fifine-mic-mute'
if ($Plugin -eq 'Unity') {
    $sourceRoot = Join-Path $PSScriptRoot 'unity'
    $pluginId = 'local.fifine.unitycontrols'
    $archiveName = 'fifine-unity-controls'
} elseif ($Plugin -eq 'Battery') {
    $sourceRoot = Join-Path $PSScriptRoot 'battery'
    $pluginId = 'local.fifine.battery'
    $archiveName = 'fifine-battery-indicators'
}

$pluginSource = Join-Path $sourceRoot 'plugin'
$manifestPath = Join-Path $pluginSource 'manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Encoding UTF8 -Raw | ConvertFrom-Json
$dist = Join-Path $PSScriptRoot 'dist'
$package = Join-Path $dist "$pluginId.sdPlugin"
New-Item -ItemType Directory -Path $package -Force | Out-Null

$executable = Join-Path $package $manifest.CodePath
$sources = @(Get-ChildItem -LiteralPath (Join-Path $sourceRoot 'src') -File -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$archiveContents = @($package)
if ($Plugin -ne 'Microphone') {
    $sources += Join-Path $PSScriptRoot 'src\StreamDockConnection.cs'
}
if ($Plugin -eq 'Unity') {
    $editorPackage = Join-Path $sourceRoot 'package'
    $sources += Join-Path $editorPackage 'Editor\UnityCommandProtocol.cs'
    $archiveContents += $editorPackage
    $archiveContents += Join-Path $sourceRoot 'README.md'
} elseif ($Plugin -eq 'Battery') {
    $archiveContents += Join-Path $sourceRoot 'README.md'
}

& $compiler /nologo /target:winexe /platform:anycpu /codepage:65001 /optimize+ /warnaserror+ $references "/out:$executable" $sources
if ($LASTEXITCODE -ne 0) {
    throw "C# compilation failed with exit code $LASTEXITCODE."
}

Copy-Item -LiteralPath $manifestPath -Destination $package -Force
Copy-Item -LiteralPath (Join-Path $pluginSource 'images') -Destination $package -Recurse -Force
if ($manifest.Actions | Where-Object PropertyInspectorPath) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'inspector') -Destination $package -Recurse -Force
}

$archive = Join-Path $dist "$archiveName-$($manifest.Version).zip"
Compress-Archive -LiteralPath $archiveContents -DestinationPath $archive -Force
Write-Output $archive
