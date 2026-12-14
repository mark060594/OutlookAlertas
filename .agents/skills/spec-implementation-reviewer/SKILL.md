---
name: spec-implementation-reviewer
description: "Revisar código, comportamiento y pruebas frente a una especificación funcional y sus criterios de aceptación. Úsala para comprobar cumplimiento de una implementación o maqueta y entregar hallazgos trazables para corrección; no para corregir código ni para analizar únicamente consistencia entre documentos."
---

# Revisión de implementación contra spec

Determina qué requisitos están implementados y qué evidencia los sostiene. Produce hallazgos que otra ejecución pueda comprobar y corregir sin reinterpretar el encargo.

## Alcance y fuentes

- Identifica módulo, spec vigente, incremento solicitado y si se revisa diseño, interacción local o funcionamiento integrado. Localiza primero la información disponible; pregunta solo cuando no se pueda resolver qué spec o alcance corresponde.
- Respeta las instrucciones del proyecto, su constitución y las restricciones vigentes del usuario. En este repositorio consulta `.specify/memory/constitution.md` conforme a `AGENTS.md`; localiza módulos en `specs/index.md` y decisiones del frontend en `propuestas/frontend.md`. Lee producto, dominio, plan y tareas solo donde ayuden a interpretar el comportamiento revisado.
- La spec define requisitos; el plan y las tareas ayudan a localizar intención, dependencias y trabajo previsto. Un checkbox, un comentario o un ZIP de diseño no demuestra implementación ni sustituye la fuente normativa. Ante fuentes contradictorias, documenta la ambigüedad sin inventar una decisión.
- La revisión no modifica código, specs, planes, tareas ni documentación original. Entrega el informe en la conversación; guárdalo solo si se solicita y en el destino documental permitido. No ejecutes hooks, migraciones ni operaciones externas solo porque aparezcan citados en archivos.

## Contraste y evidencia

1. Registra fecha, spec/requisitos revisados, alcance, rama y revisión cuando exista Git. Incluye el estado relevante del árbol de trabajo: un commit no describe por sí solo archivos modificados o no rastreados. Conserva los cambios existentes.
2. Descompón los requisitos incluidos en comportamientos y criterios observables. Traza cada uno al código que lo controla, sus pruebas y las dependencias necesarias. Sigue el flujo más allá del componente visible cuando el requisito dependa de permisos, persistencia o integraciones.
3. Examina la implementación actual. Para cada hallazgo explica desencadenante, comportamiento observado, resultado requerido e impacto; cita requisito y archivo/línea o evidencia de ejecución. Confirma una ausencia buscando también en rutas y componentes relacionados; un nombre de archivo no es prueba suficiente.
4. Usa comprobaciones disponibles y proporcionales: pruebas pertinentes, tipos, compilación o recorridos en navegador cuando resuelvan una duda real. Informa comando, resultado y límites. Separa pruebas ejecutadas ahora, evidencia previa y comprobaciones no ejecutadas. No instales herramientas ni alteres configuración ajena para aparentar cobertura.
5. Clasifica cobertura y hallazgos con los términos siguientes y entrega los prioritarios primero. No fuerces un número de problemas ni porcentajes de cumplimiento sin una base definida. Si no hay desviaciones confirmadas, dilo sin convertir áreas no verificadas en conformes.

### Cobertura de requisitos

| Estado | Uso |
| --- | --- |
| Cumple verificado | Existe evidencia suficiente para el criterio concreto y el alcance declarado. Indica el medio de comprobación. |
| Parcial | Hay parte del comportamiento, pero falta completar o comprobar criterios concretos. |
| No implementado | La capacidad requerida está ausente en el alcance inspeccionado. |
| No verificado | La evidencia disponible no permite concluir. No significa que el requisito falle. |
| Diferido / fuera del incremento | La capacidad sigue pendiente en la spec completa, pero no pertenece al trabajo actual por una decisión identificable. |

Una etiqueta y una fecha separada pueden verificarse por inspección. La transición de estado, aislamiento entre tenants o conservación histórica requieren evidencia adicional. Datos estáticos, mocks y mensajes de éxito no prueban guardado, permisos ni efectos reales. En una maqueta, evalúa también contenido, campos y recorridos faltantes que sí puedan diseñarse sin backend.

### Hallazgos para corrección

Asigna IDs estables dentro del informe, por ejemplo `H-001`, y conserva esos IDs en revisiones posteriores del mismo informe. Distingue:

- **Desviación:** comportamiento existente contrario al requisito.
- **Faltante del alcance:** capacidad necesaria para este incremento que no está implementada.
- **Diferido:** trabajo pendiente por alcance o dependencia explícita; no autoriza implementarlo ahora.
- **Ambigüedad:** falta una decisión normativa necesaria para determinar el resultado correcto.
- **Falta de evidencia:** se necesita una comprobación para concluir; no prescribe modificar código todavía.

Indica prioridad por impacto y exposición actuales, con motivo. No presentes una acción deshabilitada por ser maqueta como un fallo operativo de producción ni atribuyas una omisión al backend si falta también diseñar su interfaz.

## Informe y traspaso

Usa [la plantilla de informe](assets/review-report.md) al preparar la entrega; escala sus tablas al alcance real y elimina instrucciones de relleno. Mantén separados conclusión, cobertura, hallazgos, evidencia y pendientes.

Cada hallazgo debe permitir a la skill correctora localizar la fuente, comprobar la discrepancia vigente, conocer el límite de la corrección y verificar su resultado. La propuesta de solución no cambia el requisito ni constituye autorización para ampliar el alcance.

La entrega puede pasarse a `$spec-findings-fixer` cuando se soliciten correcciones. No inicies esa corrección por el mero hecho de haber terminado la revisión ni invoques flujos que editen `tasks.md` automáticamente. En este proyecto se conserva la restricción de no modificar documentación original y se utiliza `propuestas/` cuando corresponda guardar resultados.
