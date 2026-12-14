# Protocolo de descubrimiento de Azure DevOps

Este protocolo es de solo lectura. Ejecútalo antes de declarar `No verificado` para Azure DevOps cuando exista una conexión `azure-devops` o una sesión autenticada en el entorno.

## Descubrir la conexión

1. Comprueba el servidor MCP de Azure DevOps y su configuración. Si revela organización, úsala; no la pidas al usuario.
2. Consulta proyectos accesibles, la identidad actual y los work items asignados a esa identidad.
3. Si el MCP no está cargado pero hay una sesión autenticada de Azure CLI, puede usarse la API oficial de Azure DevOps en modo lectura.
4. Si no hay conexión utilizable, registra el intento y la causa observable; continúa únicamente con el alcance local verificable. No actualices Azure DevOps ni publiques PRs sin una conexión utilizable.

## Localizar la jerarquía

Para cada `SPEC-NNN`, busca primero un Feature cuyo título contenga exactamente `SPEC-NNN`. Después considera descripciones, etiquetas, enlaces a la ruta relativa de la spec o descendientes que coincidan con RF/US. Recupera relaciones reales Feature → PBI → work item y, de cada elemento, ID, tipo, título, estado, asignado, iteración y padre. Conserva la relación SPEC → Feature para que varias SPECs no se mezclen.

No reconstruyas la jerarquía usando títulos repetidos como `Backend` o `Pruebas`.

## Seleccionar y reportar

- Relaciona PBIs con RF/US y tareas locales por evidencia de título, descripción o vínculo. Si solo hay coincidencia de nombre, marca la relación como `Parcial`.
- Reporta como discrepancias los PBIs sin RF/tarea, RF sin elemento remoto y work items con padre incorrecto.
- Para proponer el siguiente work item, prefiere uno asignado y `In Progress`; si no existe, el primer pendiente de la primera PBI trazable según `tasks.md`.
- Si varios work items están en progreso, selecciona el primero conforme a la secuencia de `tasks.md` y declara los demás como trabajo concurrente no seleccionado. Solo solicita dirección si la SPEC no aporta orden y no existe otra evidencia de prioridad.
- Si una tarea tiene un bloqueo, conserva su causa y dependencia, pero sigue seleccionando las siguientes tareas independientes de la misma SPEC o de las otras SPECs incluidas. Solo reporta bloqueo global cuando no quede ninguna candidata ejecutable.
- Un PR abierto, pendiente de revisión o de fusión bloquea solo las tareas que dependan de él. Después de publicar un PR, selecciona la siguiente candidata independiente; no esperes fusión ni aprobación para continuar la cola.

Nunca cambies estados, asignaciones, comentarios o relaciones durante el descubrimiento.
