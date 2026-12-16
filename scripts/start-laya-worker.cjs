const { spawnSync } = require('node:child_process')
const fs = require('node:fs')
const path = require('node:path')

const root = path.resolve(__dirname, '..')
const backend = path.join(root, 'backend')

function readSettings(filename) {
  return JSON.parse(fs.readFileSync(path.join(backend, filename), 'utf8').replace(/^\uFEFF/, ''))
}

function run() {
  const defaults = readSettings('appsettings.json')
  const local = readSettings('appsettings.Development.json')
  const demo = { ...defaults.Demo, ...local.Demo }
  const pilot = { ...defaults.Pilot, ...local.Pilot }
  const classification = { ...defaults.Classification, ...local.Classification }
  const hosted = Boolean(classification.WorkerUrl)
  const token = hosted ? classification.WorkerToken : demo.ClassificationWorkerToken
  if (!token || (!hosted && !demo.ClassificationPath)) {
    throw new Error('Falta configurar el acceso del proceso de clasificación.')
  }

  const address = new URL(hosted ? classification.WorkerUrl : pilot.BackendUrl)
  if (hosted && (address.protocol !== 'https:' || address.username || address.password || address.search || address.hash)) {
    throw new Error('La URL del proceso alojado debe usar HTTPS sin credenciales ni parámetros.')
  }
  if (!hosted) {
    address.hostname = 'host.docker.internal'
    address.pathname = demo.ClassificationPath.replace(/\/$/, '') + '/worker'
  }
  const image = 'outlookalertas-laya-worker:local'
  const context = 'desktop-linux'
  const build = spawnSync('docker', ['--context', context, 'build', '-t', image,
    path.join(backend, 'classification', 'worker')], { stdio: 'inherit' })
  if (build.error) throw build.error
  if (build.status !== 0) return build.status ?? 1

  const result = spawnSync('docker', ['--context', context, 'run', '--rm',
    '--env', 'LAYA_WORKER_URL', '--env', 'LAYA_WORKER_TOKEN',
    '--mount', 'type=volume,source=outlookalertas-laya-cache,target=/model-cache',
    image, ...process.argv.slice(2)], {
    stdio: 'inherit',
    env: {
      ...process.env,
      LAYA_WORKER_URL: address.href,
      LAYA_WORKER_TOKEN: token,
    },
  })
  if (result.error) throw result.error
  return result.status ?? 1
}

try {
  process.exitCode = run()
} catch (error) {
  console.error(error.message)
  process.exitCode = 1
}
