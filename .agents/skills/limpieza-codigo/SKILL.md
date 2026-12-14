---
name: limpieza-codigo
description: Limpia y refactoriza código C# para leerlo como una receta de entradas, proceso y salida, con nombres que expresan intención y hasta tres niveles de abstracción por clase. Usar al pedir limpieza, refactorización o revisión de claridad de código C#.
---

# Limpieza de código

El resultado debe permitir leer el código como una receta sencilla: **entradas, proceso y salida**. Los nombres del código permanecen en inglés; la secuencia debe entenderse con la facilidad del lenguaje humano.

## Lectura y niveles de abstracción

- El método principal cuenta la receta con pasos que expresan intenciones concretas. En un inicio de sesión, por ejemplo: validar campos obligatorios, comprobar credenciales, generar el token y devolver el resultado. El ejemplo ilustra legibilidad, no impone una arquitectura ni cambia el flujo existente.
- Identificar primero el resultado principal que busca la clase. El bloque de PROCESO debe explicar cómo se logra ese resultado, por encima del método que lo coordina. Por ejemplo, en un servicio de tokens el foco es generar el token y sus pasos reales, no presentar cada método auxiliar o constructor como un proceso del mismo nivel. Si la clase tiene varios objetivos principales reales, documentar cada flujo correspondiente; no multiplicar bloques de PROCESO por cada método público automáticamente. Los auxiliares conservan sus comentarios XML y la explicación que necesiten.
- Evitar nombres genéricos como `Validate` o `ProcessData` cuando pueda decirse qué se valida o procesa. Si tres reglas comprueban dos campos obligatorios, `ValidateRequiredFields` comunica su propósito sin obligar a leer cada regla.
- Extraer métodos cuando aporten claridad a la receta. No crear envoltorios, clases ni pasos solo para completar una estructura. Una lógica breve puede permanecer en el método si se entiende mejor así.
- Contar los niveles de abstracción **por cada clase**, no por toda la cadena de llamadas entre clases. El máximo es tres: paso principal, pasos secundarios y detalles terciarios. Uno o dos niveles son suficientes cuando el flujo ya es coherente; no hay que llegar a tres.
- Cuando una responsabilidad necesite más profundidad, evaluar trasladarla a otra clase o módulo con propósito propio. Por ejemplo, la generación compleja del token puede vivir en una clase dedicada y aparecer como un solo paso comprensible desde el inicio de sesión. No fragmentar por obligación si no mejora la comprensión.
- Organizar cada clase con los métodos principales arriba en `#region Métodos principales` y los auxiliares abajo en `#region Métodos accesorios`, cerrando cada región con `#endregion`. Usar literalmente esos títulos. Mantener el orden de lectura de la receta dentro de cada grupo y respetar las restricciones sintácticas del lenguaje; no crear métodos ni regiones vacías para rellenar la estructura.
- Nombrar las regiones de miembros según su contenido, por ejemplo `Constantes`, `Campos` o `Propiedades principales`; evitar títulos vagos de estado interno como «Estado de firma». Separar o combinar categorías solo cuando ayude a leer los miembros reales.
- Incluir un comentario de bloque grande y visible **encima de cada método principal, fuera de su cuerpo**, con el encabezado `PROCESO`, nunca `RECETA`. Colocarlo antes de su documentación XML para que esta siga unida a la declaración y sus atributos. Enumerar en español `Paso 1`, `Paso 2`, `Paso 3`, etc., y poner entre paréntesis el nombre exacto del método que se llama en ese paso. Los pasos deben corresponder a las llamadas reales en su orden real, con las condiciones pertinentes; no inventar llamadas ni exigir tres pasos si el flujo tiene otra cantidad.

  ```csharp
  /*
   * PROCESO: INICIO DE SESIÓN
   * Paso 1: Validar los campos obligatorios (ValidateRequiredFields).
   * Paso 2: Comprobar las credenciales (CheckCredentials).
   * Paso 3: Generar el token de acceso (GenerateAccessToken).
   */
  ```

  Este ejemplo muestra el formato; adaptar los pasos y los nombres al flujo real del método.
