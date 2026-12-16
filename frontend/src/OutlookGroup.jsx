import { ClassificationFilter, classificationKey } from './ClassificationFilter'
import { Classification } from './Classification'
import React, { useEffect, useRef, useState } from 'react'

const outlook = import.meta.env.VITE_OUTLOOK_PATH
const group = outlook + '/group'
const dates = new Intl.DateTimeFormat('es-MX', { dateStyle: 'medium', timeStyle: 'short' })

function bodyText(body) {
  if (body?.contentType?.toLowerCase() !== 'html') return body?.content ?? ''
  const template = document.createElement('template')
  template.innerHTML = body.content ?? ''
  template.content.querySelectorAll('script, style').forEach(element => element.remove())
  template.content.querySelectorAll('br, p, div, li, tr').forEach(element => element.append('\n'))
  return template.content.textContent.trim()
}

async function getGroup(path, signal) {
  const response = await fetch(group + path, { cache: 'no-store', signal })
  if (!response.ok) {
    const error = new Error(response.status === 401
      ? 'Vuelve a iniciar sesión para ver breldevs.'
      : response.status === 403
        ? 'Tu cuenta no tiene acceso a las conversaciones de breldevs.'
        : 'No se pudieron cargar los correos. Intenta de nuevo.')
    error.status = response.status
    throw error
  }
  return response.json()
}

function GroupReader({ conversation, onClose }) {
  const dialog = useRef(null)
  const closeButton = useRef(null)
  const [posts, setPosts] = useState(null)
  const [error, setError] = useState(null)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    dialog.current.showModal()
    closeButton.current.focus()
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    getGroup('/conversations/' + encodeURIComponent(conversation.id), controller.signal)
      .then(result => { if (!controller.signal.aborted) setPosts(result) })
      .catch(reason => { if (!controller.signal.aborted) setError(reason) })
    return () => controller.abort()
  }, [conversation.id, attempt])

  function retry() {
    setError(null)
    closeButton.current.focus()
    setAttempt(current => current + 1)
  }

  return <dialog ref={dialog} className="desk-mail-dialog" onClose={onClose} aria-labelledby="group-mail-title">
    <div className="desk-mail-reader">
      <header className="desk-mail-toolbar">
        <span>breldevs</span>
        <button ref={closeButton} className="desk-secondary" type="button" onClick={() => dialog.current.close()}>
          Cerrar correo <span aria-hidden="true">×</span>
        </button>
      </header>
      <div className="desk-mail-scroll" tabIndex={0} role="region" aria-label="Lectura del correo">
        <div className="desk-mail-inner">
          <h2 id="group-mail-title">{conversation.topic || '(Sin asunto)'}</h2>
          {!posts && !error && <p className="desk-mail-message" role="status">Cargando correo…</p>}
          {error && <div className="desk-mail-message">
            <p role="alert">{error.message}</p>
            {error.status === 401
              ? <a className="desk-button" href={outlook + '/connect'}>Conectar Outlook</a>
              : <button className="desk-secondary" type="button" onClick={retry}>Reintentar</button>}
          </div>}
          {posts?.length === 0 && <p className="desk-mail-message">No hay mensajes nuevos en este hilo.</p>}
          {posts?.map(post => <article key={post.id} className="desk-group-post">
            <div className="desk-mail-meta">
              <div>
                <p className="desk-mail-sender">{post.from?.emailAddress?.name || post.from?.emailAddress?.address || 'Remitente desconocido'}</p>
                {post.receivedDateTime && <time dateTime={post.receivedDateTime}>{dates.format(new Date(post.receivedDateTime))}</time>}
              </div>
            </div>
            <Classification result={post.classification} inReader />
            <div className="desk-mail-text">{bodyText(post.body) || 'Sin contenido de texto.'}</div>
          </article>)}
        </div>
      </div>
    </div>
  </dialog>
}

