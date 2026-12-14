# Receptor de notificaciones del piloto

El receptor POST /graph/outlook/notifications está deshabilitado por defecto. Acepta el desafío de validación de Graph y registra recibos de eventos created para una suscripción configurada. Los recibos son independientes del historial de la simulación. Usa un directorio separado por buzón del piloto.

Configuración del receptor para pruebas locales aisladas: Outlook__Webhook__Enabled=true, Outlook__Webhook__TenantId, Outlook__Webhook__SubscriptionId, Outlook__Webhook__OwnerObjectId, Outlook__Webhook__ClientState y opcionalmente Outlook__Webhook__InboxDirectory. El secreto de correlación debe ser aleatorio y mantenerse fuera del repositorio. El recibo incluye el identificador de mensaje y el instante de recepción del evento. La carpeta predeterminada es backend/data/outlook-events y queda excluida del control de versiones.

Antes de habilitarlo con Graph real, quedan pendientes el endpoint HTTPS público aprobado, la creación y renovación de la suscripción desde la sesión delegada, el consumo de recibos con el token vigente, la comprobación de carpeta y corte temporal al recuperar el mensaje y su publicación al historial real autorizado. La sesión local actual descarta el token tras comprobar acceso. No debe usarse la interfaz de simulación para publicar datos del buzón real.

[Contrato de webhooks de Microsoft Graph](https://learn.microsoft.com/en-us/graph/change-notifications-delivery-webhooks)
