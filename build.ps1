# Builds AntiLock.exe with the C# compiler that ships with .NET Framework 4.x
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }

Push-Location $PSScriptRoot
try {
    & $csc /nologo /target:winexe /optimize /codepage:65001 /out:AntiLock.exe AntiLock.cs
    if ($LASTEXITCODE -ne 0) { throw "Build failed" }
    Write-Host "Built: $(Join-Path $PSScriptRoot 'AntiLock.exe')"
} finally {
    Pop-Location
}