export function OutlookGroup() {
  const [list, setList] = useState({ items: [], next: null })
  const [filter, setFilter] = useState({ key: '' })
  const visibleItems = filter.key
    ? list.items.filter(item => item.classifications?.some(result => classificationKey(result) === filter.key))
    : list.items
  const [selected, setSelected] = useState(null)
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(true)
  const [reload, setReload] = useState(0)
  const opener = useRef(null)
  const loadingMore = useRef(false)

  useEffect(() => {
    const controller = new AbortController()
    let fetching = false

    async function load(background) {
      if (fetching || loadingMore.current) return
      fetching = true
      try {
        const result = await getGroup('/conversations', controller.signal)
        if (controller.signal.aborted) return
        setList(current => {
          if (!background || !current.expanded) return result
          const merged = new Map(current.items.map(item => [item.id, item]))
          for (const item of result.items) merged.set(item.id, item)
          const items = [...merged.values()].sort((left, right) =>
            (right.lastDeliveredDateTime ?? '').localeCompare(left.lastDeliveredDateTime ?? ''))
          return { ...current, items }
        })
        setError(null)
      } catch (reason) {
        if (!controller.signal.aborted) setError(reason)
      } finally {
        fetching = false
        if (!controller.signal.aborted && !background) setBusy(false)
      }
    }

    void load(false)
    const timer = window.setInterval(() => void load(true), 15000)
    return () => {
      window.clearInterval(timer)
      controller.abort()
    }
  }, [reload])

  async function loadMore() {
    loadingMore.current = true
    setBusy(true)
    setError(null)
    try {
      const next = await getGroup('/conversations?next=' + encodeURIComponent(list.next))
      setList(current => {
        const merged = new Map(current.items.map(item => [item.id, item]))
        for (const item of next.items) {
          if (!merged.has(item.id)) merged.set(item.id, item)
        }
        return { items: [...merged.values()], next: next.next, expanded: true }
      })
    } catch (reason) {
      setError(reason)
    } finally {
      loadingMore.current = false
      setBusy(false)
    }
  }

  function refresh() {
    setBusy(true)
    setError(null)
    setReload(value => value + 1)
  }

  function closeReader() {
    setSelected(null)
    if (opener.current?.isConnected) opener.current.focus()
  }

  return <section className="desk-panel" aria-labelledby="group-alerts" aria-busy={busy}>
    <header className="desk-panel-head">
      <h2 id="group-alerts">Correos nuevos de breldevs</h2>
      <div className="desk-panel-tools">
        <ClassificationFilter results={list.items.flatMap(item => item.classifications ?? [])} selected={filter} onSelect={setFilter} />
        <button className="desk-secondary" type="button" onClick={refresh} disabled={busy}>Actualizar</button>
      </div>
    </header>
    {error && <div className="desk-empty">
      <p className="desk-feedback error" role="alert">{error.message}</p>
      {error.status === 401 && <a className="desk-button" href={outlook + '/connect'}>Conectar Outlook</a>}
    </div>}
    {busy && <p className="desk-empty" role="status">Cargando correos…</p>}
    {!busy && !error && visibleItems.length === 0 && <p className="desk-empty">{filter.key
      ? 'No hay hilos con esta clasificación entre los correos cargados.'
      : list.next
        ? 'No hay correos nuevos en esta página. Puedes revisar la siguiente.'
        : 'Aquí aparecerán los correos nuevos de breldevs.'}</p>}
    <ul className="desk-list">
      {visibleItems.map(item => <li key={item.id} className="desk-alert">
        <div className="desk-row-content">
          <h3>{item.topic || '(Sin asunto)'}</h3>
          {item.lastDeliveredDateTime && <p><time dateTime={item.lastDeliveredDateTime}>{dates.format(new Date(item.lastDeliveredDateTime))}</time></p>}
          {item.classifications?.length > 0 && <div aria-label="Clasificación por mensaje">
            <p className="desk-thread-summary">Clasificación por mensaje en este hilo</p>
            <div className="desk-classification-list">
              {item.classifications.map(result => <Classification
                key={result.status + ':' + (result.categoryId ?? '')} result={result} />)}
            </div>
          </div>}
          <button className="desk-link" type="button" onClick={event => {
            opener.current = event.currentTarget
            setSelected(item)
          }}>Ver contenido<span className="sr-only"> de {item.topic || 'correo sin asunto'}</span></button>
        </div>
      </li>)}
    </ul>
    {list.next && <div className="desk-empty">
      <button className="desk-secondary" type="button" disabled={busy} onClick={loadMore}>Ver más correos</button>
    </div>}
    {selected && <GroupReader conversation={selected} onClose={closeReader} />}
  </section>
}
