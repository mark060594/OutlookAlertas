# Tareas · Conexión a Outlook

Borrador. Todas las tareas dependen de la revisión del alcance y del plan.

## Fase 1 · Preparación

- [ ] T001 Revisar [requisitos](spec.md), [diseño](plan.md) y [checklist](checklists/requirements.md) con Marco. Registrar decisiones y autorización de la siguiente fase.

## Fase 2 · Historias del piloto

- [ ] T002 [US1] RF-01 · Exigir consentimiento explícito y vincular la identidad laboral autorizada a una única conexión.
- [ ] T003 [US1] RF-02 · Mostrar cuenta y estado. Rechazar otras identidades antes de acceder al correo.
- [ ] T004 [US2] RF-03 · Registrar el inicio de cada periodo autorizado y excluir correo previo o recibido durante una desconexión voluntaria.
- [ ] T005 [US2] RF-04 · Detener ingestión ante revocación, ofrecer reconexión con la misma cuenta y mostrar cualquier intervalo sin cobertura.
- [ ] T006 [US2] RF-05 · Al desconectar, invalidar localmente la conexión y sus eventos, retirar credenciales y gestionar la baja de la suscripción.

## Fase 3 · Verificación

- [ ] T010 Recoger por separado observaciones simuladas y reales según la [matriz QA](../qa.md). Registrar resultado, entorno, fecha, requisito y limitaciones. Cierre pendiente de evidencia.
