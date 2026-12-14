# OutlookAlertas

Piloto documental para Marco. Con la página abierta, un correo nuevo en la Bandeja de entrada de su único buzón laboral Microsoft 365 debe generar un aviso sin recargar. Al reabrir la aplicación, Marco podrá consultarlo en el historial. El piloto requiere su consentimiento específico para conectar el buzón.

Quedan fuera los mensajes anteriores a la conexión, cuerpos, adjuntos, buzones compartidos, otros usuarios o carpetas, respuestas, reglas y avisos con la página cerrada. El piloto solo requiere lectura.

## Árbol documental

```text
OutlookAlertas/
  README.md
  specs/
    index.md
    qa.md
    001-conexion-outlook/
      spec.md
      plan.md
      tasks.md
      checklists/requirements.md
    002-alertas-correo/
      spec.md
      plan.md
      tasks.md
      checklists/requirements.md
```

## Estructura prevista

```text
backend/     Conexión, suscripción, recuperación e historial
frontend/    Estado de conexión, aviso y lista
tests/       Pruebas de comportamiento, integración y navegador
```

## Orden de revisión

1. Revisar las dos especificaciones del [índice](specs/index.md) y sus listas de calidad.
2. Resolver identidad del piloto, alcance de consentimiento, política al desconectar, retención y objetivo de latencia. Aprobar explícitamente los requisitos y los planes técnicos antes de iniciar desarrollo.
3. Revisar coherencia entre requisitos, tareas y [matriz QA](specs/qa.md). Tras autorización de implementación, desarrollar conexión antes de alertas y ejecutar primero los escenarios simulados.
4. Reservar integración real para una autorización posterior de Marco. Registrar evidencia y limitaciones antes de cerrar el piloto.

## Referencias de método

Lectura selectiva en Lunebound de AGENTS.md, constitución 1.2.1 en .specify/memory/constitution.md, specs/index.md, plantillas vigentes de .specify/templates y los módulos 025-perfiles y 026-inicio-sesion (spec, plan, tasks y checklists/requirements). Se adaptan numeración por módulo, historias comprobables, revisión documental y trazabilidad. Cada plan es una propuesta y todas las pruebas están pendientes.
