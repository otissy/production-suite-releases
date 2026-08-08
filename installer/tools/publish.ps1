# Builds the single self-contained production-suite-installer.exe that gets
# handed to end users / uploaded as its own release asset. Requires only the
# .NET 8 SDK -- nothing OBS-specific, no vendored SDKs, unlike the plugin
# builds.
#
# Usage (from the installer\ directory):
#   tools\publish.ps1
#
# Output: installer\bin\Release\net8.0\win-x64\publish\production-suite-installer.exe

$ErrorActionPreference = "Stop"
Push-Location "$PSScriptRoot\.."
try {
    dotnet publish -c Release
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }
    $exe = "bin\Release\net8.0\win-x64\publish\production-suite-installer.exe"
    if (-not (Test-Path $exe)) { throw "expected $exe to exist after publish" }
    Write-Host "built $exe"
}
finally {
    Pop-Location
}
