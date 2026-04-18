$ErrorActionPreference = "Stop"

function Require-Command([string]$name, [string]$installHint) {
    if (-not (Get-Command $name -ErrorAction SilentlyContinue)) {
        Write-Host "Missing required command: $name" -ForegroundColor Red
        Write-Host $installHint -ForegroundColor Yellow
        exit 1
    }
}

function Ensure-DockerRunning {
    try {
        docker info *> $null
    }
    catch {
        Write-Host "Docker Desktop is not running or not reachable." -ForegroundColor Red
        Write-Host "Start Docker Desktop, wait until it is ready, then run this script again." -ForegroundColor Yellow
        exit 1
    }
}

function Ensure-SqlContainer {
    param(
        [string]$ContainerName,
        [string]$Image,
        [string]$Password
    )

    $existing = docker ps -a --format "{{.Names}}" | Where-Object { $_ -eq $ContainerName }

    if ($existing) {
        $running = docker inspect -f "{{.State.Running}}" $ContainerName
        if ($running -ne "true") {
            Write-Host "Starting existing SQL container '$ContainerName'..."
            docker start $ContainerName *> $null
        }
    }
    else {
        Write-Host "Creating SQL container '$ContainerName'..."
        docker run -e "ACCEPT_EULA=Y" -e "MSSQL_PID=Developer" -e "MSSQL_SA_PASSWORD=$Password" -p 1433:1433 --name $ContainerName -d $Image *> $null
    }
}

function Wait-ForSqlReady {
    param(
        [string]$ContainerName,
        [int]$MaxAttempts = 60
    )

    Write-Host "Waiting for SQL Server to become ready..."
    for ($i = 1; $i -le $MaxAttempts; $i++) {
        $running = docker inspect -f "{{.State.Running}}" $ContainerName 2>$null
        if ($running -ne "true") {
            Write-Host "SQL container stopped unexpectedly. Recent logs:" -ForegroundColor Red
            docker logs --tail 80 $ContainerName
            exit 1
        }

        $logs = docker logs $ContainerName 2>&1
        if ($logs -match "SQL Server is now ready for client connections") {
            Write-Host "SQL Server is ready."
            return
        }

        Start-Sleep -Seconds 2
    }

    Write-Host "Timed out waiting for SQL Server readiness. Recent logs:" -ForegroundColor Red
    docker logs --tail 120 $ContainerName
    exit 1
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
Set-Location $repoRoot

Require-Command "dotnet" "Install .NET 8 SDK: https://dotnet.microsoft.com/download"
Require-Command "docker" "Install Docker Desktop: https://www.docker.com/products/docker-desktop"

Ensure-DockerRunning

$containerName = "pas-sql"
$image = "mcr.microsoft.com/mssql/server:2022-latest"
$password = if ($env:MSSQL_SA_PASSWORD) { $env:MSSQL_SA_PASSWORD } else { "YourStrong!Passw0rd" }

Ensure-SqlContainer -ContainerName $containerName -Image $image -Password $password
Wait-ForSqlReady -ContainerName $containerName

Write-Host "Restoring packages..."
dotnet restore PAS.sln

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:5145"

Write-Host "Starting app on http://localhost:5145 ..."
dotnet run --project PAS.Web
