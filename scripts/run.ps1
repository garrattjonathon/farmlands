<#
.SYNOPSIS
    Builds the Farmlands web app, makes sure SQL Server is reachable, starts it on Kestrel and opens the browser.

.DESCRIPTION
    The app creates and seeds its own database on start-up (schema, the default customer Bob, and the
    product catalogue), so there is no separate database step. Press Ctrl+C to stop the app.

.PARAMETER ConnectionString
    SQL Server connection string. Defaults to the one in Farmlands/appsettings.json
    (a database called "farmlands" on the default local SQL Server instance).

.PARAMETER Port
    Port for Kestrel to listen on. Defaults to 5048, the port in launchSettings.json.

.PARAMETER RunTests
    Run the unit tests before starting the app, and stop if any fail.

.PARAMETER NoBrowser
    Do not open the browser.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts\run.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts\run.ps1 -ConnectionString "Server=(localdb)\MSSQLLocalDB;Database=farmlands;Trusted_Connection=True;TrustServerCertificate=True"
#>
[CmdletBinding()]
param(
    [string]$ConnectionString,
    [int]$Port = 5048,
    [switch]$RunTests,
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$webProject = Join-Path $root 'Farmlands\Farmlands.csproj'
$solution = Join-Path $root 'Farmlands.slnx'
$url = "http://localhost:$Port"

function Write-Step([string]$message) { Write-Host "==> $message" -ForegroundColor Cyan }

function Fail([string]$message) {
    Write-Host "ERROR: $message" -ForegroundColor Red
    exit 1
}

# 1. The .NET SDK ------------------------------------------------------------------------------
Write-Step 'Checking the .NET SDK'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Fail 'The .NET SDK was not found. Install the .NET 10 SDK from https://dotnet.microsoft.com/download and try again.'
}

$sdk = (& dotnet --version).Trim()
Write-Host "    .NET SDK $sdk"
if ([int]($sdk.Split('.')[0]) -lt 10) {
    Fail "This project targets .NET 10, but the installed SDK is $sdk. Install the .NET 10 SDK."
}

# 2. SQL Server --------------------------------------------------------------------------------
if (-not $ConnectionString) {
    $settings = Get-Content (Join-Path $root 'Farmlands\appsettings.json') -Raw | ConvertFrom-Json
    $ConnectionString = $settings.ConnectionStrings.Farmlands
}

Write-Step 'Checking SQL Server'
if ($null -eq ('System.Data.SqlClient.SqlConnection' -as [type])) {
    # Newer PowerShell versions do not always ship this client. The app reports a clear error itself if SQL Server is down.
    Write-Warning 'Skipping the SQL Server check because System.Data.SqlClient is not available in this PowerShell.'
}
else {
    $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($ConnectionString)
    Write-Host "    Server $($builder['Data Source']), database $($builder['Initial Catalog'])"

    # Connect to master, because the app creates the database itself on first start.
    $probe = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($ConnectionString)
    $probe['Initial Catalog'] = 'master'
    $probe['Connect Timeout'] = 5
    $probe['TrustServerCertificate'] = $true
    $connection = New-Object System.Data.SqlClient.SqlConnection($probe.ConnectionString)
    try {
        $connection.Open()
    }
    catch {
        Fail ("Could not connect to SQL Server '$($builder['Data Source'])': $($_.Exception.InnerException.Message)`n" +
            "    Start SQL Server (or install SQL Server Express or LocalDB), or pass -ConnectionString.")
    }
    finally {
        $connection.Dispose()
    }
}

# 3. Port ---------------------------------------------------------------------------------------
if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) {
    Fail "Port $Port is already in use. Stop whatever is using it, or pass -Port with a different number."
}

# 4. Tests (optional) and build ----------------------------------------------------------------
if ($RunTests) {
    Write-Step 'Running the tests'
    & dotnet test $solution --nologo
    if ($LASTEXITCODE -ne 0) { Fail 'The tests failed, so the app was not started.' }
}

Write-Step 'Building'
& dotnet build $webProject --nologo --verbosity quiet
if ($LASTEXITCODE -ne 0) { Fail 'The build failed.' }

# 5. Start Kestrel ------------------------------------------------------------------------------
Write-Step "Starting the app on $url (the database is created and seeded on first start)"
$arguments = @(
    'run', '--no-build', '--no-launch-profile', '--project', "`"$webProject`"",
    '--',
    '--urls', $url,
    '--environment', 'Development',
    "--ConnectionStrings:Farmlands=`"$ConnectionString`""
)
$app = Start-Process -FilePath 'dotnet' -ArgumentList $arguments -NoNewWindow -PassThru

try {
    $ready = $false
    for ($attempt = 0; $attempt -lt 90 -and -not $ready; $attempt++) {
        if ($app.HasExited) { Fail "The app stopped during start-up (exit code $($app.ExitCode)). See the messages above." }
        try {
            $ready = (Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 2).StatusCode -eq 200
        }
        catch {
            Start-Sleep -Seconds 1
        }
    }

    if (-not $ready) { Fail "The app did not respond at $url within 90 seconds." }

    Write-Host ''
    Write-Host "Farmlands is running at $url. Press Ctrl+C to stop." -ForegroundColor Green
    if (-not $NoBrowser) { Start-Process $url }

    $app.WaitForExit()
}
finally {
    if (-not $app.HasExited) {
        # "dotnet run" starts the app as a child process, so stop the whole tree.
        & taskkill /PID $app.Id /T /F | Out-Null
    }
}
