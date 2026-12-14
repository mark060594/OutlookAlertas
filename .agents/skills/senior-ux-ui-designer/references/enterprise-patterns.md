# Criterios para interfaces empresariales

Consulta solo los patrones de la tarea. Son criterios de diseño; los campos, permisos, cálculos, estados y transiciones pertenecen a la definición del producto destino.

## Tablas y búsquedas

- Identifica qué decisión permite tomar cada columna. Mantén la identidad del registro y su acción frecuente reconocibles; alinea cantidades y diferencia valores ausentes de cero.
- Introduce búsqueda, filtros, orden o paginación según el volumen y las tareas. Haz visibles los filtros activos, el alcance de los resultados y cómo restablecerlos. Cambiar filtros no debe dejar una página vacía por conservar un número de página inválido.
- Distingue conjunto inicialmente vacío de búsqueda sin resultados y de fallo de carga; ofrece la siguiente acción pertinente.
- Las acciones masivas necesitan selección visible y alcance explícito: página, registros seleccionados o todos los resultados. Explica fallos parciales; no presentes un éxito único si solo parte se aplicó.
- Conserva filtros y posición al regresar del detalle cuando ayude a continuar. Si ocultas columnas, facilita acceder a su contenido desde otra vista o detalle.
- Una tabla de lectura no necesita comportamiento de hoja de cálculo. Añade edición de celdas solo cuando la captura repetitiva lo justifique, con confirmación, cancelación y errores comprensibles.

## Formularios

- Agrupa por tarea y secuencia de captura. Usa etiquetas visibles, instrucciones cerca del campo y formatos que ayuden a introducir el dato.
- Aclara obligatoriedad y dependencias sin exigir información innecesaria para ese paso. No sustituyas la etiqueta por un placeholder.
- Conserva entradas válidas al fallar. Relaciona errores con sus campos y lleva la atención al problema de forma comprensible; distingue validación de indisponibilidad del servicio.
- Presenta estado de envío y evita solicitudes duplicadas mientras se conoce el resultado. Un timeout no prueba que el guardado no ocurrió; la recuperación debe seguir el contrato de la operación.
- Decide qué sucede al cerrar, navegar o perder contexto con cambios sin guardar. Ofrece opciones coherentes de continuar o descartar según el impacto; no impongas confirmación a cada cambio trivial.
- No reproduzcas en la interfaz reglas financieras o de autorización inferidas del prototipo. Respeta la validación del servidor cuando exista y los límites de maquetación cuando no exista.

## Detalles y navegación

- Abre con identidad, estado relevante y acción siguiente. Agrupa datos relacionados, documentos e historial según las tareas del usuario.
- Usa pestañas para secciones equivalentes de un mismo objeto y acordeones para revelación progresiva; evita ocultar un bloqueo esencial dentro de una sección difícil de descubrir.
- Mantén origen y regreso previsibles. Si el proyecto usa URL para detalle, pestaña o modal, contempla entrada directa, recarga, historial y parámetros inválidos sin duplicar el mismo estado en varios stores.
- Explica por qué una acción no está disponible cuando sea útil y esté permitido revelar ese motivo. Distingue falta de permiso, prerrequisito incumplido y proceso en curso.

## Diálogo, panel o página

| Elección | Cuándo ayuda | Qué comprobar |
| --- | --- | --- |
| Diálogo modal | Tarea acotada que requiere atención antes de volver al contexto | Título, alcance, foco, salida y pérdida de cambios. |
| Panel lateral no modal | Consulta o edición breve manteniendo contexto e interacción de fondo | Espacio de trabajo, acceso con teclado y visibilidad del registro relacionado. Si bloquea el fondo, tratarlo como modal. |
| Página propia | Trabajo largo, múltiples subpasos o comparación que necesita espacio | Orientación, progreso y regreso al punto de partida. |

El tamaño y el dispositivo pueden cambiar la presentación sin cambiar la tarea. Evita diálogos anidados por comodidad técnica; úsalos solo si conservan orientación y foco verificables.

## Indicadores y gráficos

- Vincula cada indicador a una decisión, periodo, unidad y alcance. Un dato no disponible no es cero.
- Usa formatos y escalas comparables. Explica denominadores y límites cuando cambien la interpretación; no combines importes de distinta moneda como si fueran equivalentes.
- Elige tabla, cifra o gráfico según la comparación requerida. Acompaña el color con etiquetas y una forma accesible de obtener los datos relevantes.

## Tableros y operaciones sensibles

- Distingue etapa, estado del objeto, responsable y bloqueo cuando representen hechos diferentes. Destaca la próxima acción sin inventar transiciones automáticas.
- Un movimiento por arrastre debe tener una alternativa accesible. Cancelar restaura la situación previa; un rechazo de la operación no deja una tarjeta visualmente confirmada en un estado falso.
- En acciones con consecuencias relevantes, explica qué cambia, sobre qué objeto, y si puede revertirse. Ajusta la confirmación al impacto; muestra resultado confirmado, pendiente o incierto según la evidencia.

## Asistentes de IA

- Identifica cuándo se trata de una sugerencia y cuándo se ejecutará una acción. Permite revisar alcance y datos antes de efectos que lo requieran.
- No conviertas una respuesta de conversación en prueba de guardado o autorización. Un asistente desconectado debe explicar sus límites.
- Conserva el acceso a la tarea principal. La apertura, expansión u ocultación del panel no debe dejar contenido invisible recibiendo foco.
- Ajusta el panel al espacio disponible y conserva una forma clara de volver al trabajo. No envíes información a un servicio externo solo por añadir el componente visual de un asistente.
