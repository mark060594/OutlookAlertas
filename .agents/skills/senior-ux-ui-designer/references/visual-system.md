# Sistema visual observado en el ERP de referencia

Inspección: 2026-11-12, únicamente código. Fuente: `leasing-erp-interface-design.zip`, raíz interna `leasing-erp-interface-design/`.

SHA-256 del archivo recibido: `9acde2ac0deaac189d515ca55d8e0987b3116d794e967be3a72fdd11a7e2a61d`.

Las rutas siguientes pertenecen al contenido del ZIP y se expresan sin su carpeta raíz. Esta síntesis es autosuficiente: no requiere conservar el archivo ni acceder a su ubicación original. No incluye datos de ejemplo ni reproduce el proyecto.

## Tokens confirmados por lectura

Fuente de todos los valores de esta tabla: `app/globals.css`, bloques `:root`, `.dark` y `@theme inline`.

| Propósito | Tema claro | Tema oscuro declarado |
| --- | --- | --- |
| Fondo | `--background: oklch(1 0 0)` | `oklch(0.145 0 0)` |
| Texto principal | `--foreground: oklch(0.145 0 0)` | `oklch(0.985 0 0)` |
| Tarjeta / popover | `--card`, `--popover: oklch(1 0 0)` | `oklch(0.205 0 0)` |
| Acento principal verde azulado | `--primary: oklch(0.47 0.085 195)` | `oklch(0.8 0.09 195)` |
| Texto sobre principal | `--primary-foreground: oklch(0.985 0 0)` | `oklch(0.205 0 0)` |
| Superficie secundaria | `--secondary`, `--muted`, `--accent: oklch(0.97 0 0)` | `oklch(0.269 0 0)` |
| Texto secundario | `--muted-foreground: oklch(0.5 0 0)` | `oklch(0.708 0 0)` |
| Borde / entrada | `--border`, `--input: oklch(0.922 0 0)` | Blanco con alfa 10% / 15% |
| Destructivo | `--destructive: oklch(0.577 0.245 27.325)` | `oklch(0.704 0.191 22.216)` |
| Foco | `--ring: oklch(0.708 0 0)` | `oklch(0.556 0 0)` |
| Radio base | `--radius: 0.625rem` | Mismo radio |

Los radios derivados multiplican la base por 0.6, 0.8, 1, 1.4, 1.8, 2.2 y 2.6 para `sm` a `4xl`. El equivalente de la base es 10 px si la raíz vale 16 px; no se midió el tamaño renderizado.

Los tokens `chart-1` a `chart-5` son neutros, no una paleta categórica multicolor. No existe una declaración global de tokens `success`, `warning` o `info` en ese archivo: crearlos sería una propuesta, no una observación.

## Tipografía y escala observadas

- `app/layout.tsx` importa y llama a `Geist` y `Geist_Mono` mediante `next/font/google`. `@theme inline` declara `Geist` / `Geist Fallback` y `Geist Mono` / `Geist Mono Fallback`. No se comprobó la fuente efectiva del navegador; los objetos de fuente no se aplican explícitamente como clase o variable en ese layout.
- Títulos de módulo: `text-2xl font-semibold tracking-tight`; se repiten en las listas y detalles de Clientes, Cotizador y Expedientes.
- Texto de interfaz: principalmente `text-sm`; metadatos `text-xs text-muted-foreground`. Identificadores usan `font-mono`; importes y contadores, `tabular-nums`, con alineación derecha cuando se comparan cantidades.
- `components/ui/button.tsx`: alturas `h-6`, `h-7`, `h-8` y `h-9`; variantes default, outline, secondary, ghost, destructive y link. Iconos normalmente `size-4` y menores en controles pequeños.
- `components/ui/input.tsx`: `h-8`, `rounded-lg`, borde semántico, tamaño de texto base y `md:text-sm`, estados de foco e invalidez.

La densidad compacta es un patrón observado, no una obligación de fijar todas las alturas ni una prueba de accesibilidad.

## Composición y componentes

