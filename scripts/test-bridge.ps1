[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [ValidateRange(1024, 65535)]
    [int]$Port = 17861
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$bridgeProject = Join-Path $repositoryRoot 'src\ChillAI.Bridge\ChillAI.Bridge.csproj'
$publishDirectory = Join-Path $repositoryRoot "artifacts\BridgeTest\$Configuration"
$bridgeExecutable = Join-Path $publishDirectory 'ChillAI.Bridge.exe'
$baseUrl = "http://127.0.0.1:$Port"
$bridgeProcess = $null
$previousListenUrl = $env:Bridge__ListenUrl

function Assert-Equal {
    param(
        [Parameter(Mandatory)]$Actual,
        [Parameter(Mandatory)]$Expected,
        [Parameter(Mandatory)][string]$Label
    )

    if ($Actual -ne $Expected) {
        throw "$Label failed. Expected '$Expected', got '$Actual'."
    }
}

function Assert-BadRequest {
    param(
        [Parameter(Mandatory)][string]$Body,
        [Parameter(Mandatory)][string]$ExpectedError
    )

    try {
        Invoke-RestMethod -Method Post -Uri "$baseUrl/chat" -ContentType 'application/json' -Body $Body | Out-Null
        throw 'Expected HTTP 400, but the request succeeded.'
    }
    catch {
        $response = $_.Exception.Response
        if ($null -eq $response -or [int]$response.StatusCode -ne 400) {
            throw
        }

        if ($response.GetType().FullName -eq 'System.Net.Http.HttpResponseMessage') {
            $errorBody = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
        }
        else {
            $stream = $response.GetResponseStream()
            $reader = New-Object System.IO.StreamReader($stream)
            try {
                $errorBody = $reader.ReadToEnd() | ConvertFrom-Json
            }
            finally {
                $reader.Dispose()
                $stream.Dispose()
            }
        }

        Assert-Equal $errorBody.error $ExpectedError 'Validation error'
    }
}

dotnet publish $bridgeProject -c $Configuration --no-self-contained -o $publishDirectory --nologo
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $bridgeExecutable)) {
    throw 'Bridge publish failed.'
}

try {
    $env:Bridge__ListenUrl = $baseUrl
    $bridgeProcess = Start-Process `
        -FilePath $bridgeExecutable `
        -WorkingDirectory $publishDirectory `
        -WindowStyle Hidden `
        -PassThru

    $health = $null
    for ($attempt = 0; $attempt -lt 20; $attempt++) {
        try {
            $health = Invoke-RestMethod -Method Get -Uri "$baseUrl/health" -TimeoutSec 1
            break
        }
        catch {
            Start-Sleep -Milliseconds 250
        }
    }

    if ($null -eq $health) {
        throw 'Bridge did not become healthy.'
    }

    Assert-Equal $health.status 'ok' 'Health status'
    Assert-Equal $health.version '0.3.0' 'Health version'

    $chat = Invoke-RestMethod `
        -Method Post `
        -Uri "$baseUrl/chat" `
        -ContentType 'application/json' `
        -Body (@{ message = 'hello' } | ConvertTo-Json -Compress)
    Assert-Equal `
        $chat.message `
        'Bridge received the message. AI provider support will be added next.' `
        'Chat response'

    Assert-BadRequest `
        -Body (@{ message = '   ' } | ConvertTo-Json -Compress) `
        -ExpectedError 'Message is required.'
    Assert-BadRequest `
        -Body (@{ message = 'x' * 4001 } | ConvertTo-Json -Compress) `
        -ExpectedError 'Message exceeds 4000 characters.'

    Write-Host 'Bridge integration tests passed.'
}
finally {
    $env:Bridge__ListenUrl = $previousListenUrl

    if ($null -ne $bridgeProcess -and -not $bridgeProcess.HasExited) {
        Stop-Process -Id $bridgeProcess.Id -Force
        $bridgeProcess.WaitForExit()
    }

    if ($null -ne $bridgeProcess) {
        $bridgeProcess.Dispose()
    }
}
