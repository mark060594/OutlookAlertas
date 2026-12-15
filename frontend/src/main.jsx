import { Workspace } from './Workspace.jsx'
import { OutlookInbox } from './OutlookInbox.jsx'
import React, { useEffect, useRef, useState } from 'react'
import { createRoot } from 'react-dom/client'
import { HubConnectionBuilder } from '@microsoft/signalr'
import './style.css'

const initialState = { connected: false, mailbox: '', alerts: [] }

async function requestDemo(path = '', method = 'GET') {
  const response = await fetch(import.meta.env.VITE_DEMO_API_PATH + path, { method, cache: 'no-store' })
  if (!response.ok) throw new Error('La API no pudo completar la operación.')
  return response.json()
}

function App() {
  const [demo, setDemo] = useState(initialState)
  const [consentOpen, setConsentOpen] = useState(false)
  const [announcement, setAnnouncement] = useState('')
  const [busy, setBusy] = useState(true)
  const [apiError, setApiError] = useState('')

  const [live, setLive] = useState(false)
  const revision = useRef(-1)
  const latestAlert = useRef(null)

  function applySnapshot(snapshot, announce) {
    if (snapshot.revision <= revision.current) return
    const newest = snapshot.alerts[0]
    if (announce && newest && newest.id !== latestAlert.current) {
      setAnnouncement('Nuevo aviso de ' + newest.sender)
    }
    revision.current = snapshot.revision
    latestAlert.current = newest?.id ?? null
    setDemo(snapshot)
    setApiError('')
  }


  async function runDemoAction(path = '') {
    setBusy(true)
    setApiError('')
    try {
      const latest = await requestDemo(path, path ? 'POST' : 'GET')
      applySnapshot(latest, path === '/alerts')
      if (path === '/connect' || path === '/disconnect') {
        setConsentOpen(false)
        setAnnouncement(latest.connected ? 'Conexión simulada activa.' : 'Buzón desconectado.')
      }
    } catch {
      setApiError('No se pudo consultar el servidor de prueba. Comprueba que esté en ejecución.')
    } finally {
      setBusy(false)
    }
  }

  useEffect(() => {
    let stopped = false
    let retry
    const connection = new HubConnectionBuilder()
      .withUrl(import.meta.env.VITE_DEMO_API_PATH + '/live')
      .withAutomaticReconnect()
      .build()

    async function refresh() {
      try {
        const snapshot = await requestDemo()
        if (!stopped) applySnapshot(snapshot, false)
      } catch {
        if (!stopped) setApiError('No se pudo consultar el servidor de prueba.')
      } finally {
        if (!stopped) setBusy(false)
      }
    }

    async function start() {
      if (stopped) return
      try {
        await connection.start()
        if (!stopped) {
          setLive(true)
          await refresh()
        }
      } catch {
        if (!stopped) retry = window.setTimeout(start, 2000)
      }
    }

    connection.on('DemoChanged', snapshot => applySnapshot(snapshot, true))
    connection.onreconnecting(() => setLive(false))
    connection.onreconnected(() => {
      setLive(true)
      void refresh()
    })
    connection.onclose(() => {
      if (!stopped) {
        setLive(false)
        retry = window.setTimeout(start, 2000)
      }
    })
    void refresh()
    void start()
    return () => {
      stopped = true
      window.clearTimeout(retry)
      void connection.stop()
    }
  }, [])


  return <Workspace
    demo alerts={demo.alerts} ready={!busy || Boolean(demo.mailbox)} endpoint={import.meta.env.VITE_DEMO_API_PATH + '/work-items'}
    connection={<><strong>{apiError ? 'Servidor no disponible' : demo.connected ? 'Buzón conectado' : 'Buzón desconectado'}</strong>{demo.connected && <small>{demo.mailbox}</small>}</>}
    error={apiError}
    notice={announcement}
    actions={apiError ? <button onClick={() => runDemoAction()}>Reintentar</button> : demo.connected
      ? <><button onClick={() => runDemoAction('/alerts')} disabled={busy}>Simular correo nuevo</button><button className="desk-secondary" disabled={busy} onClick={() => runDemoAction('/disconnect')}>Desconectar</button></>
      : <button disabled={busy} aria-expanded={consentOpen} onClick={() => setConsentOpen(!consentOpen)}>Conectar buzón de prueba</button>}
    consent={consentOpen && !demo.connected && <div className="desk-consent">
      <p>Usar {demo.mailbox} para generar avisos ficticios.</p>
      <div className="desk-actions"><button disabled={busy} onClick={() => runDemoAction('/connect')}>Autorizar simulación</button><button className="desk-secondary" onClick={() => setConsentOpen(false)}>Cancelar</button></div>
    </div>}
  />
}

const fontsUrl = import.meta.env.VITE_FONTS_URL
if (fontsUrl) {
  const stylesheet = document.createElement('link')
  stylesheet.rel = 'stylesheet'
  stylesheet.href = fontsUrl
  document.head.append(stylesheet)
}

const outlook = import.meta.env.VITE_OUTLOOK_PATH
const page = window.location.pathname
const view = page === outlook + '/inbox' ? <OutlookInbox /> : <App />
createRoot(document.getElementById('root')).render(view)