# OutlookAlertas

OutlookAlertas es el repositorio de Integración Outlook. La aplicación recibe avisos de correo nuevo en buzones autorizados de Microsoft 365, muestra su historial y permite convertir un aviso en un pendiente.

## Estado actual

El piloto local consulta Microsoft Graph para detectar mensajes nuevos en la Bandeja de entrada mientras la aplicación está abierta. Cada instancia permite conectar las cuentas laborales del mismo tenant autorizadas en la configuración local. Cada cuenta tiene su propia suscripción, historial, pendientes y canal de avisos. Con la aplicación abierta, los avisos se actualizan mediante SignalR. El historial permite consultarlos al volver a abrir la aplicación.

Desde un aviso se puede crear un pendiente, completarlo y reabrirlo. Con el permiso delegado de lectura de contenido, el usuario puede abrir el cuerpo del mensaje bajo demanda. Se verificaron avisos con correo real y se probó el lector con datos simulados. Queda pendiente validar la lectura de extremo a extremo con un correo real.

## Evolución prevista

- Validar el aislamiento con dos cuentas laborales reales. La conexión a buzones compartidos requiere un modelo de permisos adicional.
- Clasificar los correos entrantes de las carpetas vigiladas según un catálogo definido por el equipo. Se propone ejecutar el modelo de clasificación localmente en Docker y enviar a revisión los casos ambiguos.
- Aplicar reglas por categoría para crear pendientes, asignarlos o preparar borradores, y guardar un registro de la decisión y su resultado.
- Preparar la operación continua con renovación de suscripciones y recuperación de cambios tras interrupciones.

## Por qué Microsoft Graph

Graph integra el backend directamente con Exchange Online. Ofrece suscripciones para recibir avisos, acceso al mensaje con los permisos autorizados y consultas incrementales para recuperar cambios. El backend conserva el control de la deduplicación, la recuperación y la trazabilidad, y puede llamar al clasificador local. El piloto local utiliza la consulta directa y la lectura puntual. Un entorno con una URL HTTPS pública puede usar las suscripciones de Graph. La recuperación automática tras interrupciones forma parte de la evolución prevista.

[Notificaciones de Outlook en Microsoft Graph](https://learn.microsoft.com/en-us/graph/outlook-change-notifications-overview) · [Sincronización incremental de mensajes](https://learn.microsoft.com/en-us/graph/delta-query-messages)

## Desarrollo y pruebas

- `backend/` contiene la conexión a Graph, el webhook, el historial y los pendientes.
- `frontend/` contiene la interfaz de avisos, el lector y los pendientes.
- `scripts/` contiene el script de arranque del piloto local.
- `tests/` contiene comprobaciones de la demo y del piloto con Graph simulado.
- `specs/` contiene las [especificaciones iniciales](specs/index.md) y la [matriz QA](specs/qa.md). Esas especificaciones describen el alcance original del piloto.

### Configuración local

1. Usa [appsettings.example.json](backend/appsettings.example.json) como referencia para crear `backend/appsettings.Development.json`. Define los identificadores de Entra, el secreto y la lista `Outlook:AllowedAccountObjectIds` con los identificadores de las cuentas autorizadas. Establece `Outlook:Enabled` en `true` para usar el piloto y `Outlook:ReadContent` en `true` si vas a probar la lectura del cuerpo.
2. Usa [.env.example](frontend/.env.example) como referencia para crear `frontend/.env.local`. Completa las rutas públicas y el proxy de Vite. Los valores base que usa el backend están en appsettings.json. Mantén `VITE_DEMO_API_PATH` y `VITE_OUTLOOK_PATH` alineadas con `Demo:ApiPath` y `Outlook:Path` del backend. Los valores que Vite expone al navegador son públicos. Guarda los secretos en el archivo local del backend.
3. Inicia el piloto con `node scripts/launch-outlook-pilot.cjs` desde la raíz. El lanzador compila ambos proyectos, inicia ASP.NET Core en modo Development y habilita la consulta directa a Graph. El script PowerShell también puede iniciar el lanzador.

El ejemplo del backend incluye todas las claves y sus valores de referencia. Deja los datos de identidad y los secretos en Development. Configura Outlook:NotificationUrl únicamente si dispones de un receptor HTTPS público para usar las suscripciones de Graph. Las claves de Outlook:Webhook para la recepción independiente solo se usan si habilitas ese modo. Usa AllowedAccountObjectIds para las cuentas del piloto. OwnerObjectId se conserva por compatibilidad con la configuración de una sola cuenta.

Los dos archivos locales están ignorados por Git. `appsettings.json` define los valores base sin credenciales. El backend resuelve las rutas de almacenamiento respecto a su carpeta de contenido. Si cambias el origen local de Outlook o el prefijo de sus rutas, registra la URL de retorno correspondiente en Entra.

Mientras la bandeja esté abierta, su actualización periódica recupera los mensajes recibidos desde que conectaste Outlook. Para recibir avisos con la bandeja cerrada, configura un webhook respaldado por un servidor y una URL HTTPS accesible para Graph.

Para probar el piloto con Graph simulado, ejecuta `dotnet run --project tests/outlook-pilot` desde la raíz.
