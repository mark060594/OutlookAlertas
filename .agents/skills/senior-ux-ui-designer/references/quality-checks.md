# Comprobaciones proporcionales de UX, UI y accesibilidad

Selecciona las comprobaciones aplicables a la tarea. Registra resultado como comprobado, problema observado, no aplicable o no verificado, indicando el medio utilizado. Una revisión heurística no equivale a validación con usuarios.

## Antes de revisar

Identifica la tarea, la fuente de requisitos, los componentes usados y los estados alcanzables. Separa problemas del diseño de limitaciones de un prototipo sin API. No tomes los datos iniciales como evidencia de uso real.

## Recorrido principal

- Se reconoce dónde se está, qué objeto se modifica y cuál es la acción principal.
- Los controles describen acciones y consecuencias; los bloqueos indican cómo continuar cuando corresponda.
- Buscar, filtrar, abrir un detalle y regresar preservan el contexto necesario.
- Carga, vacío, búsqueda sin resultados, error, validación, envío y resultado se distinguen donde apliquen.
- El flujo no pierde entradas ni confirma efectos todavía desconocidos. Los cambios sin guardar tienen un tratamiento explícito en los puntos relevantes.

## Revisión visual y de contenido

- Tokens, variantes, alineación y jerarquía siguen el sistema del producto; cada desviación tiene un motivo concreto.
- Las cifras se comparan con facilidad; moneda, unidad y fechas son comprensibles. Identificadores y textos largos conservan una forma de consulta completa.
- Los estados llevan texto o un indicador interpretable además del color.
- Prueba contenido escaso, abundante y largo, además del ejemplo ideal. Revisa los modos de apariencia realmente disponibles.

## Accesibilidad

Objetivo: WCAG 2.2 AA, usando sus criterios aplicables. [WCAG 2.2](https://www.w3.org/TR/WCAG22/) es la fuente normativa; [APG](https://www.w3.org/WAI/ARIA/apg/patterns/) orienta patrones de interacción y no acredita conformidad por sí sola.

| Área | Comprobación |
| --- | --- |
| Lectura | Contraste de texto y elementos relevantes; verificar también estados activos e inválidos. |
| Semántica | Encabezados, etiquetas, nombres de iconos interactivos y asociaciones entre campo, ayuda y error. |
| Teclado | Completar la tarea sin ratón, con orden lógico y foco visible y no oculto. |
| Objetivos | Comprobar tamaño o separación con las excepciones aplicables; una altura compacta no basta para concluir cumplimiento. |
| Arrastre | Ofrecer otra forma de realizar la misma acción cuando se requiera. |
| Mensajes | Comunicar cambios y errores de forma perceptible, con anuncios proporcionados. |
| Adaptación | Revisar ampliación, reflujo y acceso al contenido esencial. |
| Movimiento | Respetar movimiento reducido y evitar información exclusiva de hover. |

Para un modal, comprobar entrada de foco, secuencia interna con Tab y Shift+Tab, Escape, fondo inerte y retorno apropiado al cerrar, según el [patrón de diálogo APG](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/). Al cerrar con cambios sin guardar, conservar una salida comprensible. Una alerta visual no sustituye esa gestión.

En pestañas, comprobar relación entre tab y panel, selección y navegación con teclado conforme al [patrón de pestañas APG](https://www.w3.org/WAI/ARIA/apg/patterns/tabs/). Si el contenido tarda, valorar activación manual para evitar que mover el foco dispare trabajo costoso.

## Adaptación y herramientas

- Elige anchos por cambios reales del contenido: tabla, columnas de formulario, panel lateral y navegación. Incluye un tamaño estrecho y uno amplio cuando el alcance lo requiera; no presentes una captura como validación de todos los dispositivos.
- Examina desbordamiento, pies fijos, foco cubierto y columnas ocultas. En tablas anchas puede ser necesario desplazamiento; conserva identidad y acceso a acciones.
- Usa herramientas disponibles y permitidas para renderizado, teclado y mediciones. Las comprobaciones automáticas complementan la revisión manual y las pruebas con tecnologías de asistencia.
- Un entorno DOM simulado permite comprobar comportamiento concreto, pero no acredita distribución visual, contraste, tacto, carga de fuentes o navegación real de todas las ayudas técnicas.
- Si no hay navegador o ejecución, entrega una revisión estática y enumera las verificaciones pendientes. No instales dependencias, actives servicios ni publiques el producto solo para aparentar una verificación completa.

## Registro breve de un hallazgo

Describe ubicación y evidencia, tarea afectada, impacto y ajuste recomendado. Distingue bloqueo del recorrido, problema recuperable y pulido visual. Indica el alcance de la comprobación y cualquier supuesto; evita puntuaciones o porcentajes de usabilidad sin método que los sostenga.
