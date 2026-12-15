import { Workspace } from './Workspace.jsx'
import { OutlookGroup } from './OutlookGroup.jsx'
import React, { useEffect, useState } from 'react'
import { HubConnectionBuilder } from '@microsoft/signalr'

const dateFormat = new Intl.DateTimeFormat('es-MX', { dateStyle: 'medium', timeStyle: 'short' })

export function OutlookInbox() {
  const [tab, setTab] = useState(new URLSearchParams(window.location.search).get('tab') === 'group' ? 'group' : 'personal')
  const [alerts, setAlerts] = useState([])
  const [ready, setReady] = useState(false)
  const [error, setError] = useState('')
  const [connection, setConnection] = useState(null)
  const [live, setLive] = useState(false)
  const receiving = connection?.state === 'active'
  const statusLabel = {
    active: 'Recibiendo avisos',
    expired: 'La suscripción venció',
    reconnect_required: 'Vuelve a conectar Outlook',
    inactive: 'Recepción inactiva',
    unavailable: 'Servidor no disponible',
  }[connection?.state] ?? 'Consultando conexión…'

  useEffect(() => {
    let disposed = false
    let retry
    let requestNumber = 0
    const hub = new HubConnectionBuilder().withUrl(import.meta.env.VITE_OUTLOOK_PATH + '/live').withAutomaticReconnect().build()

    async function refresh() {
      const sequence = ++requestNumber
      try {
        const [history, status] = await Promise.all([
          fetch(import.meta.env.VITE_OUTLOOK_PATH + '/alerts', { cache: 'no-store' }),
          fetch(import.meta.env.VITE_OUTLOOK_PATH + '/status', { cache: 'no-store' }),
        ])
        if (!status.ok) throw new Error('El servidor no está disponible.')
        const connection = await status.json()
        if (history.status === 401) {
          if (!disposed && sequence === requestNumber) {
            setAlerts([])
            setConnection({ ...connection, state: 'reconnect_required' })
            setReady(false)
            setError('')
          }
          return
        }
        if (!history.ok) throw new Error('No se pudo leer el historial.')
        const list = await history.json()
        if (disposed || sequence !== requestNumber) return
        setAlerts(list)
        setConnection(connection)
        setReady(true)
        setError('')
      } catch {
        if (!disposed && sequence === requestNumber) {
          setConnection({ state: 'unavailable' })
          setError('No se pudo actualizar el historial. Revisa que el servidor esté en ejecución.')
        }
      }
    }

    async function start() {
      if (disposed) return
      try {
        await hub.start()
        if (!disposed) {
          setLive(true)
          await refresh()
        }
      } catch {
        if (!disposed) retry = window.setTimeout(start, 3000)
      }
    }

    hub.on('OutlookHistoryChanged', refresh)
    hub.onreconnecting(() => setLive(false))
    hub.onreconnected(() => {
      setLive(true)
      void refresh()
    })
    hub.onclose(() => {
      if (!disposed) {
        setLive(false)
        retry = window.setTimeout(start, 3000)
      }
    })
    const timer = window.setInterval(refresh, 15000)
    void refresh()
    void start()
    return () => {
      disposed = true
      window.clearInterval(timer)
      window.clearTimeout(retry)
      void hub.stop()
    }
  }, [])

  async function disconnect() {
    try {
      const response = await fetch(import.meta.env.VITE_OUTLOOK_PATH + '/disconnect', {
        method: 'POST', headers: { 'X-OutlookAlertas': 'disconnect' },
      })
      if (response.ok) {
        window.location.assign(import.meta.env.VITE_OUTLOOK_PATH + '/status')
        return
      }
      setError('No se pudo confirmar la baja en Microsoft Graph. Revisa el estado de la conexión.')
    } catch {
      setError('No se pudo contactar al backend para desconectar.')
    }
  }

  const showGroup = tab === 'group' && connection?.groupAvailable
  return <Workspace
    navigation={connection?.groupAvailable && <nav className="desk-mailbox-tabs" aria-label="Buzones">
      <button className="desk-secondary" type="button" aria-pressed={!showGroup} onClick={() => setTab('personal')}>Mi buzón</button>
      <button className="desk-secondary" type="button" aria-pressed={showGroup} onClick={() => setTab('group')}>Buzón compartido</button>
    </nav>}
    panel={showGroup ? <OutlookGroup /> : null}
    alerts={alerts} ready={ready} endpoint={import.meta.env.VITE_OUTLOOK_PATH + '/work-items'}
    connection={<>
      <strong>{connection?.groupConnected && !connection.connected
        ? 'El buzón individual requiere acceso al piloto.' : statusLabel}</strong>
      {receiving && connection.expiresAt && <small>Vence {dateFormat.format(new Date(connection.expiresAt))}</small>}
      {receiving && !live && <p><small>Reconectando la vista. Se actualiza cada 15 segundos.</small></p>}
    </>}
    actions={<>
      {!receiving && !(connection?.groupConnected && !connection.connected) && <a className="desk-button" href={import.meta.env.VITE_OUTLOOK_PATH + '/personal/connect'}>Conectar Outlook</a>}
      {connection?.connected && <button className="desk-secondary" onClick={disconnect}>Desconectar</button>}
    </>}
    error={error}
  />
}
