$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    node scripts/launch-outlook-pilot.cjs
    if ($LASTEXITCODE -ne 0) { throw 'El piloto terminó con error.' }
} finally {
    Pop-Location
}