| Patrón observado | Fuente del ZIP | Criterio de reutilización |
| --- | --- | --- |
| Área de módulo centrada, `max-w-7xl`, `gap-6`, `px-4 py-6 md:px-6` | `components/clientes/clientes-list.tsx`, `cliente-detail.tsx`; `components/cotizador/lista-cotizaciones.tsx`; `components/expedientes/bandeja.tsx` | Mantener márgenes y jerarquía comunes, ajustando el espacio a la tarea. |
| Título, descripción y acciones que se reordenan con el ancho | Listas de Clientes y Cotizador | Conservar una cabecera reconocible sin imponer botones que el caso no necesita. |
| Tabla dentro de `rounded-xl border bg-card`, fila con hover sutil | `components/ui/table.tsx` y listas de módulos | Priorizar alineación y lectura; comprobar etiquetas y acceso al detalle con teclado. |
| Detalle con resumen, identificadores, estados y pestañas de línea | `components/clientes/cliente-detail.tsx`, `components/expedientes/expediente-detail.tsx` | Mostrar primero identidad y siguiente tarea, con información secundaria agrupada. |
| Captura y alternativas en dos columnas a partir de `lg` | `components/cotizador/cotizacion-editor.tsx`, `alternativas-panel.tsx` | Favorecer comparación sin perder captura; apilar cuando el ancho no permita leer. |
| Diálogo compacto, título, descripción y pie con acciones | `components/ui/dialog.tsx`, `components/clientes/nuevo-cliente-dialog.tsx` | Mantener la tarea acotada; revisar foco, desplazamiento y cambios sin guardar. |
| Tablero por columnas con desplazamiento; vista de listado alternativa | `components/originacion/tablero.tsx` | Conservar acceso a etapas y acciones en anchos reducidos; no confundir movimiento visual con transición autorizada. |
| Tarjeta operativa con folio, cliente, activo, importe y próxima acción | `components/originacion/operacion-card.tsx` | Mantener pistas útiles para decidir qué atender; no copiar estados o umbrales como reglas. |
| Encabezado compacto y lanzador; asistente expandido, lateral u oculto | `components/erp/app-header.tsx`, `erp-shell.tsx`, `assistant/assistant-panel.tsx` | Mantener orientación y control del espacio. El ejemplo oculta el asistente en móvil al elegir módulo. |
| Catálogo con secciones y ejemplos de controles, tablas, overlays y feedback | `components/catalog/component-catalog.tsx`, `components/catalog/sections/` | Revisar variantes en contexto antes de crear otra implementación. |

El lenguaje visual utiliza bordes discretos, `shadow-xs` en piezas puntuales, superficies neutrales y radios moderados. Un contenedor con sombra no es requisito para cada bloque. La utilidad de estas elecciones es una inferencia de diseño, no un resultado de investigación de usuarios.

## Stack y comportamiento: límites de la referencia

- `package.json` declara Next.js 16.4.3, React 19, Base UI, shadcn y Lucide. `components.json` indica `base-nova`, base neutral, variables CSS e iconos Lucide. Son datos del ejemplo; no autorizan migrar el framework del producto destino.
- `app/layout.tsx` fija `lang="es-MX"`, clase `light`, `colorScheme: 'light'` y notificaciones claras. Hay valores oscuros y una media query, pero la clase `light` desactiva esa selección automática en el layout observado. Oscuro declarado no equivale a modo oscuro activo o validado.
- `lib/format.ts` usa `Intl` con `es-MX` y MXN. El proyecto destino conserva su moneda y contrato de fechas; esta referencia no establece cálculo, impuestos ni redondeo de negocio.
- Los módulos revisados usan estado local, datos iniciales y selectores de sesión simulada. No hay evidencia de autenticación, permisos de servidor, persistencia, envío documental ni integraciones reales.
- `erp-shell.tsx` guarda el módulo seleccionado en estado local. No se observó `useSearchParams` en los componentes; los enlaces directos a detalles y modales no son una capacidad demostrada por ese código.
- En anchos reducidos algunas columnas de Clientes se ocultan. La referencia no demuestra una vía alternativa de acceso a todos esos datos; comprobarlo antes de conservar el patrón.
- No se ejecutó ni modificó el proyecto del ZIP. No se verificaron apariencia renderizada, contraste, carga efectiva de fuentes, adaptación, teclado ni conformidad WCAG. Los imports y las clases CSS no prueban esos resultados.

## Evolución propuesta

Conservar tokens semánticos, tipografía declarada, jerarquía y densidad cuando funcionen en el producto destino. Ajustar controles, estados, navegación o contraste con evidencia concreta del problema. Revisar la interacción real del diálogo, tablero y tabla, no solo su aspecto.

Reutilizar el sistema sin copiar las cuentas, fixtures, validaciones financieras, permisos de demostración, dependencias de analítica o arquitectura de carpetas del ejemplo.