- Conservar también una explicación numerada de los pasos de cada método accesorio, encima del método y antes de su XML. El encabezado debe expresar su intención en lenguaje humano y en español, por ejemplo `PASOS: PREPARAR EL SERVICIO DE TOKENS` para un constructor o `PASOS: CREAR UNA CREDENCIAL DE RENOVACIÓN` para una operación de renovación. No usar encabezados como «Pasos del método CreateRefreshCredential» ni copiar el identificador como título. Usar también lenguaje humano en los títulos de PROCESO. Dentro de cada paso, referenciar entre paréntesis las llamadas reales. Una asignación directa se describe como tal, sin inventar llamadas. Estos pasos detallan la operación auxiliar y no sustituyen el PROCESO del objetivo principal ni colocan todos los métodos al mismo nivel conceptual. Un método sencillo puede tener un solo paso.
- Separar secciones internas relevantes con comentarios de banda, sin repetir lo que ya explica un nombre claro:

  ```csharp
  // ── Validación de campos obligatorios ────────────────────
  ```

### Flujos de casos de uso

- Todo método público que represente una operación de aplicación o caso de uso debe leerse como una secuencia breve de pasos de intención clara. Su función es orquestar el flujo, no contener todos sus detalles de implementación.
- Extraer a métodos privados cada etapa funcional relevante del flujo cuando hacerlo permita entender el propósito sin leer sus detalles. Una etapa puede comprender preparación de datos, validación, obtención de contexto, aplicación de una regla, modificación de estado, persistencia, comunicación con una dependencia o construcción del resultado, según corresponda al caso.
- Cada método privado debe reunir las instrucciones consecutivas necesarias para completar una responsabilidad concreta y tener un nombre que exprese esa responsabilidad. No crear métodos para líneas aisladas, delegaciones sin significado propio ni pasos cuya extracción no mejore la lectura.
- El método público y sus auxiliares deben conservar una jerarquía de abstracción coherente: el primero muestra el flujo de alto nivel y los privados desarrollan sus pasos. No superar tres niveles de abstracción por clase.
- El bloque `PROCESO` del método público debe describir sus pasos directos y en el orden real. Cada método privado debe documentar con `PASOS` su propio flujo cuando necesite más de una operación para cumplir su responsabilidad.
- La separación en métodos no puede alterar el contrato, el orden de efectos, la autorización, las reglas de negocio, la persistencia, la auditoría, las transacciones ni el manejo de errores existente.

Ejemplo breve de la forma esperada:

```csharp
/*
 * PROCESO: REGISTRAR UNA OPERACIÓN
 * Paso 1: Preparar datos válidos y autorizados (PrepareOperationAsync).
 * Paso 2: Aplicar la regla de negocio (ApplyOperationRules).
 * Paso 3: Persistir el resultado (SaveOperationAsync).
 * Paso 4: Construir la respuesta (BuildOperationView).
 */
/// <summary>
/// Registra una operación después de preparar sus datos, aplicar sus reglas y conservar el resultado.
/// </summary>
/// <param name="input">Datos de entrada de la operación.</param>
/// <param name="cancellationToken">Cancelación de la operación.</param>
/// <returns>Resultado disponible para el consumidor del caso de uso.</returns>
public async Task<OperationView> RegisterAsync(
    RegisterOperationInput input,
    CancellationToken cancellationToken)
{
    OperationPreparation preparation = await PrepareOperationAsync(input, cancellationToken);
    Operation operation = ApplyOperationRules(preparation);
    await SaveOperationAsync(operation, cancellationToken);
    OperationView view = BuildOperationView(operation);

    return view;
}
```

Los métodos privados contienen los detalles de cada paso; sus nombres y la cantidad de pasos dependen del flujo real.

## Nomenclatura y estructura en C#

