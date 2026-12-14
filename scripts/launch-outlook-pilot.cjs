const { fork, spawn } = require('node:child_process')
const net = require('node:net')
const path = require('node:path')

const root = path.resolve(__dirname, '..')
const relayPath = path.join(__dirname, 'pilot-webhook-relay.cjs')
const assembly = path.join(root, 'backend', 'obj', 'pilot-run', 'OutlookAlertas.dll')
const connectUrl = 'https://localhost:5443/outlook/connect'

function isListening(port) {
  return new Promise(resolve => {
    const socket = net.createConnection({ host: '127.0.0.1', port })
    socket.setTimeout(1000)
    socket.once('connect', () => { socket.destroy(); resolve(true) })
    socket.once('timeout', () => { socket.destroy(); resolve(false) })
    socket.once('error', () => resolve(false))
  })
}

async function main() {
  for (const port of [5081, 5082, 5443]) {
    if (await isListening(port)) throw new Error('El puerto ' + port + ' está ocupado. Cierra el piloto anterior.')
  }

  const backendEnvironment = { ...process.env }
  const relayEnvironment = { ...process.env }
  for (const key of Object.keys(relayEnvironment)) {
    if (key.toLowerCase().startsWith('outlook__')) delete relayEnvironment[key]
  }
  const relay = fork(relayPath, { cwd: root, env: relayEnvironment, windowsHide: true })
  let backend
  let stopping = false
  const timer = setTimeout(() => stop(1, 'Cloudflare no confirmó acceso público al webhook en 75 segundos.'), 75000)

  function stop(code, message) {
    if (stopping) return
    stopping = true
    clearTimeout(timer)
    if (message) console.log(message)
    if (backend?.exitCode === null) backend.kill()
    if (relay.connected) relay.disconnect()
    process.exitCode = code
  }

  process.on('SIGINT', () => stop(0))
  process.on('SIGTERM', () => stop(0))
  relay.on('error', error => stop(1, error.message))
  relay.on('exit', code => stop(code ?? 1, 'Terminó el túnel del piloto.'))

  relay.once('message', message => {
    if (stopping || message?.type !== 'tunnel-ready') return
    clearTimeout(timer)
    if (!/^https:\/\/[a-z0-9-]+\.trycloudflare\.com$/.test(message.origin)) {
      stop(1, 'La dirección del túnel no es válida.')
      return
    }

    backendEnvironment.Outlook__NotificationUrl = message.origin + '/graph/outlook/notifications'
    backend = spawn('dotnet', [assembly, '--contentRoot', path.join(root, 'backend')], {
      cwd: root, env: backendEnvironment, stdio: ['ignore', 'inherit', 'inherit'], windowsHide: true,
    })
    backend.on('error', error => stop(1, error.message))
    backend.on('exit', code => stop(code ?? 1))
    console.log('Cuando .NET indique que escucha en 5443, abre ' + connectUrl)
    console.log('Al terminar, pulsa Desconectar en la página y después Ctrl+C aquí.')
  })
}

main().catch(error => { console.error(error.message); process.exitCode = 1 })
