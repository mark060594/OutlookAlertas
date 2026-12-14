# Tareas · Alertas de correo

Borrador. Todas las tareas dependen de la revisión del alcance y del plan.

## Fase 1 · Preparación

- [ ] T001 Revisar [requisitos](spec.md), [diseño](plan.md) y [checklist](checklists/requirements.md) con Marco. Registrar decisiones y autorización de la siguiente fase.

## Fase 2 · Historias del piloto

- [ ] T002 [US1] RF-01 · Aceptar únicamente mensajes nuevos de Inbox dentro del periodo autorizado. Excluir correos antiguos, incluso si se mueven a Inbox.
- [ ] T003 [US1] RF-02 · Mostrar sin recarga remitente, asunto y hora de recepción. Guardar solo esos campos y metadatos técnicos indispensables. Excluir cuerpo, vista previa y adjuntos también de diagnósticos.
- [ ] T004 [US2] RF-03 · Garantizar un único aviso lógico por mensaje, incluso con reintentos concurrentes o solapamiento con recuperación.
- [ ] T005 [US2] RF-04 · Al recargar, reabrir o reconectar la interfaz, recuperar la lista retenida sin repetir avisos ya visibles.
- [ ] T006 [US2] RF-05 · Renovar la suscripción antes de vencer. Detectar huecos de entrega y reconciliar mensajes elegibles, informando si la recuperación es incompleta.
- [ ] T007 [US2] RF-06 · Descartar eventos inválidos o ajenos antes de consultar el mensaje, guardar datos o publicar avisos.

## Fase 3 · Verificación

- [ ] T010 Recoger por separado observaciones simuladas y reales según la [matriz QA](../qa.md). Registrar resultado, entorno, fecha, requisito y limitaciones. Cierre pendiente de evidencia.
