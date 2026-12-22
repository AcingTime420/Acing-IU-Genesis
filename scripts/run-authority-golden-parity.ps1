param([string]$Python = "python", [Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    New-Item -ItemType Directory -Force -Path $EvidenceDirectory | Out-Null
    $dir = (Resolve-Path $EvidenceDirectory).Path
    $report = Join-Path $dir "python-parity.json"
    if (Test-Path $report) { throw "Use a fresh evidence directory" }
    git rev-parse HEAD | Set-Content (Join-Path $dir "revision.txt")
    & $Python -B -m pytest -v -p no:cacheprovider tests/test_authority_gateway_gate04.py tests/test_golden_authority_fixtures.py
    if ($LASTEXITCODE -ne 0) { throw "Python tests failed" }
    & $Python -B -m tests.fixtures.authority.python_parity_runner --output $report
    if ($LASTEXITCODE -ne 0 -or !(Test-Path $report)) { throw "Python reference generation failed" }
    $old = $env:GENESIS_PYTHON_PARITY_REPORT
    try {
        $env:GENESIS_PYTHON_PARITY_REPORT = $report
        dotnet test tests/HumanAuthority.UnitTests/HumanAuthority.UnitTests.csproj --configuration Release --logger "console;verbosity=normal"
        if ($LASTEXITCODE -ne 0) { throw ".NET parity tests failed" }
    } finally { $env:GENESIS_PYTHON_PARITY_REPORT = $old }
    Get-FileHash -Algorithm SHA256 $report
} finally { Pop-Location }
