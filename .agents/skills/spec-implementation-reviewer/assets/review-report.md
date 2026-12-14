# Revisión de implementación contra spec

Plantilla de salida: sustituir las indicaciones entre llaves y omitir secciones sin aplicación. No incluir requisitos inventados ni estimaciones de cobertura sin fundamento.

## Contexto

- Informe: {identificador que incluya módulo y fecha}
- Fecha: {fecha de revisión}
- Spec y fuentes: {rutas, revisión o huella si está disponible}
- Código: {rama, commit y archivos relevantes modificados/no rastreados; si no hay Git, indicarlo}
- Alcance solicitado: {módulo, recorrido y nivel: maqueta, interacción local o integrado}
- Límites y diferidos: {decisión o instrucción que sustenta cada exclusión}

## Resultado

{Conclusión limitada a lo inspeccionado. Diferenciar representación visual, comportamiento ejecutable y cumplimiento integrado.}

## Cobertura

| Requisito / criterio | Estado | Código y evidencia | Falta o límite |
| --- | --- | --- | --- |
| {ID o referencia exacta} | {estado definido por la skill} | {archivo/línea, prueba o recorrido} | {detalle concreto} |

## Hallazgos

### H-001 — {problema concreto}

- Tipo: {Desviación / Faltante del alcance / Diferido / Ambigüedad / Falta de evidencia}
- Prioridad y motivo: {impacto en el contexto actual}
- Requisito / criterio: {ID y fuente normativa}
- Evidencia: {archivo/línea o pasos, entrada y resultado observado; diferenciar inspección y ejecución}
- Resultado esperado: {comportamiento exigido por la fuente}
- Impacto: {tarea afectada y consecuencia}
- Corrección propuesta: {cambio acotado o comprobación necesaria; no reescribir el requisito}
- Verificación de cierre: {resultado observable y comprobación apropiada}
- Alcance y dependencias: {aplicable ahora, diferido o decisión requerida y su fuente}
- Estado: abierto.

{Repetir por hallazgo confirmado, conservando sus IDs. Agrupar diferidos cuando no se pierda trazabilidad.}

## Comprobaciones

| Comando / recorrido | Momento y medio | Resultado | Límite |
| --- | --- | --- | --- |
| {comprobación pertinente} | {ejecutado ahora / evidencia previa / no ejecutado; entorno real o simulado} | {resultado o impedimento} | {qué no demuestra} |

## Traspaso a corrección

- IDs aplicables al alcance actual: {lista o ninguno}.
- IDs diferidos, ambiguos o pendientes de comprobación: {lista y motivo}.
- Restricciones que debe conservar la corrección: {instrucciones vigentes relevantes}.

Al corregir, conservar los IDs y añadir por cada uno: disposición, archivos cambiados, resultado de verificación y trabajo restante. No borrar ni renumerar hallazgos para ocultar pendientes.
