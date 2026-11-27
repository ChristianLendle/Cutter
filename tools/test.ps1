<#
  Lokaler Testlauf für Cutter.
  .\tools\test.ps1          Unit- und Komponententests
  .\tools\test.ps1 -E2E     zusätzlich End-to-End (steuert Maus und Tastatur!)
#>
param([switch]$E2E, [string]$Configuration = 'Debug')
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    dotnet build Cutter.slnx -c $Configuration
    if ($LASTEXITCODE -ne 0) { throw 'Build fehlgeschlagen' }
    dotnet test tests/Cutter.Tests/Cutter.Tests.csproj -c $Configuration --no-build --blame-hang-timeout 3m
    if ($LASTEXITCODE -ne 0) { throw 'Unit-/Komponententests fehlgeschlagen' }
    if ($E2E) {
        Write-Host 'E2E: Maus und Tastatur werden jetzt ferngesteuert – bitte nicht am Rechner arbeiten.' -ForegroundColor Yellow
        dotnet test tests/Cutter.E2E/Cutter.E2E.csproj -c $Configuration --no-build --blame-hang-timeout 3m
        if ($LASTEXITCODE -ne 0) { throw 'E2E-Tests fehlgeschlagen' }
    }
} finally { Pop-Location }
