# Runs all unit tests, collects code coverage and builds an HTML report.
# Usage (from the solution folder):
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\run-tests-with-coverage.ps1

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$results = Join-Path $PSScriptRoot 'TestResults'
if (Test-Path $results) { Remove-Item $results -Recurse -Force }

dotnet test UserPortal.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory $results
if ($LASTEXITCODE -ne 0) { throw "Tests failed." }

# ReportGenerator turns the Cobertura XML into a readable HTML report and a text summary.
dotnet tool update --global dotnet-reportgenerator-globaltool | Out-Null
$env:PATH += ";$env:USERPROFILE\.dotnet\tools"

reportgenerator `
    -reports:"$results\**\coverage.cobertura.xml" `
    -targetdir:"$results\CoverageReport" `
    -reporttypes:"Html;TextSummary"

Get-Content "$results\CoverageReport\Summary.txt"
Write-Host ""
Write-Host "Open the full report: $results\CoverageReport\index.html" -ForegroundColor Green
