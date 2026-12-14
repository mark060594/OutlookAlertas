param([switch]$ReadContent)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$settingsPath = Join-Path $root 'backend/data/pilot-settings.json'
$binary = Join-Path $root 'backend/obj/webhook-tunnel/cloudflared.exe'

if (!(Test-Path -LiteralPath $binary -PathType Leaf)) {
    throw 'Falta cloudflared.exe en backend/obj/webhook-tunnel.'
}

if (Test-Path -LiteralPath $settingsPath -PathType Leaf) {
    $settings = Get-Content -Raw -LiteralPath $settingsPath | ConvertFrom-Json
} else {
    $settings = [ordered]@{
        tenantId = Read-Host 'ID de directorio (inquilino)'
        clientId = Read-Host 'ID de aplicacion (cliente)'
        ownerObjectId = Read-Host 'ID de objeto de tu usuario'
    }
}
foreach ($name in 'tenantId', 'clientId', 'ownerObjectId') {
    $parsed = [Guid]::Empty
    if (![Guid]::TryParse($settings.$name, [ref]$parsed) -or $parsed -eq [Guid]::Empty) {
        throw "El valor $name en backend/data/pilot-settings.json debe ser un GUID."
    }
}
if (!(Test-Path -LiteralPath $settingsPath)) {
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $settingsPath))
    [IO.File]::WriteAllText($settingsPath, ($settings | ConvertTo-Json))
}

Push-Location -LiteralPath $root
try {
    if (!(Test-Path -LiteralPath 'frontend/node_modules/vite/package.json')) {
        throw 'Faltan las dependencias del frontend. Ejecuta npm.cmd ci en frontend.'
    }
    npm.cmd --prefix frontend run build
    if ($LASTEXITCODE -ne 0) { throw 'Fallo la compilacion del frontend.' }
    dotnet build backend -c Release -o backend/obj/pilot-run
    if ($LASTEXITCODE -ne 0) { throw 'Fallo la compilacion del backend.' }

    $previous = @{}
    $variables = @{
        Outlook__Enabled = 'true'
        Outlook__ReadContent = $ReadContent.IsPresent.ToString()
        Outlook__TenantId = $settings.tenantId
        Outlook__ClientId = $settings.clientId
        Outlook__OwnerObjectId = $settings.ownerObjectId
        Demo__Url = 'http://127.0.0.1:5081'
        Demo__StateFile = (Join-Path $root 'backend/data/piloto-local.json')
    }
    if ([string]::IsNullOrWhiteSpace($env:Outlook__ClientSecret)) {
        $secure = Read-Host 'Pega el VALOR del secreto de cliente' -AsSecureString
        if ($secure.Length -lt 2) { $secure.Dispose(); throw 'El valor del secreto esta vacio o incompleto.' }
        $variables.Outlook__ClientSecret = [System.Net.NetworkCredential]::new('', $secure).Password
        $secure.Dispose()
    }
    try {
        foreach ($name in $variables.Keys) {
            $previous[$name] = [Environment]::GetEnvironmentVariable($name)
            [Environment]::SetEnvironmentVariable($name, $variables[$name])
        }
        node scripts/launch-outlook-pilot.cjs
        if ($LASTEXITCODE -ne 0) { throw 'El piloto termino con error.' }
    } finally {
        foreach ($name in $previous.Keys) {
            [Environment]::SetEnvironmentVariable($name, $previous[$name])
        }
        $variables.Remove('Outlook__ClientSecret')
    }
} finally {
    Pop-Location
}
