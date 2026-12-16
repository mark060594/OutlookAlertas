import { Classification } from './Classification'
import React, { useEffect, useRef, useState } from 'react'

const receivedFormat = new Intl.DateTimeFormat('es-MX', {
  dateStyle: 'long', timeStyle: 'short',
})
const reconnectStatuses = [401, 403, 409]

export function MailContent({ alert, onClose }) {
  const dialog = useRef(null)
  const closeButton = useRef(null)
  const opener = useRef(null)
  const [attempt, setAttempt] = useState(0)
  const [result, setResult] = useState(null)
  const receivedAt = new Date(alert.receivedAt)
  const initials = alert.sender.trim().split(/\s+/).slice(0, 2).map(word => word[0]).join('').toUpperCase()

  useEffect(() => {
    opener.current = document.activeElement
    dialog.current.showModal()
    closeButton.current.focus()
  }, [])

  useEffect(() => {
    const controller = new AbortController()

    async function load() {
      try {
        const response = await fetch(import.meta.env.VITE_OUTLOOK_PATH + '/alerts/' + encodeURIComponent(alert.id) + '/content', {
          cache: 'no-store', signal: controller.signal,
        })
        const next = response.ok ? { content: (await response.json()).content } : { status: response.status }
        if (!controller.signal.aborted) setResult(next)
      } catch {
        if (!controller.signal.aborted) setResult({ status: 0 })
      }
    }

    void load()
    return () => controller.abort()
  }, [alert.id, attempt])

  function retry() {
    setResult(null)
    closeButton.current.focus()
    setAttempt(value => value + 1)
  }

  function closeReader() {
    onClose()
    if (opener.current?.isConnected) opener.current.focus()
  }

  const needsConnection = reconnectStatuses.includes(result?.status)
  const missing = result?.status === 404
  const failed = result?.status !== undefined
  const hasText = Boolean(result?.content?.trim())

  return <dialog className="desk-mail-dialog" ref={dialog} onClose={closeReader} aria-labelledby="mail-content-title">
    <div className="desk-mail-reader">
      <header className="desk-mail-toolbar">
        <span>Correo de Outlook</span>
        <button ref={closeButton} type="button" className="desk-secondary" onClick={() => dialog.current.close()}>
          Cerrar correo <span aria-hidden="true">×</span>
        </button>
      </header>
      <div className="desk-mail-scroll" tabIndex={0} role="region" aria-label="Lectura del correo" aria-busy={!result}>
        <div className="desk-mail-inner">
          <h2 id="mail-content-title">{alert.subject}</h2>
          <div className="desk-mail-meta">
            <span className="desk-mail-avatar" aria-hidden="true">{initials || '–'}</span>
            <div>
              <p className="desk-mail-sender">{alert.sender}</p>
              {!Number.isNaN(receivedAt.valueOf()) && <time dateTime={alert.receivedAt}>{receivedFormat.format(receivedAt)}</time>}
            </div>
          </div>
          <Classification result={alert.classification} inReader />
          {!result && <p className="desk-mail-message" role="status">Cargando contenido…</p>}
          {failed && <div className="desk-mail-message">
            <p role="alert">{needsConnection
              ? 'Vuelve a conectar Outlook con permiso de lectura para abrir este correo.'
              : missing
                ? 'Este correo ya no está disponible en la Bandeja de entrada.'
                : 'No se pudo cargar el contenido. Puedes volver a intentarlo.'}</p>
            {needsConnection && <a className="desk-button" href={import.meta.env.VITE_OUTLOOK_PATH + '/personal/connect'}>Conectar Outlook</a>}
            {!needsConnection && !missing && <button type="button" onClick={retry}>Reintentar</button>}
          </div>}
          {result && !failed && (hasText
            ? <div className="desk-mail-text">{result.content}</div>
            : <p className="desk-mail-message">Este correo no tiene contenido de texto.</p>)}
        </div>
      </div>
    </div>
  </dialog>
}