- Nombres descriptivos en inglés para clases, métodos, variables, parámetros y constantes, sin abreviaciones que oculten la intención.
- Declarar tipos explícitos; no usar `var`.
- Usar `private const` o `private static readonly`, según corresponda, para cadenas o valores literales repetidos o con significado de negocio.
- Usar llaves en todos los bloques, incluso si contienen una sola línea.
- Separar con líneas en blanco los pasos o procesos distintos dentro de un método: entradas, validaciones, consultas, transformaciones y salida, según el flujo real. Mantener juntas las instrucciones del mismo paso. Evitar tanto bloques pegados sin separación visual como espacio excesivo entre instrucciones relacionadas; respetar el formateador del proyecto.
- Mantener métodos cortos con una sola responsabilidad. Si un bloque necesita una explicación para entender su propósito, evaluar un método privado con nombre descriptivo.
- Preferir expresiones `switch` cuando se evalúen variantes del mismo concepto y mejoren la lectura.
- Eliminar duplicación de lógica mediante métodos reutilizables cuando represente la misma responsabilidad.

## Robustez y conservación del comportamiento

- Manejar nulos y vacíos explícitamente con retornos tempranos cuando sean válidos para el contrato existente.
- Usar patrones modernos apropiados: `is null`, `is not null`, `out`, `??`, `?.`, `string.IsNullOrWhiteSpace`, `nameof`, pattern matching y operaciones de `Math` cuando conserven la semántica. No introducirlos por cumplir una lista.
- Conservar resultados, efectos, orden relevante, contratos públicos y manejo de errores especificado. No modificar reglas funcionales bajo la apariencia de limpieza.
- Cuando no exista manejo de error especificado, preferir `false`, `null` o un valor neutro apropiado al contrato; no inventar excepciones sin documentar. Esto no autoriza ocultar errores existentes, convertir fallos en éxito ni permitir autenticación o autorización ante datos inválidos.
- Documentar en XML las excepciones que se lancen. Si un cambio en errores, nulos o retornos alteraría el comportamiento, señalarlo como decisión funcional antes de aplicarlo.
- Reportar problemas de lógica o bugs detectados sin corregirlos salvo que el usuario lo solicite.

## Documentación

- Documentación XML en español en todos los métodos públicos y privados del alcance modificado.
- Incluir `<summary>` con el propósito y el porqué del método.
- Incluir `<param>` y `<returns>` en métodos no triviales cuando correspondan a su firma, y `<exception>` para las excepciones lanzadas.
- Todos los comentarios deben estar en español, sin excepción: XML, comentarios de línea o bloque y comentarios de banda. Usar también títulos de regiones en español; mantener los identificadores del código en inglés.
- Comentar las constantes para explicar su propósito en el flujo o la regla que representan, sin limitarse a repetir su nombre o valor.
- Incluir comentarios internos en español que orienten la lectura de entradas, proceso y salida y expliquen decisiones relevantes. Los comentarios acompañan la receta; no sustituyen nombres concretos ni justifican conservar bloques complejos.

## Aplicación y entrega

- Delimitar los archivos y cambios solicitados. Si el alcance es una pull request, no extender la limpieza a cambios ajenos ni al repositorio completo.
- Respetar las reglas vigentes del proyecto y sus fuentes normativas; no duplicarlas en esta skill.
- Identificar problemas de claridad y aplicar las reglas conservando comportamiento. Ejecutar compilación y comprobaciones pertinentes al cambio, informando qué se verificó y qué quedó sin verificar.
- Si se entrega código en la conversación, mostrarlo completo, sin omisiones como «resto igual». Cuando se trabaje directamente sobre archivos, ofrecer enlaces a los archivos completos y un resumen que permita revisar el resultado.
- Resumir los cambios por nomenclatura, estructura, robustez y documentación. Explicar decisiones no obvias y señalar posibles problemas funcionales por separado.
- No publicar, aprobar ni fusionar solicitudes como consecuencia implícita de una limpieza de código.
