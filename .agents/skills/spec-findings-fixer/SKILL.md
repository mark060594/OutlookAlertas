---
name: spec-findings-fixer
description: "Corregir la implementación a partir de hallazgos de una revisión contra spec, revalidando cada hallazgo y comprobando su cierre. Úsala cuando se solicite resolver resultados de una auditoría de implementación; no para cambiar requisitos, adelantar trabajo diferido ni declarar cumplimiento sin evidencia."
---

# Corrección de hallazgos contra spec

Convierte hallazgos vigentes en correcciones acotadas y verificadas, preservando su relación con la spec y el alcance solicitado.

## Entrada y autorización

- Localiza el informe indicado, adjunto o disponible en la conversación. Admite el informe de `$spec-implementation-reviewer` y revisiones equivalentes: deben permitir identificar requisito, evidencia, discrepancia y alcance. No exige que la otra skill esté instalada.
- Si existen varios informes candidatos y no puede inferirse cuál corresponde, pide identificar el informe. Si faltan datos esenciales de un hallazgo, verifica sus fuentes antes de pedir aclaración; no inventes el resultado esperado.
- Si se solicita revisar y corregir en un mismo encargo sin informe previo, documenta primero los hallazgos y su evidencia antes de editar. Utiliza la skill revisora si está disponible. No conviertas una petición de opinión o revisión en autorización para corregir.
- Pedir corregir los hallazgos autoriza los cambios locales necesarios dentro del alcance establecido. No requiere confirmar cada edición reversible. Despliegues, servicios externos, cambios normativos o acciones que excedan ese alcance conservan sus requisitos de autorización.

## Revalidar antes de editar

1. Consulta las instrucciones y fuentes normativas pertinentes del proyecto. En este repositorio aplica `AGENTS.md` y la constitución, localiza la spec en `specs/index.md` y conserva las decisiones de `propuestas/` y las restricciones vigentes del usuario.
2. Comprueba rama y estado de trabajo y conserva cambios preexistentes. Compara la revisión del informe con el código actual; las rutas, líneas, pruebas o requisitos pueden haber cambiado, incluso sin cambiar el commit. Reproduce o inspecciona cada discrepancia en su ubicación vigente.
3. Mantén los IDs del informe y determina cuáles corresponden al encargo. Para una **desviación** o **faltante del alcance**, confirma primero la fuente y el resultado esperado. Para **falta de evidencia**, realiza la comprobación pertinente antes de decidir modificar código. Para **diferidos**, conserva la dependencia y la decisión de alcance. Para **ambigüedades**, pide solo la decisión necesaria y continúa con los hallazgos independientes.
4. Si un hallazgo ya está resuelto o no se confirma, informa la evidencia y no fuerces un cambio. Si la solución propuesta por el informe contradice la spec, corrige según la fuente vigente y explica la diferencia; un informe no es una nueva autoridad normativa.

## Corregir y comprobar

- Implementa la solución más sencilla que cierre el comportamiento identificado, reutilizando arquitectura y componentes existentes. Agrupa cambios relacionados cuando facilite mantenerlos y evita refactorizaciones ajenas.
- No cambies la spec, la constitución, los criterios de aceptación ni las pruebas para acomodarlos al comportamiento incorrecto. Actualiza una prueba cuando su expectativa se demuestre obsoleta frente a la fuente vigente; conserva la evidencia de ese motivo.
- Respeta incrementos de diseño y dependencias aplazadas. Si el backend está diferido, completa únicamente el alcance de interfaz autorizado. No inventes permisos, catálogos, contratos, respuestas de API ni éxitos persistidos para cerrar hallazgos. Datos estáticos de diseño solo cuando estén permitidos, identificados y sin presentarlos como integración.
- Comprueba según el hallazgo: flujo afectado y regresiones relevantes, tipos, compilación o controles establecidos. Añade una prueba cuando prevenga una regresión significativa, sin exigir cantidades ni un archivo por cambio. Para cambios visuales revisa la tarea en navegador si hay herramientas permitidas; declara la limitación si no puede ejecutarse.
- Distingue fallo introducido, fallo previo y entorno no disponible. Un impedimento de verificación no convierte el hallazgo en corregido y verificado. No alteres infraestructura o configuración ajena para forzar un resultado favorable.
- Revisa efectos relacionados y el diff final dentro del alcance. No repitas comprobaciones ya aprobadas salvo que cambios nuevos o dudas pendientes lo justifiquen. Si una corrección falla, diagnostica y ajusta; no repitas una operación idéntica sin evidencia nueva. Si exige una dependencia o decisión no disponible, registra el impedimento y continúa con lo independiente, sin ampliar el encargo.

## Cierre por hallazgo

Entrega una tabla con **ID, disposición, cambio/evidencia, verificación y pendiente**. Usa disposiciones explícitas:

| Disposición | Evidencia necesaria |
| --- | --- |
| Corregido y verificado | Cambio aplicable y resultado observable comprobado frente al criterio. |
| Corregido, no verificado | Cambio realizado, con la comprobación faltante y su impedimento. |
| Ya resuelto | El código actual ya satisface el hallazgo, con evidencia. |
| No confirmado / no procede | La evidencia actual no sostiene el hallazgo o queda fuera de la fuente aplicable; explicar cuál. |
| Pendiente / diferido | Dependencia, decisión, alcance o comprobación restante identificados. |

Conserva el informe original y sus IDs. Si se solicita actualizar un informe guardado y está permitido, añade la resolución sin borrar la evidencia inicial. En este proyecto no se modifica documentación original: los registros autorizados van en `propuestas/`. Si el resultado solo está en la conversación, entrega allí el cierre sin crear documentación innecesaria.

La corrección termina cuando todos los hallazgos aplicables al encargo tienen una disposición sustentada y se completaron las verificaciones disponibles necesarias. Los pendientes deben quedar explícitos, no contarse como resueltos. No declares toda la spec cumplida por cerrar una lista parcial. Si se solicita una revisión posterior, contrasta de nuevo el alcance y sus criterios con la skill revisora disponible, sin crear un ciclo automático e ilimitado entre skills.
