#requires -Version 5.1
[CmdletBinding()]
param(
    [string]$GameDir = $env:PROBABLY_STOLEN_DIR,
    [switch]$Install
)

$ErrorActionPreference = 'Stop'
if (-not $GameDir) {
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if ($steam) { $GameDir = Join-Path $steam 'steamapps\common\Probably Stolen' }
}
if (-not $GameDir -or -not (Test-Path -LiteralPath (Join-Path $GameDir 'Probably Stolen.exe') -PathType Leaf)) {
    throw 'Pass -GameDir with the folder containing Probably Stolen.exe.'
}
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
if ($Install -and (Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue)) {
    throw 'Close Probably Stolen before installing the development launcher.'
}

$revision = [guid]::NewGuid().ToString('N')
$assembly = "CleanDisplayHot_$revision"
$project = Join-Path $PSScriptRoot 'CleanDisplay.csproj'
$devRoot = Join-Path $PSScriptRoot 'obj\dev-reload'
$buildDir = Join-Path $devRoot "builds\$revision"
$feed = Join-Path $devRoot 'payloads'

if ($Install) {
    $launcherBuild = Join-Path $buildDir 'launcher'
    dotnet build $project -c Release --artifacts-path $launcherBuild "-p:GameDir=$GameDir" -p:CleanDisplayDevHost=true
    if ($LASTEXITCODE -ne 0) { throw 'The development launcher failed to build.' }
}

$payloadBuild = Join-Path $buildDir 'payload'
dotnet build $project -c Release --artifacts-path $payloadBuild "-p:GameDir=$GameDir" "-p:AssemblyName=$assembly" -p:CleanDisplayHotPayload=true
if ($LASTEXITCODE -ne 0) { throw 'The update failed to build. The current revision is still available.' }

New-Item -ItemType Directory -Path $feed -Force | Out-Null
$payload = Join-Path $payloadBuild "bin\CleanDisplay\release\$assembly.dll"
Copy-Item -LiteralPath $payload -Destination (Join-Path $feed "$assembly.dll")
$pending = Join-Path $feed "$revision.pending"
$current = Join-Path $feed 'current.txt'
[IO.File]::WriteAllText($pending, $revision)
# Publish the marker only after the complete, uniquely named assembly is available.
if (-not [IO.File]::Exists($current)) {
    try { [IO.File]::Move($pending, $current) }
    catch [IO.IOException] {
        if (-not [IO.File]::Exists($current)) { throw }
    }
}
if ([IO.File]::Exists($pending)) {
    [IO.File]::Replace($pending, $current, [NullString]::Value)
}

if ($Install) {
    $modDir = Join-Path $GameDir 'Mods\CleanDisplay'
    New-Item -ItemType Directory -Path $modDir -Force | Out-Null
    $launcher = Join-Path $launcherBuild 'bin\CleanDisplay\release'
    Copy-Item -LiteralPath (Join-Path $launcher 'CleanDisplay.dll'), (Join-Path $launcher 'manifest.xml') -Destination $modDir
    [IO.File]::WriteAllText((Join-Path $GameDir 'CleanDisplayDev.txt'), $feed)
    Write-Host 'Development launcher installed. Start Probably Stolen with Clean Display enabled.'
}
Write-Host "Published Clean Display revision $revision. The development launcher checks for updates every second."
