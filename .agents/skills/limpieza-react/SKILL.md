---
name: limpieza-react
description: Limpia o refactoriza código React con TypeScript para hacer sus componentes y flujos fáciles de leer como una receta de entradas, proceso y salida. Pone énfasis en nombres con intención y comentarios y documentación que expliquen funcionalidades, reglas y decisiones no evidentes.
---

# Limpieza de React

Aplica esta skill cuando el encargo sea limpiar o refactorizar directamente componentes, hooks y lógica de interfaz React escrita en TypeScript o TSX. El objetivo es que otra persona pueda entender qué recibe el flujo, qué hace y qué entrega sin reconstruir su intención a partir de detalles dispersos.

Esta skill no sustituye una revisión formal ni una corrección guiada por hallazgos. Para inspeccionar y reportar sin editar, usa `clean-code-review`; para validar y corregir hallazgos de esa revisión, usa `clean-code-fixer`.

Los identificadores del código siguen las convenciones del proyecto; la prosa de comentarios y documentación se escribe en español. Respeta las instrucciones generales del proyecto y la spec vigente. Esta skill guía la legibilidad y no autoriza cambios de comportamiento.

## Leer el flujo como una receta

- Empieza por el resultado principal de cada componente, hook o función. Ordena el código para mostrar con claridad sus entradas, pasos relevantes y salida: props/estado, proceso de interacción o cálculo, y JSX/resultado.
- Usa nombres que expliquen la intención: por ejemplo, `selectedClient`, `canSubmit` o `handleSaveDraft` comunican más que `data`, `valid` o `doAction`.
- Mantén cada componente, hook o función en un nivel de abstracción coherente. Extrae una función o componente cuando tenga una responsabilidad y nombre propios que aclaren el flujo; evita envoltorios, capas y fragmentación creados solo para acortar archivos.
- Procura que la ruta de lectura de un flujo principal tenga como máximo tres niveles de abstracción dentro de cada módulo: coordinación, pasos con intención y detalles. Usa menos cuando baste. Si una responsabilidad necesita más profundidad, evalúa separarla en una unidad con propósito propio.
- Agrupa el JSX por secciones funcionales con componentes o variables con nombre cuando eso aclare la composición. No conviertas cada elemento visual en un componente independiente por obligación.
- Separa visualmente entradas, validación, acciones, cálculos y salida cuando sean partes distintas del proceso; mantén juntas las instrucciones que expresan el mismo paso.

Un flujo sencillo puede leerse así:

```tsx
/**
 * Permite seleccionar un cliente y confirmar la selección.
 * Conserva la selección actual mientras el diálogo permanece abierto.
 */
export function ClientPicker({ clients, onSelect }: ClientPickerProps) {
  const [searchText, setSearchText] = useState('')
  const visibleClients = filterClients(clients, searchText)

  function handleSelect(client: Client) {
    onSelect(client)
  }

  return <ClientList clients={visibleClients} onSelect={handleSelect} />
}
```

El ejemplo ilustra una forma de explicar propósito, entradas, transformación y salida; adapta la estructura a la función real y a las convenciones existentes.

## Componentes, hooks y estado

- Mantén la coordinación de pantalla en páginas y componentes de nivel superior; ubica la lógica de una responsabilidad en el componente, hook o módulo que la representa.
- Mantén el estado local junto a quien lo necesita. Calcula valores derivados a partir de props y estado existentes; no los dupliques en estado o efectos.
- Reserva `useEffect` para sincronizar con sistemas externos. Ejecuta acciones iniciadas por la persona usuaria en sus manejadores de evento y conserva el orden y las condiciones del flujo vigente.
- Evita componentes controlados parcialmente, sincronizaciones duplicadas y efectos que copien props a estado sin una necesidad funcional clara.
- Mantén formularios, navegación, datos de servidor y estado compartido bajo las decisiones de arquitectura del proyecto. No traslades datos de servidor al estado local para facilitar la refactorización.
- Usa tipos de props y resultados que expresen contratos reales. Evita `any`, conversiones forzadas y tipos excesivamente amplios que oculten estados posibles.
- Mantén límites y responsabilidades entre componentes. Extrae lógica reutilizable solo cuando represente el mismo concepto y no cree dependencias indebidas.

## Comentarios y documentación

La documentación debe permitir comprender la funcionalidad y las decisiones que no resulten obvias por el código. Debe complementar nombres y estructura, no narrar línea por línea lo que ya se lee directamente.

- Documenta en español el propósito, las entradas relevantes, el resultado y las restricciones de los componentes, hooks o funciones exportados cuando su uso no sea evidente por el nombre y los tipos. Usa JSDoc para documentación asociada a símbolos TypeScript.
- En flujos principales con varias etapas, agrega un comentario breve antes del bloque o función que indique su intención y enumere los pasos conceptuales en orden. No uses una plantilla fija si el código es trivial; los pasos deben corresponder al flujo real.
- Comenta las reglas de negocio, invariantes, decisiones de interacción, sincronizaciones externas, límites, alternativas descartadas relevantes o motivos de un comportamiento que no pueda deducirse fácilmente del código.
- Documenta props con contratos no evidentes, especialmente callbacks, valores opcionales, estados vacíos y condiciones de deshabilitado. No repitas tipos simples que ya son claros.
- Mantén actualizados los comentarios al cambiar el comportamiento. Un comentario que contradice el código es un defecto que debe corregirse durante la limpieza.
- Evita comentarios vagos como `// manejar datos`, comentarios que repiten el nombre de la función o explicaciones especulativas. Si un bloque necesita comentarios extensos para ser comprensible, intenta primero expresarlo con nombres o extraer una operación con intención clara.
- Usa comentarios TODO solo si describen trabajo pendiente concreto y verificable; no los agregues para registrar ideas hipotéticas.

## Legibilidad y robustez

- Conserva el comportamiento, los contratos, el orden observable de acciones, los permisos, la navegación y el manejo de errores. No conviertas una limpieza en un cambio de producto.
- Simplifica condiciones y ramas cuando el significado sea más fácil de seguir, pero conserva explícitos los estados distintos que el flujo necesite comunicar.
- Trata estados de carga, vacío, error, envío pendiente y éxito conforme al contrato existente. No reemplaces errores con valores aparentemente exitosos ni descartes datos capturados que permitan corregir un fallo.
- Conserva accesibilidad: etiquetas, roles, navegación por teclado, foco y semántica de controles. No cambies elementos semánticos por elementos visuales equivalentes sin interacción accesible.
- Reporta defectos funcionales detectados por separado; corrígelos solo si el usuario lo pidió o el alcance ya lo autoriza.
- Evita abstraer o generalizar para escenarios futuros no requeridos. Respeta el sistema visual y las primitivas compartidas del proyecto.

## Aplicación y entrega

- Delimita la limpieza a los archivos y responsabilidades solicitados. No reformatees ni reorganices áreas ajenas al alcance.
- Consulta las instrucciones y decisiones del frontend aplicables antes de cambiar sus convenciones. La [arquitectura del frontend](../../../frontend/ARQUITECTURA.md) registra las decisiones compartidas; no las dupliques aquí.
- Revisa el flujo antes y después del cambio para identificar efectos, navegación y estados que deban permanecer iguales. Si el usuario solicita verificación, ejecuta las comprobaciones proporcionales disponibles y comunica su alcance.
- Resume qué cambió en nombres, estructura y documentación; explica decisiones no evidentes y señala por separado riesgos o comportamientos que no se verificaron.
- Si entregas código en la conversación, muéstralo completo. Si editas archivos, enlaza los archivos modificados y describe la evidencia obtenida.
