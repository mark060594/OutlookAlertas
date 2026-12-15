const { spawnSync } = require('node:child_process')
const fs = require('node:fs')
const net = require('node:net')
const path = require('node:path')

const root = path.resolve(__dirname, '..')
const backendDirectory = path.join(root, 'backend')

function readBackendSettings(filename) {
  return JSON.parse(fs.readFileSync(path.join(backendDirectory, filename), 'utf8').replace(/^\uFEFF/, ''))
}

function run(command, args, cwd) {
  const result = spawnSync(command, args, { cwd, stdio: 'inherit', windowsHide: true })
  if (result.error) throw result.error
  if (result.status !== 0) throw new Error(path.basename(command) + ' terminó con error.')
}

function readPilotSettings() {
  const defaults = readBackendSettings('appsettings.json')
  const settings = readBackendSettings('appsettings.Development.json')
  const pilot = { ...defaults.Pilot, ...settings.Pilot }
  const outlook = { ...defaults.Outlook, ...settings.Outlook }
  if (!outlook.Enabled || !outlook.ClientSecret?.trim()) {
    throw new Error('Activa Outlook y configura el secreto en appsettings.Development.json.')
  }

  const localUrl = new URL(outlook.LocalUrl)
  const backendUrl = new URL(pilot.BackendUrl)
  if (backendUrl.protocol !== 'http:' || backendUrl.hostname !== '127.0.0.1' || !backendUrl.port ||
      backendUrl.pathname !== '/' || backendUrl.username || backendUrl.password || backendUrl.search || backendUrl.hash) {
    throw new Error('El puerto HTTP auxiliar del piloto debe configurarse con un origen local y un puerto.')
  }
  return { pilot, outlook, localUrl, backendUrl }
}

function isListening(url) {
  const host = url.hostname.replace(/^\[|\]$/g, '')
  const port = Number(url.port || (url.protocol === 'https:' ? 443 : 80))
  return new Promise(resolve => {
    const socket = net.createConnection({ host, port })
    socket.setTimeout(1000)
    socket.once('connect', () => { socket.destroy(); resolve(true) })
    socket.once('timeout', () => { socket.destroy(); resolve(false) })
    socket.once('error', () => resolve(false))
  })
}

async function main() {
  const { pilot, outlook, localUrl, backendUrl } = readPilotSettings()
  for (const url of [backendUrl, localUrl]) {
    if (await isListening(url)) throw new Error('Ya hay un servidor escuchando en ' + url.origin + '.')
  }

  const assembly = path.resolve(backendDirectory, pilot.AssemblyPath)
  const frontendDirectory = path.join(root, 'frontend')
  const vite = path.join(frontendDirectory, 'node_modules', 'vite', 'bin', 'vite.js')
  const outputDirectory = path.resolve(backendDirectory, outlook.FrontendDirectory)
  if (!fs.existsSync(vite)) throw new Error('Instala las dependencias en frontend antes de iniciar el piloto.')

  run(process.execPath, [vite, 'build', '--outDir', outputDirectory], frontendDirectory)
  run('dotnet', ['build', '-c', 'Release', '-o', path.dirname(assembly)], backendDirectory)

  const connectUrl = new URL(outlook.Path + '/connect', localUrl).href
  console.log('Cuando el backend esté escuchando, abre ' + connectUrl)
  run('dotnet', [assembly, '--contentRoot', backendDirectory, '--environment', 'Development',
    '--Demo:Url', backendUrl.origin, '--Outlook:PollingEnabled', 'true'], root)
}

main().catch(error => { console.error(error.message); process.exitCode = 1 })
