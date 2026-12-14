---
name: clean-code-review
description: Revisa código frontend para detectar problemas concretos de legibilidad, responsabilidades, composición de componentes, estado y consistencia del idioma. Úsala cuando se solicite una revisión de calidad o Clean Code en interfaces web.
---

# Revisión de código frontend legible

Revisa el código frontend solicitado para determinar si una persona puede entender con facilidad qué presenta la interfaz, qué acciones permite y cómo fluye la información. Basa los hallazgos en el código y convenciones del proyecto; no impongas una arquitectura ni patrones por moda.

## Alcance de la revisión

- Examina nombres de componentes, funciones, hooks, variables, props, tipos y módulos: deben comunicar intención y estar en inglés, de acuerdo con las convenciones del código. Señala de forma consistente los nombres en otros idiomas dentro del código, sin exigir traducir contenido visible al usuario ni documentación cuya localización sea deliberada.
- Evalúa si cada componente, hook y módulo tiene una responsabilidad comprensible. Detecta componentes que combinan responsabilidades independientes —por ejemplo presentación, carga de datos, coordinación de navegación y reglas de dominio— solo cuando esa mezcla dificulta cambios, pruebas o comprensión.
- Revisa composición: componentes pequeños deben representar conceptos de UI reutilizables o límites que aclaren el flujo. Evita recomendar extracción por cantidad de líneas o fragmentación que oculte el flujo entre demasiados archivos.
- Considera dónde viven estado, efectos y transformaciones. Señala estado duplicado o derivable, efectos con responsabilidades mezcladas, dependencias ocultas y lógica de negocio alojada en la vista cuando realmente afecte su legibilidad o mantenimiento.
- Revisa props, eventos y contratos entre componentes: nombres claros, datos mínimos necesarios, flujo predecible y acoplamiento razonable. Sugiere patrones de composición solo si resuelven una complejidad observada y encajan con el stack existente.
- Revisa estados de UI relevantes (carga, vacío, error, éxito y deshabilitado), accesibilidad y comportamiento responsive cuando el código bajo revisión los incluya o sean necesarios para interpretar correctamente el componente.
- Comprueba comentarios: deben aclarar una decisión, restricción o comportamiento no evidente. Señala comentarios que repiten el código o están desactualizados; no pidas comentarios por cada componente o línea.
- Identifica duplicación que pueda divergir, condicionales difíciles de seguir, abstracciones prematuras y código muerto con evidencia local. No confundas preferencias de estilo con defectos de comprensión.

## Método y límites

1. Identifica el alcance pedido y lee las convenciones y componentes vecinos que sean necesarios para entenderlo.
2. Sigue los datos desde sus entradas (props, estado, eventos o respuesta de servicio) hasta el resultado visible o el efecto producido.
3. Reporta solo hallazgos accionables que afecten comprensión, responsabilidad, consistencia o comportamiento observable. Separa los errores funcionales de las mejoras de legibilidad.
4. Ordena por severidad y cita archivo y líneas concretas cuando sea posible. Explica el problema, por qué dificulta entender o cambiar el código y una dirección de mejora sin escribir una solución extensa.
5. Si no hay hallazgos respaldados, dilo explícitamente e indica el alcance inspeccionado y cualquier límite.

Preserva comportamiento, contratos, diseño visual y convenciones existentes. No refactorices ni modifiques archivos en una revisión. No infieras requisitos visuales o funcionales ausentes de la evidencia. No exijas un patrón de componentes particular; el patrón correcto es el que hace explícitos propósito, datos y responsabilidades con la menor complejidad razonable.
