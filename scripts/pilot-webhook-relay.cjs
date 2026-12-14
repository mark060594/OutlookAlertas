const http = require('node:http')
const path = require('node:path')
const { spawn } = require('node:child_process')

const webhookPath = '/graph/outlook/notifications'
const bodyLimit = 64 * 1024
const relayPort = 5082
const backendPort = 5081
const binary = path.resolve(__dirname, '../backend/obj/webhook-tunnel/cloudflared.exe')

const relay = http.createServer({ requestTimeout: 10000 }, (incoming, outgoing) => {
  const target = new URL(incoming.url, 'http://127.0.0.1')
  if (incoming.method !== 'POST' || target.pathname !== webhookPath) {
    outgoing.writeHead(404, { 'X-OutlookAlertas-Relay': 'restricted' }).end()
    return
  }

  const contentType = String(incoming.headers['content-type'] ?? '')
  const challenge = target.searchParams.has('validationToken')
  if (target.search.length > 6200 ||
      (challenge ? !/^text\/plain(?:;|$)/i.test(contentType) : !/^application\/json(?:;|$)/i.test(contentType))) {
    outgoing.writeHead(400).end()
    return
  }

  const chunks = []
  let size = 0
  incoming.on('data', chunk => {
    size += chunk.length
    if (size <= bodyLimit) chunks.push(chunk)
    else if (!outgoing.headersSent) outgoing.writeHead(413).end()
  })
  incoming.on('error', () => {
    if (!outgoing.headersSent) outgoing.writeHead(400).end()
  })
  incoming.on('end', () => {
    if (size > bodyLimit || outgoing.headersSent) return

    const upstream = http.request({
      hostname: '127.0.0.1',
      port: backendPort,
      path: webhookPath + target.search,
      method: 'POST',
      headers: { 'Content-Type': contentType, 'Content-Length': size },
      timeout: 9000,
    }, response => {
      const status = response.statusCode ?? 502
      if (challenge && status === 200) {
        outgoing.writeHead(200, { 'Content-Type': 'text/plain; charset=utf-8', 'X-Content-Type-Options': 'nosniff', 'Cache-Control': 'no-store' })
        response.pipe(outgoing)
      } else {
        response.resume()
        outgoing.writeHead(status).end()
      }
    })
    upstream.on('timeout', () => upstream.destroy())
    upstream.on('error', () => {
      if (!outgoing.headersSent) outgoing.writeHead(502).end()
      else outgoing.destroy()
    })
    upstream.end(Buffer.concat(chunks, size))
  })
})

let tunnel
let expiry
function close() {
  clearTimeout(expiry)
  tunnel?.kill()
  relay.closeAllConnections()
  relay.close()
}

relay.listen(relayPort, '127.0.0.1', () => {
  console.log('Relay exclusivo del webhook en 127.0.0.1:' + relayPort)
  tunnel = spawn(binary, ['tunnel', '--protocol', 'http2', '--url', 'http://127.0.0.1:' + relayPort], {
    stdio: process.send ? ['ignore', 'pipe', 'pipe'] : 'inherit', windowsHide: true,
  })
  if (process.send) {
    let output = ''
    let origin
    let probe
    let stopped = false

    async function verifyPublicRoute() {
      if (stopped || !process.connected) return
      try {
        const response = await fetch(origin + webhookPath, {
          redirect: 'error', signal: AbortSignal.timeout(5000),
        })
        await response.body?.cancel()
        if (response.status === 404 && response.headers.get('x-outlookalertas-relay') === 'restricted') {
          if (!stopped && process.connected) process.send({ type: 'tunnel-ready', origin })
          return
        }
      } catch {
        // The DNS record and the Cloudflare connection may take a moment to become reachable.
      }
      if (!stopped && process.connected) probe = setTimeout(verifyPublicRoute, 1200)
    }

    const report = chunk => {
      output = (output + chunk.toString()).slice(-8192)
      const assigned = output.match(/https:\/\/[a-z0-9-]+\.trycloudflare\.com/)?.[0]
      if (!origin && assigned) {
        origin = assigned
        console.log('Cloudflare asignó una URL. Comprobando el acceso público al relay…')
        void verifyPublicRoute()
      }
    }
    tunnel.stdout.on('data', report)
    tunnel.stderr.on('data', report)
    process.once('disconnect', () => { stopped = true; clearTimeout(probe) })
    tunnel.once('exit', code => {
      stopped = true
      clearTimeout(probe)
      if (code && process.connected && !origin) console.error(output.trim().split(/\r?\n/).slice(-4).join('\n'))
    })
  }
  tunnel.on('error', error => { console.error(error.message); close(); process.exitCode = 1 })
  tunnel.on('exit', code => { close(); if (code) process.exitCode = code })
  expiry = setTimeout(close, 45 * 60 * 1000)
})
process.on('disconnect', close)
process.on('SIGINT', close)
process.on('SIGTERM', close)
