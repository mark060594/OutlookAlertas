# Piloto de avisos de Outlook

Para la prueba real posterior, el backend requiere la configuración de Entra que ya verificó el acceso a Inbox y Outlook__NotificationUrl con una URL HTTPS alcanzable por Microsoft Graph. La URL debe terminar en /graph/outlook/notifications. En la publicación temporal se debe exponer exclusivamente esa ruta. La interfaz y los endpoints de historial requieren la sesión HTTPS local del propietario.

Compilar el frontend con npm.cmd run build y el backend con dotnet build backend -c Release -o backend/obj/pilot-check. Ejecutar el DLL de esa salida con --contentRoot apuntando a backend. Abrir https://localhost:5443/outlook/connect para iniciar explícitamente el piloto. Al conectar se crea una suscripción de 25 minutos. Un evento válido obtiene solo metadatos del mensaje. Los avisos anteriores a la conexión y los mensajes que no estén en Inbox quedan fuera.

El historial real queda en backend/data/outlook-alerts, separado de la demo, y se recupera tras reabrir la interfaz. Pulsar Desconectar para detener localmente la recepción y solicitar la baja en Graph. La credencial delegada queda en memoria. Si se detiene el proceso sin cerrar la suscripción, Graph la deja expirar automáticamente. El incremento actual no incluye renovación automática ni reconciliación de notificaciones perdidas.

Prueba de servicio con Graph simulado: dotnet run --project tests/outlook-pilot. Cubre alta, exclusión de correo anterior y de otra carpeta, duplicado, persistencia, señal de cambio sin datos y baja.

## Arranque en Windows

Desde la raíz ejecuta .\scripts\start-outlook-pilot.ps1. El comando compila ambos proyectos y abre un túnel temporal restringido al webhook. Reutiliza los IDs de backend/data/pilot-settings.json. Si el secreto ya está cargado en la terminal lo reutiliza. Si falta, pide el valor sin mostrarlo ni guardarlo. Para cambiar de configuración, edita el archivo local de IDs.

Abre https://localhost:5443/outlook/connect cuando el backend anuncie el puerto. La interfaz distingue recepción activa, suscripción vencida y autorización que requiere reconexión. Al terminar, pulsa Desconectar y luego Ctrl+C en la terminal del piloto para cerrar el túnel. Si ya hay otro piloto en 5081, 5082 o 5443, cierra esa instancia antes de iniciar la nueva.
## Lectura del contenido

Para probar Ver contenido, agrega Mail.Read como permiso delegado de Microsoft Graph en Entra y arranca con .\scripts\start-outlook-pilot.ps1 -ReadContent. El usuario vuelve a consentir. El backend consulta el cuerpo en texto solo cuando se abre un aviso registrado desde esta versión. Los avisos anteriores todavía se muestran en el historial. La prueba funcional de lectura requiere un correo nuevo.

El cuerpo se devuelve a la sesión autorizada con Cache-Control: no-store. Queda fuera del archivo de historial, las notificaciones SignalR y los pendientes. El permiso se mantiene delegado y la app sigue limitada al usuario y a la Bandeja de entrada del piloto.
