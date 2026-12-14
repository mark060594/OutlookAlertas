---
name: clean-code-fixer
description: Corrige hallazgos concretos de legibilidad en frontend y añade comentarios breves donde expliquen decisiones no evidentes. Úsala para refactorizar componentes web con responsabilidades claras y comportamiento conservado.
---

# Corrección de código frontend legible

Mejora el código frontend dentro del alcance indicado para que una persona pueda seguir su estructura, datos y comportamiento. Si el trabajo parte de una revisión, usa sus hallazgos como guía, confirma cada uno en el código actual y corrige los que sigan siendo válidos. También puedes corregir problemas claros de legibilidad detectados durante el cambio solicitado.

## Criterios de corrección

- Mantén en inglés los identificadores del código (componentes, props, hooks, funciones, tipos, variables y nombres de archivos nuevos), siguiendo las convenciones del proyecto. No traduzcas textos visibles al usuario, contenido localizado ni documentación intencionalmente escrita en otro idioma.
- Da a cada componente, hook o módulo una responsabilidad que pueda explicarse con claridad. Separa presentación, coordinación de datos y lógica solo cuando esa división haga más fácil entender o cambiar el flujo.
- Diseña componentes alrededor de conceptos reales de interfaz. Prefiere composición y contratos explícitos de props/eventos cuando aclaren el uso; evita crear capas, wrappers, hooks o abstracciones solo para cumplir una regla genérica.
- Mantén el flujo de datos y el estado predecibles. Evita duplicar estado derivable, efectos innecesarios, dependencias implícitas y transformaciones repetidas cuando una alternativa local, sencilla y equivalente mejore la lectura.
- Usa nombres descriptivos y funciones pequeñas cuando tengan una intención clara. No extraigas código únicamente por su longitud; conserva cerca las partes cuyo vínculo facilite comprender el flujo.
- Añade comentarios puntuales solo cuando expliquen el motivo de una decisión, una restricción de UI o una interacción que no resulte obvia leyendo el código. Ubícalos junto a la decisión. No repitas el nombre de la función, describas línea por línea ni agregues comentarios de relleno.
- Conserva el sistema visual, el comportamiento accesible, los estados de interfaz y las convenciones del stack. No alteres textos, estilos, navegación, contratos o reglas funcionales salvo que el hallazgo autorizado lo requiera.

## Flujo de trabajo

1. Inspecciona los archivos relevantes, el contexto de uso del componente, sus consumidores y las convenciones cercanas. Determina el comportamiento observable antes de editar.
2. Para cada hallazgo recibido, verifica que todavía exista y que la corrección esté dentro del alcance. Si ya no aplica, no fuerces un cambio.
3. Implementa refactors pequeños y coherentes, manteniendo el resultado visible, los eventos, la carga de datos y el manejo de estados equivalentes.
4. Revisa usos, imports, props, tipos y efectos después de editar. Añade comentarios únicamente donde la intención seguiría siendo ambigua sin ellos.
5. Comprueba la corrección con las verificaciones pertinentes al alcance y reporta cuáles se ejecutaron y cuáles quedaron pendientes. No agregues pruebas salvo que el usuario lo pida.
6. Resume qué hallazgos se corrigieron, qué estructura o nombres cambiaron y dónde añadiste comentarios de intención. Informa por separado los hallazgos que no aplicaban o que requerían ampliar el alcance.

No conviertas la corrección de legibilidad en una reescritura visual, una migración tecnológica o una reorganización general. Si una mejora necesaria cambiaría comportamiento o contratos fuera del alcance autorizado, deja constancia concreta y limita los cambios a lo que sí puede preservarse.
