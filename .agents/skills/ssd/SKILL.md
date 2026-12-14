---
name: ssd
description: "Metodología de Desarrollo Guiado por Especificaciones (Spec-Driven Development) y Base de Conocimiento en Obsidian. Úsalo para inicializar la arquitectura de un proyecto, auditar trazabilidad entre reglas (BR-*), specs y código, o gestionar especificaciones y dominios de conocimiento."
---

# Skill: Spec-Driven Development (SSD) + Obsidian Knowledge Base

Esta skill gobierna la metodología de desarrollo desacoplado en tres capas:
1. **Base de Conocimiento (`knowledge/`):** Vault de Obsidian con el conocimiento consolidado (modelos conceptuales, reglas `BR-*`, diagramas y flujos).
2. **Especificaciones (`specs/`):** GitHub Spec Kit administrando el ciclo de vida de los cambios (`spec.md`, `plan.md`, `tasks.md`).
3. **Código y Pruebas:** Implementación real con trazabilidad estricta (`/// Spec: SPEC-XXX, Regla: BR-XXX`).

---

## 1. Inicialización de un Proyecto

Cuando el usuario solicite inicializar SSD o use el comando `Inicia SSD`:
1. Asegurar la presencia de las carpetas:
   - `docs/` con `metodologia-knowledge-base.md`.
   - `knowledge/` con `.obsidian/` (configurando `graph.json`, `core-plugins.json`, `app.json`, `appearance.json`).
   - `knowledge/Inicio.md` como hub principal con enlaces wikilinks (`[[dominio/archivo|Alias]]`).
   - `knowledge/Trazabilidad.md` como matriz de reglas vs specs vs código vs pruebas.
   - `specs/features.json` y `specs/index.md`.
   - `scripts/select_feature.ps1`.
   - `AGENTS.md` con las reglas de gobernanza del agente.

---

## 2. Estructura de Cada Dominio en `knowledge/`

Cada dominio funcional debe contener exactamente 4 archivos normativos:
- `[Dominio].md`: Hub y panorama del dominio.
- `Modelo [Entidad].md`: Entidades, campos clave, invariantes y relaciones.
- `Reglas [Dominio].md`: Reglas de negocio normativas con IDs estables (`BR-<DOM>-NNN`).
- `Flujos [Dominio].md`: Recorridos de ejecución y diagramas de secuencia Mermaid.

---

## 3. Flujo Operativo al Desarrollar

1. **Antes de programar:**
   - Leer siempre `knowledge/Inicio.md` y consultar el dominio relevante para conocer sus reglas `BR-*` vigentes.
   - Si la funcionalidad ya existe, seleccionarla con `powershell -File scripts/select_feature.ps1 -Feature <SPEC-ID>`.
   - Si es un cambio nuevo, usar el flujo de Spec Kit (`$speckit-specify`, `$speckit-plan`, `$speckit-tasks`).
2. **Durante la implementación:**
   - Documentar en código y pruebas la trazabilidad:
     ```
     /// Spec: SPEC-XXX, Regla: BR-XXX
     ```
3. **Después de implementar:**
   - Actualizar `knowledge/Trazabilidad.md` y las reglas del dominio afectado en `knowledge/`.
   - No alterar la historia de specs anteriores.
