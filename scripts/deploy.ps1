[CmdletBinding()]
param(
    [string]$GameDir = $(if ($env:CHILL_WITH_YOU_DIR) { $env:CHILL_WITH_YOU_DIR } else { 'E:\SteamLibrary\steamapps\common\Chill with You Lo-Fi Story' }),
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repositoryRoot 'src\ChillAI.Plugin\ChillAI.Plugin.csproj'
$sourceDll = Join-Path $repositoryRoot "src\ChillAI.Plugin\bin\$Configuration\netstandard2.0\ChillAI.Plugin.dll"
$pluginDir = Join-Path $GameDir 'BepInEx\plugins\ChillAI'

if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'BepInEx\core\BepInEx.dll'))) {
    throw "BepInEx was not found under: $GameDir"
}

dotnet build $projectPath -c $Configuration
if ($LASTEXITCODE -ne 0) {
    throw 'Plugin build failed.'
}

New-Item -ItemType Directory -Force -Path $pluginDir | Out-Null
Copy-Item -LiteralPath $sourceDll -Destination $pluginDir -Force
Write-Host "Installed ChillAI.Plugin.dll to $pluginDir"
