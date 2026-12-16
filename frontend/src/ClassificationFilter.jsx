import React from 'react'
import { classificationLabel } from './Classification'

export function classificationKey(result) {
  if (!result) return ''
  return result.status === 'classified' && result.categoryId
    ? 'category:' + result.categoryId : 'status:' + result.status
}

export function ClassificationFilter({ results, selected, onSelect }) {
  const options = new Map()
  for (const result of results) {
    const label = classificationLabel(result)
    if (label) options.set(classificationKey(result), label)
  }
  if (selected.key && !options.has(selected.key)) options.set(selected.key, selected.label)
  if (!options.size) return null

  const sorted = [...options.entries()].sort(([, left], [, right]) => left.localeCompare(right, 'es'))
  return <label className="desk-classification-filter">
    <span className="sr-only">Filtrar por clasificación</span>
    <select value={selected.key} onChange={event => {
      const key = event.currentTarget.value
      onSelect({ key, label: options.get(key) })
    }}>
      <option value="">Todas las categorías</option>
      {sorted.map(([key, label]) => <option key={key} value={key}>{label}</option>)}
    </select>
  </label>
}
