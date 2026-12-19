[CmdletBinding()]
param(
    [switch]$Release
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$configuration = if ($Release) { "Release" } else { "Debug" }
$projectPath = Join-Path $repoRoot "src\AccessLauncher\AccessLauncher.csproj"
$exePath = Join-Path $repoRoot "src\AccessLauncher\bin\$configuration\net8.0-windows\AccessLauncher.exe"

if (Test-Path $exePath) {
    Start-Process -FilePath $exePath
    exit 0
}

Write-Host "AccessLauncher.exe not found at $exePath"
Write-Host "Running with dotnet instead..."
dotnet run --project $projectPath -c $configuration
