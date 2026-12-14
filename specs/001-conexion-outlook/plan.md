# Plan · Conexión a Outlook

Propuesta pendiente de aprobación.

## Resumen y contexto técnico

Validar identidad por tenant y objeto de cuenta a partir de identidad verificada. Mostrar una etiqueta reconocible. Resolver con Marco la identidad esperada antes de activar. Usar exclusivamente el recurso /me de la cuenta vinculada, con carpeta Inbox fija. Proponer autorización delegada y caché de tokens protegida en backend. Para renovación sin navegador, evaluar offline_access y explicar su duración al consentir. Nunca registrar tokens ni contenido de correo.

Proponer Mail.ReadBasic delegado. La tabla de creación admite este permiso para message y delta también lo acepta. La guía general de Outlook menciona Mail.Read. Validar el permiso básico en una futura integración autorizada. Ante un rechazo, detener la conexión, registrar el motivo sin datos personales y someter cualquier ampliación a Marco. El alcance de Graph permite lectura básica más allá de Inbox: el servidor debe limitar las rutas. Excluir permisos de aplicación, compartidos, envío y escritura. [Suscripción v1.0](https://learn.microsoft.com/en-us/graph/api/subscription-post-subscriptions?view=graph-rest-1.0) · [Guía de Outlook](https://learn.microsoft.com/en-us/graph/outlook-change-notifications-overview) · [Delta](https://learn.microsoft.com/en-us/graph/api/message-delta?view=graph-rest-1.0).

Al desconectar, bloquear primero la generación vigente y solicitar baja remota antes de retirar la caché. Si la baja falla, descartar eventos residuales hasta el vencimiento. Explicar por separado cómo retirar el consentimiento en Microsoft. La revocación detectada exige nueva autorización. Propuesta para revisar: purgar historial al desconectar voluntariamente y abrir un periodo nuevo al reconectar.

## Estructura prevista

Backend para operaciones de Graph e historial. Frontend para interacción con Marco. Pruebas independientes en tests/. Véase el [árbol previsto](../../README.md).

## Revisión previa y complejidad

Confirmar la cuenta del piloto, el consentimiento necesario para trabajo en segundo plano y la política de borrado antes de desarrollar.

Revisar contra la [especificación](spec.md) y la [matriz QA](../qa.md).
