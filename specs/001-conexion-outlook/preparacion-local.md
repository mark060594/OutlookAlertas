# Conexión local a Outlook

El backend inicia con Outlook deshabilitado. El escenario simulado se mantiene en el puerto 5080. El endpoint GET /outlook/status indica si el piloto está habilitado.

Para una prueba posterior autorizada, registrar una aplicación web de un solo tenant en Entra, con URI web https://localhost:5443/outlook/signin. Configurar solo el permiso delegado Mail.ReadBasic de Microsoft Graph. El backend establece el ámbito y verifica el tenant y el identificador de objeto del único usuario antes de consultar Graph.

Configurar Outlook__Enabled=true, Outlook__TenantId, Outlook__ClientId y Outlook__OwnerObjectId. Proporcionar Outlook__ClientSecret mediante el entorno local u otro proveedor seguro de configuración. El listener HTTPS de localhost:5443 requiere un certificado local válido. La ruta /outlook/connect abre el consentimiento y /outlook/status devuelve el estado. POST /outlook/disconnect con encabezado X-OutlookAlertas: disconnect cierra la sesión local.

Esta etapa comprueba GET /me/mailFolders/inbox?$select=id durante la autenticación. El token se usa en esa comprobación y queda fuera de la sesión y del almacenamiento. La sesión local tiene una vigencia de 30 minutos. El cierre local no elimina el consentimiento concedido en Microsoft Entra. El estado representa esa sesión, no una comprobación continua del consentimiento. La suscripción de avisos, la renovación y la reconexión automática quedan para el siguiente incremento.

[Permiso delegado para consultar una carpeta](https://learn.microsoft.com/en-us/graph/api/mailfolder-get?view=graph-rest-1.0)
