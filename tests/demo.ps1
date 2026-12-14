param([string]$BaseUrl = 'http://127.0.0.1:5080')

$ErrorActionPreference = 'Stop'
function Invoke-Demo([string]$Path, [string]$Method = 'Get') {
    Invoke-RestMethod -Uri "$BaseUrl/api/$Path" -Method $Method -TimeoutSec 5
}
function Assert-Condition([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}
Assert-Condition ((Invoke-Demo health).status -eq 'ok') 'La comprobación de salud falló.'
$initial = Invoke-Demo demo/disconnect Post
try {
    $null = Invoke-Demo demo/alerts Post
    throw 'Se aceptó un correo con el buzón desconectado.'
} catch {
    if (!$_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne 409) { throw }
}
try {
    $connected = Invoke-Demo demo/connect Post
    Assert-Condition ($connected.connected -and $connected.mailbox -eq 'marco@example.com') 'Identidad de prueba incorrecta.'
    $updated = Invoke-Demo demo/alerts Post
    $alert = $updated.alerts[0]
    Assert-Condition ($updated.alerts.Count -eq ($initial.alerts.Count + 1)) 'Debe agregarse un aviso.'
    Assert-Condition ($alert.sender -and $alert.subject -and $alert.receivedAt) 'Faltan datos visibles.'
    $reloaded = Invoke-Demo demo
    Assert-Condition ($reloaded.alerts[0].id -eq $alert.id) 'El historial no se recuperó.'
} finally {
    $disconnected = Invoke-Demo demo/disconnect Post
    Assert-Condition (!$disconnected.connected) 'La desconexión falló.'
}
'Integración simulada correcta.'
