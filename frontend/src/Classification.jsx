import React from 'react'

const labels = {
  pending: 'Clasificación pendiente',
  running: 'Clasificando',
  review: 'Requiere revisión',
  failed: 'Error al clasificar',
  classified: 'Clasificado',
}

export function classificationLabel(result) {
  if (!result || !Object.hasOwn(labels, result.status)) return null
  return result.status === 'classified' ? result.categoryName || labels.classified : labels[result.status]
}

export function Classification({ result, inReader = false }) {
  const label = classificationLabel(result)
  if (!label) return null


  return <span className={inReader ? 'desk-classification desk-classification-detail' : 'desk-classification'}>
    {inReader && <strong className="desk-classification-title">Clasificación de este mensaje</strong>}
    <span className={'desk-classification-badge ' + result.status}>
      {!inReader && <span className="sr-only">Clasificación: </span>}{label}
      {result.messageCount > 0 && <span className="desk-classification-messages">
        {' · '}{result.messageCount} {result.messageCount === 1 ? 'mensaje' : 'mensajes'}
      </span>}
    </span>
  </span>
}
