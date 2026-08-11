[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$GameDir,
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$pluginProjectPath = Join-Path $repositoryRoot 'src\ChillAI.Plugin\ChillAI.Plugin.csproj'
$bridgeProjectPath = Join-Path $repositoryRoot 'src\ChillAI.Bridge\ChillAI.Bridge.csproj'
$sourceDll = Join-Path $repositoryRoot "src\ChillAI.Plugin\bin\$Configuration\netstandard2.1\ChillAI.Plugin.dll"
$bridgePublishDir = Join-Path $repositoryRoot "artifacts\Bridge\$Configuration"
$pluginDir = Join-Path $GameDir 'BepInEx\plugins\ChillAI'
$bridgeDir = Join-Path $pluginDir 'Bridge'

if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'BepInEx\core\BepInEx.dll'))) {
    throw "BepInEx was not found under: $GameDir"
}

dotnet build $pluginProjectPath -c $Configuration -p:GameDir="$GameDir"
if ($LASTEXITCODE -ne 0) {
    throw 'Plugin build failed.'
}

dotnet publish $bridgeProjectPath -c $Configuration --no-self-contained -o $bridgePublishDir
if ($LASTEXITCODE -ne 0) {
    throw 'Bridge publish failed.'
}

if (-not (Test-Path -LiteralPath (Join-Path $bridgePublishDir 'ChillAI.Bridge.exe'))) {
    throw 'Bridge executable was not created.'
}

New-Item -ItemType Directory -Force -Path $pluginDir, $bridgeDir | Out-Null
Copy-Item -LiteralPath $sourceDll -Destination $pluginDir -Force
Copy-Item -Path (Join-Path $bridgePublishDir '*') -Destination $bridgeDir -Recurse -Force
Write-Host "Installed Chill AI plugin and Bridge to $pluginDir"
