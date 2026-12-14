# Especificación · Conexión a Outlook

Borrador para revisión de Marco · 14 de diciembre de 2026.

## Escenarios de usuario y prueba

### US1 · Flujo principal (P1)

Marco quiere reconocer el buzón que autoriza y poder retirar el acceso. Al cancelar el consentimiento, el estado continúa desconectado. Al aceptar con su cuenta laboral autorizada se muestra su identidad y el instante de activación. Un intento con otra cuenta se rechaza.

### US2 · Continuidad y límites (P1)

Una revocación interrumpe lecturas y pide volver a autorizar. Desconectar detiene el procesamiento incluso si llega un evento en tránsito.

## Requisitos funcionales

- RF-01 · Exigir consentimiento explícito y vincular la identidad laboral autorizada a una única conexión.
- RF-02 · Mostrar cuenta y estado. Rechazar otras identidades antes de acceder al correo.
- RF-03 · Registrar el inicio de cada periodo autorizado y excluir correo previo o recibido durante una desconexión voluntaria.
- RF-04 · Detener ingestión ante revocación, ofrecer reconexión con la misma cuenta y mostrar cualquier intervalo sin cobertura.
- RF-05 · Al desconectar, invalidar localmente la conexión y sus eventos, retirar credenciales y gestionar la baja de la suscripción.

### Entidades

Conexión (identidad estable, estado, periodo autorizado) y suscripción (identificador y vencimiento).

## Criterios de éxito

Tras cancelar o usar otra cuenta hay cero suscripciones activas del intento. Tras desconectar se aceptan cero avisos nuevos de esa conexión. Ver [escenarios y evidencia requerida](../qa.md).

## Supuestos

Piloto individual sujeto al [alcance](../../README.md). Las decisiones técnicas esperan revisión en el [plan](plan.md).
