# Plan · Alertas de correo

Propuesta pendiente de aprobación.

## Resumen y contexto técnico

Proponer ASP.NET Core para recibir notificaciones básicas de creación en /me/mailFolders('inbox')/messages por HTTPS público. En el desafío de validación devolver el token solicitado como texto plano en el plazo de Graph. En cada entrega validar formato, suscripción activa, clientState, tipo y recurso esperado. Construir la consulta desde el recurso permitido y seleccionar solo id, from, subject, receivedDateTime. Confirmar recepción tras aceptación durable. [Webhooks de Graph](https://learn.microsoft.com/en-us/graph/change-notifications-delivery-webhooks).

Persistir con restricción única por buzón e ID inmutable de mensaje, usando el mismo formato de ID en suscripción y consultas. Publicar después de confirmar el registro. React combina historial y eventos SignalR por clave; al abrir o reconectar, suscribirse y reconciliar desde la última secuencia local confirmada. Reintentar también la conexión inicial. Si cae el navegador, el backend sigue recibiendo. [ASP.NET Core SignalR](https://learn.microsoft.com/en-us/aspnet/core/signalr/javascript-client) · [React](https://react.dev/learn).

Persistir vencimiento devuelto por Graph, renovar con margen y reintentar antes del límite. Ante vencimiento, recrear la suscripción y reconciliar desde el último deltaLink confirmado. Procesar todas las páginas y avanzar el cursor solo después de persistir el lote. Establecer línea base con corte de recepción al activar, reconciliar desde ese corte y descartar anteriores. Hacer reconciliación periódica para pérdidas silenciosas. Si el cursor caduca, revisar un intervalo acotado desde el último éxito, con solapamiento y deduplicación. Un mensaje desaparecido antes de leerlo puede ser irrecuperable: indicar cobertura parcial. [Ciclo de vida](https://learn.microsoft.com/en-us/graph/change-notifications-lifecycle-events) · [Delta por carpeta](https://learn.microsoft.com/en-us/graph/api/message-delta?view=graph-rest-1.0).

## Estructura prevista

Backend para operaciones de Graph e historial. Frontend para interacción con Marco. Pruebas independientes en tests/. Véase el [árbol previsto](../../README.md).

## Revisión previa y complejidad

Proponer retención de siete días desde la recepción, con purga del historial y evaluación independiente de claves de deduplicación. Proponer p95 de 60 segundos desde receivedDateTime hasta el primer render con navegador conectado. Medir también webhook→render para distinguir demora externa e interna. Acordar muestra y tratamiento de interrupciones con Marco antes de adoptar el objetivo. La sincronización incremental cubre pérdidas que el canal en vivo por sí solo no puede reparar.

Revisar contra la [especificación](spec.md) y la [matriz QA](../qa.md).
