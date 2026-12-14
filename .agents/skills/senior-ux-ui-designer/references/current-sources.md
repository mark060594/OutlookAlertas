# Fuentes y actualización con criterio

Consulta las fuentes cuando la tarea dependa de un estándar, comportamiento de biblioteca, compatibilidad, versión o recomendación actual. Para decisiones estables y locales, usa primero el producto y sus componentes. Este archivo no es una lista de tendencias ni realiza actualizaciones automáticas.

## Fuentes consultadas al crear la skill

Fecha de consulta: **2026-11-12**. Los enlaces permiten consultar la fuente; su contenido futuro puede cambiar.

| Fuente | Tipo y uso | Límite |
| --- | --- | --- |
| [W3C: WCAG 2.2](https://www.w3.org/TR/WCAG22/) | Estándar; objetivo de accesibilidad AA y criterios aplicables. | Leer nivel, excepciones y alcance; no inferir conformidad desde una lista parcial. |
| [WAI APG: diálogo modal](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/) | Guía de interacción, foco y semántica. | El patrón no sustituye la evaluación del componente implementado. |
| [WAI APG: pestañas](https://www.w3.org/WAI/ARIA/apg/patterns/tabs/) | Guía de selección, teclado y relación con paneles. | Ajustar activación a la latencia y al contenido real. |
| [NN/g: heurísticas de usabilidad](https://www.nngroup.com/articles/ten-usability-heuristics/) | Marco heurístico para examinar orientación, control, consistencia y recuperación. | No es investigación realizada con los usuarios del producto. |
| [Tailwind: variables de tema](https://tailwindcss.com/docs/theme) | Documentación técnica; relación entre tokens y utilidades. | Comprobar la versión instalada antes de aplicar sintaxis. |
| [shadcn/ui: theming](https://ui.shadcn.com/docs/theming) | Documentación del sistema; tokens semánticos y variables CSS. | Respetar variantes y primitivas que usa el proyecto concreto. |
| [Base UI: accesibilidad](https://base-ui.com/react/overview/accessibility) | Documentación de componentes y responsabilidades de integración. | La biblioteca cubre parte de la interacción; etiquetas, contraste y contexto siguen requiriendo trabajo. |

La identidad inicial procede de la inspección estática del ZIP descrita en [visual-system.md](visual-system.md), no de estas páginas. Ninguna fuente consultada demuestra que su estilo mejore métricas del ERP.

## Al fundamentar una decisión nueva

1. Formula el problema concreto y comprueba las convenciones del producto.
2. Abre la fuente primaria vigente que responda a esa decisión. Para código, usa documentación oficial compatible con la versión instalada; para accesibilidad, W3C/WAI. Usa NN/g como marco de UX, distinguiendo heurística y estudio empírico.
3. Registra título, enlace, fecha de consulta, punto relevante, aplicabilidad y límite junto a la decisión, en el destino establecido para el proyecto. No dupliques fuentes en varios documentos.
4. Separa requisito normativo, evidencia de usabilidad, criterio heurístico y preferencia estética. Una tendencia solo se propone si resuelve el problema sin perjudicar claridad, accesibilidad o coherencia.
5. Verifica el resultado con medios disponibles. Si no hay internet, informa qué parte no se contrastó y trabaja con principios consolidados, sin afirmar que una versión o tendencia está actualizada.

No se requiere una suscripción, integración externa, publicación ni investigación de usuarios para invocar esta skill. Cualquiera de esas acciones conserva las autorizaciones y límites de la tarea original.
