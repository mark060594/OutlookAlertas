# Especificación · Alertas de correo

Borrador para revisión de Marco · 14 de diciembre de 2026.

## Escenarios de usuario y prueba

### US1 · Flujo principal (P1)

Marco quiere enterarse de cada llegada mientras trabaja y encontrarla de nuevo al regresar. Con la página abierta y conectada, un mensaje nuevo crea un aviso con remitente, asunto y hora de recepción. Repetir el evento deja una sola fila y una sola aparición en vivo.

### US2 · Continuidad y límites (P1)

Al reabrir se carga el historial retenido. Una caída del navegador y una pérdida de entrega entre Graph y el servidor se recuperan por mecanismos independientes.

## Requisitos funcionales

- RF-01 · Aceptar únicamente mensajes nuevos de Inbox dentro del periodo autorizado. Excluir correos antiguos, incluso si se mueven a Inbox.
- RF-02 · Mostrar sin recarga remitente, asunto y hora de recepción. Guardar solo esos campos y metadatos técnicos indispensables. Excluir cuerpo, vista previa y adjuntos también de diagnósticos.
- RF-03 · Garantizar un único aviso lógico por mensaje, incluso con reintentos concurrentes o solapamiento con recuperación.
- RF-04 · Al recargar, reabrir o reconectar la interfaz, recuperar la lista retenida sin repetir avisos ya visibles.
- RF-05 · Renovar la suscripción antes de vencer. Detectar huecos de entrega y reconciliar mensajes elegibles, informando si la recuperación es incompleta.
- RF-06 · Descartar eventos inválidos o ajenos antes de consultar el mensaje, guardar datos o publicar avisos.

### Entidades

Aviso (clave de mensaje y conexión, campos visibles y secuencia local), suscripción, cursor de sincronización por carpeta.

## Criterios de éxito

En QA-01 a QA-06, cada mensaje elegible recuperable produce una fila. Un duplicado y un evento inválido añaden cero filas. Un mensaje anterior al corte produce cero avisos. Ver [escenarios y evidencia requerida](../qa.md).

## Supuestos

Piloto individual sujeto al [alcance](../../README.md). Las decisiones técnicas esperan revisión en el [plan](plan.md).
