import { ClassificationFilter, classificationKey } from './ClassificationFilter'
import { Classification } from './Classification'
import { MailContent } from './MailContent.jsx'
import React, { useEffect, useRef, useState } from 'react'

const dateTime = new Intl.DateTimeFormat('es-MX', { dateStyle: 'medium', timeStyle: 'short' })
const dateOnly = new Intl.DateTimeFormat('es-MX', { dateStyle: 'medium', timeZone: 'UTC' })
const dateLabel = value => dateOnly.format(new Date(value + 'T00:00:00Z'))

export function Workspace({ alerts, ready, endpoint, connection, actions, consent, notice, error, demo, navigation, panel }) {
  const [items, setItems] = useState([])
  const [filter, setFilter] = useState({ key: '' })
  const visibleAlerts = filter.key
    ? alerts.filter(alert => classificationKey(alert.classification) === filter.key)
    : alerts
  const [selected, setSelected] = useState(null)
  const [selectedMail, setSelectedMail] = useState(null)
  const [formTitle, setFormTitle] = useState('')
  const [busy, setBusy] = useState(false)
  const [taskError, setTaskError] = useState('')
  const [formError, setFormError] = useState('')
  const [feedback, setFeedback] = useState('')
  const dialog = useRef(null)
  const requestVersion = useRef(0)
  const itemsByAlert = new Map(items.map(item => [item.alertId, item]))
  const sortedItems = [...items].sort((a, b) =>
    Number(a.completed) - Number(b.completed) ||
    (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999') ||
    b.createdAt.localeCompare(a.createdAt))
  const openCount = items.filter(item => !item.completed).length

  useEffect(() => {
    if (!ready) return
    let disposed = false
    async function load() {
      const revision = ++requestVersion.current
      try {
        const response = await fetch(endpoint, { cache: 'no-store' })
        if (!response.ok) throw new Error()
        const list = await response.json()
        if (!disposed && revision === requestVersion.current) {
          setItems(list)
          setTaskError('')
        }
      } catch {
        if (!disposed && revision === requestVersion.current) setTaskError('No se pudieron cargar los pendientes.')
      }
    }
    void load()
    window.addEventListener('focus', load)
    return () => {
      disposed = true
      window.removeEventListener('focus', load)
    }
  }, [endpoint, ready])

  useEffect(() => {
    if (selected) dialog.current.showModal()
  }, [selected])

  function create(alert) {
    setSelected(alert)
    setFormTitle(alert.subject.slice(0, 160))
    setFormError('')

  }

  async function update(alertId, method, body) {
    ++requestVersion.current
    const response = await fetch(endpoint + '/' + encodeURIComponent(alertId), {
      method,
      headers: { 'Content-Type': 'application/json', 'X-OutlookAlertas': 'work-item' },
      body: JSON.stringify(body),
    })
    if (!response.ok) throw new Error()
    const item = await response.json()
    ++requestVersion.current
    setItems(current => [...current.filter(entry => entry.alertId !== item.alertId), item])
  }

  async function submit(event) {
    event.preventDefault()
    if (!selected || busy) return
    const values = new FormData(event.currentTarget)
    const title = formTitle.trim()
    if (!title) {
      setFormError('Escribe un título.')
      return
    }
    setBusy(true)
    setFormError('')
    try {
      await update(selected.id, 'PUT', { title, dueDate: values.get('dueDate') || null })
      dialog.current.close()
      setFeedback('Pendiente guardado.')
      document.getElementById('desk-work')?.focus()
    } catch {
      setFormError('No se pudo guardar el pendiente. Intenta de nuevo.')
    } finally {
      setBusy(false)
    }
  }

  async function changeStatus(item) {
    if (busy) return
    setBusy(true)
    setTaskError('')
    try {
      await update(item.alertId, 'PATCH', { completed: !item.completed })
      setFeedback(item.completed ? 'Pendiente reabierto.' : 'Pendiente completado.')
    } catch {
      setTaskError('No se pudo actualizar el pendiente.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="desk">
      <header className="desk-header">
        <div className="desk-header-inner">
          <div className="desk-brand"><span className="desk-mark" aria-hidden="true">↳</span> OutlookAlertas</div>
          <span className="desk-mode">{demo ? 'Modo simulación' : 'Buzón laboral'}</span>
        </div>
      </header>
      <main className="desk-main">
        <div className="desk-title"><h1>Centro de seguimiento</h1>{!panel && <p>Revisa tus avisos y convierte los que requieren atención en pendientes.</p>}</div>
        {navigation}
        {panel ?? <>
        <section className="desk-connection" aria-label="Conexión del buzón">
          <div role="status">{connection}</div>
          <div className="desk-actions">{actions}</div>
          {consent}
        </section>
        {error && <p className="desk-feedback error" role="alert">{error}</p>}
        {taskError && <p className="desk-feedback error" role="alert">{taskError}</p>}
        <p role="status" className={feedback || notice ? 'desk-feedback' : 'sr-only'}>{feedback || notice}</p>
        <div className="desk-grid">
          <section className="desk-panel" aria-labelledby="desk-alerts">
            <header className="desk-panel-head">
              <div className="desk-panel-title"><h2 id="desk-alerts">Avisos</h2><span className="desk-count">{visibleAlerts.length}</span></div>
              <ClassificationFilter results={alerts.map(alert => alert.classification)} selected={filter} onSelect={setFilter} />
            </header>
            {!ready ? <p className="desk-empty">El historial aún no está disponible.</p> : visibleAlerts.length === 0
              ? <p className="desk-empty">{filter.key
                ? 'No hay correos con esta clasificación.'
                : 'Aquí aparecerán tus correos nuevos.'}</p>
              : <ul className="desk-list">{visibleAlerts.map(alert => {
                const item = itemsByAlert.get(alert.id)
                return <li key={alert.id} className="desk-alert">
                  <div className="desk-avatar" aria-hidden="true">{alert.sender.trim().slice(0, 2).toUpperCase()}</div>
                  <div className="desk-row-content"><h3>{alert.subject}</h3><p>{alert.sender} <span aria-hidden="true">·</span> <time dateTime={alert.receivedAt}>{dateTime.format(new Date(alert.receivedAt))}</time></p>
                    <Classification result={alert.classification} />
                    {alert.canReadContent && <button className="desk-link" onClick={() => setSelectedMail(alert)}>Ver contenido<span className="sr-only"> de {alert.subject}</span></button>}
                    {item ? <span className="desk-item-state">{item.completed ? 'Pendiente completado' : 'Pendiente creado'}</span>
                      : <button className="desk-link" disabled={busy} onClick={() => create(alert)}>Crear pendiente<span className="sr-only"> para {alert.subject}</span></button>}
                  </div>
                </li>
              })}</ul>}
          </section>
          <section className="desk-panel" aria-labelledby="desk-work">
            <header className="desk-panel-head"><h2 id="desk-work" tabIndex={-1}>Pendientes</h2><span className="desk-count">{ready ? openCount + ' abiertos' : '—'}</span></header>
            {!ready || sortedItems.length === 0 ? <p className="desk-empty">{ready ? 'Crea un pendiente desde un aviso para darle seguimiento aquí.' : 'Tus pendientes todavía no están disponibles.'}</p>
              : <ul className="desk-list">{sortedItems.map(item => <li key={item.alertId} className="desk-task">
                <div className="desk-row-content"><span className={'desk-task-state' + (item.completed ? ' done' : '')}>{item.completed ? 'Completado' : 'Abierto'}</span>
                  <h3>{item.title}</h3>
                  <p>{item.dueDate ? <time dateTime={item.dueDate}>Para el {dateLabel(item.dueDate)}</time> : 'Sin fecha'}</p>
                </div>
                <button className="desk-secondary" disabled={busy} onClick={() => changeStatus(item)}>{item.completed ? 'Reabrir' : 'Completar'}<span className="sr-only"> {item.title}</span></button>
              </li>)}</ul>}
          </section>
        </div>
        </>}
      </main>
      {selectedMail && ready && <MailContent alert={selectedMail} onClose={() => setSelectedMail(null)} />}
      <dialog className="desk-dialog" ref={dialog} aria-labelledby="work-title" onCancel={event => { if (busy) event.preventDefault() }}
        onClose={() => { setSelected(null); setFormError('') }}>
        {selected && <form className="desk-form" onSubmit={submit}>
          <h2 id="work-title">Crear pendiente</h2>
          <p>De {selected.sender}</p>
          <label htmlFor="work-item-title">Título</label>
          <input id="work-item-title" name="title" required maxLength={160} value={formTitle} onChange={event => setFormTitle(event.target.value)} autoFocus />
          <label htmlFor="work-item-date">Fecha objetivo <span>(opcional)</span></label>
          <input id="work-item-date" name="dueDate" type="date" />
          {formError && <p className="desk-feedback error" role="alert">{formError}</p>}
          <div className="desk-actions">
            <button type="button" className="desk-secondary" disabled={busy} onClick={() => dialog.current.close()}>Cancelar</button>
            <button type="submit" disabled={busy}>{busy ? 'Guardando…' : 'Guardar pendiente'}</button>
          </div>
        </form>}
      </dialog>
    </div>
  )
}
