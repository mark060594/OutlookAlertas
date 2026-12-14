# Matriz QA del piloto

Diseño de pruebas. Todos los casos están pendientes de ejecución. C y A designan respectivamente [Conexión](001-conexion-outlook/spec.md) y [Alertas](002-alertas-correo/spec.md). Registrar fecha, entorno, resultado observado y evidencia anonimizada por caso. El ensayo real requiere consentimiento específico posterior.

| Caso y modalidad | Requisitos | Preparación y estímulo | Resultado esperado y evidencia a recoger |
|---|---|---|---|
| QA-01 · Correo real | C RF-01–03, A RF-01–02 | En el buzón autorizado identificar un mensaje previo, conectar y recibir un mensaje de prueba posterior con la página abierta. | Cero avisos previos y uno nuevo sin recargar. Comparar remitente, asunto y hora. Anotar tiempos con identificadores anonimizados y verificar campos persistidos. |
| QA-02 · Duplicado simulado | A RF-03 | Entregar el mismo evento dos veces en paralelo y repetir por reconciliación. | Una fila durable y una aparición en vivo. Registrar recuentos antes y después. |
| QA-03 · Recarga y reapertura simuladas | A RF-02–04 | Mostrar un aviso, recargar, cerrar navegador, inyectar otro evento y reabrir; repetir tras corte de SignalR. | Ambos avisos aparecen una vez en la lista. La ingestión continúa sin navegador. Comparar claves y secuencias. |
| QA-04 · Suscripción vencida simulada | A RF-03,05 | Avanzar reloj hasta renovación, provocar fallo y vencimiento. Omitir webhook de un mensaje presente en la fuente simulada. | Se intenta renovar, se recrea la suscripción y delta recupera exactamente una fila. Registrar cursor y transiciones. Repetir con cursor inválido y mensaje desaparecido: señalar cobertura parcial. |
| QA-05 · Permiso revocado simulado | C RF-01–05 | Revocar acceso en el proveedor simulado, intentar renovar, reconectar con cuenta distinta y luego con la autorizada. Finalmente desconectar con evento en tránsito. | Se suspende lectura, se identifica la cuenta correcta y se solicita consentimiento. Cero eventos aceptados de la generación retirada. Registrar estados y recuentos. |
| QA-06 · Evento inválido simulado | A RF-06 | Variar por separado clientState, suscripción, recurso, forma del evento y carpeta. | Cero lecturas de mensaje, escrituras de avisos o publicaciones. Registrar motivo sin datos del correo ni secretos. |
| QA-07 · Consentimiento y corte simulados | C RF-01–05, A RF-01 | Cancelar el consentimiento, probar otra cuenta y activar con la permitida. Introducir mensajes alrededor del corte y mover un mensaje antiguo a Inbox. | Solo el nuevo dentro del periodo autorizado produce aviso. Comprobar estado visible y ausencia de suscripción al cancelar. |

Una prueba simulada puede verificar reintentos y transiciones. La compatibilidad del permiso con el tenant y la latencia de extremo a extremo requieren evidencia real.
