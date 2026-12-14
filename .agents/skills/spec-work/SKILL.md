---
name: spec-work
description: Implementa directamente una o varias SPECs de Lune, descubriendo Features, PBIs y work items en Azure DevOps, con pruebas, PRs por grupos completos de tareas y trazabilidad. Úsala para ejecutar trabajo full stack; no para preparar plantillas o solo analizar.
---

# Implementación de SPEC ↔ Azure DevOps

Ejecuta directamente el trabajo autorizado; no generes una plantilla, brief, bloque de texto copiable ni plan paralelo. El resultado es código, pruebas, documentación responsable, evidencia, Pull Requests y actualizaciones de Azure DevOps cuando correspondan.

Una petición inmediata de análisis, diagnóstico, recomendación, revisión o redacción prevalece sobre esta skill: responde solo en ese plano y no modifiques código, Azure DevOps ni Pull Requests.

## Inicio y alcance

Si el usuario no indicó una SPEC, pregunta solamente: `¿Qué SPEC o SPECs trabajaremos? Indica su número, nombre o ruta relativa bajo specs/.`

Si indicó dos o más SPECs, pregunta antes de descubrirlas: `¿Estas SPECs forman un solo módulo o deben trabajarse como módulos independientes?`

Pregunta una vez el límite por historia/tarea si falta: `¿El alcance de cada historia/tarea será backend, frontend, integración, pruebas o full stack?` Registra la respuesta por SPEC/PBI cuando difiera. `Full stack` es el alcance recomendado; una unidad parcial no permite declarar terminada la PBI ni la Feature mientras sus áreas restantes sigan pendientes.

Pregunta una vez la cadencia de publicación si falta: `¿Cada cuántas tareas completas deseas una PR: 1, 2, 3 o 4?` Emítela como pregunta separada y espera la respuesta antes de formular la siguiente pregunta inicial. Conserva esa respuesta para las SPECs solicitadas como límite máximo estricto por PR. Una tarea nunca se parte por capa: todo backend, frontend, integración, documentación y pruebas que pertenezcan a la misma `T###` se entrega en la misma rama y PR. Si la cadencia es 2, 3 o 4, una PR agrupa exclusivamente hasta ese número de tareas completas, consecutivas y trazables a la misma PBI/User Story; nunca mezcla tareas parciales, PBIs ni SPECs. Una SPEC completa nunca es una sola PR por inferencia, aunque todas sus tareas pertenezcan al mismo módulo; solo el usuario puede cambiar explícitamente la cadencia.

Si el alcance es `full stack` o incluye integración/pruebas que requieran SQL, migraciones o recorridos HTTP reales, formula obligatoriamente y por separado antes de comenzar la implementación: `¿Debo usar la configuración efectiva de appsettings del entorno actual o proporcionarás una conexión SQL Server dedicada a desarrollo/pruebas?` Espera esa decisión antes de iniciar integración con base de datos y antes de formular la siguiente pregunta inicial; no la retrases hasta que falle una prueba o una migración. No hagas esta pregunta para frontend, backend aislado, documentación ni pruebas que no requieran base de datos.

Para todo alcance `full stack` o que incluya integración/pruebas, formula también al inicio y por separado: `¿Usamos un usuario de prueba existente o creo uno?` Sin importar la opción elegida, formula de inmediato y por separado: `¿Cuál es el correo y contraseña de prueba?` Espera ambos datos antes de descubrir o continuar. Si se creará el usuario, esos datos se usan para registrarlo; los demás campos exigidos por el contrato se generan como datos de prueba. No retrases esta decisión hasta levantar servicios, iniciar pruebas o detectar un flujo autenticado. Si posteriormente la SPEC confirma que todo el flujo E2E aplicable es público, registra que la cuenta no fue necesaria. No pidas ni uses credenciales productivas.

Una vez respondidas esas preguntas, no pidas IDs que puedan descubrirse ni autorización repetida por cada tarea. Esta skill autoriza cambios de código, pruebas, documentación responsable, estados y comentarios de Azure DevOps, y PRs de los grupos de tareas trazables definidos por la cadencia elegida. Autoriza completar y fusionar cada PR hacia `develop` únicamente después de cumplir todas sus políticas, validaciones y aprobaciones requeridas; no autoriza forzar políticas, omitir revisiones ni cambiar asignaciones, jerarquías o elementos no trazables.

Toda PR debe tener, como mínimo, una relación real de Azure DevOps con un work item trazable; mencionar un ID solo en el título o la descripción no sustituye esa relación. Da prioridad al work item hijo (la tarea amarilla) que se está entregando y vincula todos los work items hijos incluidos en el grupo. Cuando resulte útil, vincula también la PBI/User Story padre, pero nunca la uses como sustituto del work item específico si este existe. Si no puede identificarse ni crearse esa relación mediante el mecanismo disponible, no publiques la PR: conserva el cambio, registra la discrepancia de trazabilidad y continúa otras tareas independientes.

Una tarea documental sin work item hijo no se deja sin trazabilidad: valida y registra la relación permitida con su PBI/User Story o Feature. No inventes un work item ni cierres la jerarquía hasta que esa tarea documental tenga evidencia y una relación remota comprobable.

## Preflight de SPEC

Antes de implementar, genera internamente un resultado compacto de preflight: estado y clasificación de cambios locales; worktree y rama base; plantilla y validadores de PR disponibles; entorno local y configuración de pruebas utilizables; y decisiones externas pendientes. Usa `git status` para clasificar cambios como trazables de la tarea, locales de desarrollo o ajenos; preserva todos. Los certificados, descargas, resultados y configuración local solo se conservan en rutas ya ignoradas por el repositorio o fuera del worktree, sin añadirlos a PRs ni crear reglas de ignore amplias sin necesidad.

Valida la plantilla de PR antes de la primera PR y comprueba que frontend, API/Identity, puertos, certificados y base de pruebas pueden operar cuando el alcance lo requiere. Las decisiones de negocio no resueltas —por ejemplo propietario, permisos o carga inicial de catálogos— se registran antes de implementar: si bloquean el criterio, bloquean su tarea; no se sustituyen por datos de negocio inventados.

## Objetivo visible en curso

Después de identificar las SPECs y el alcance, consulta el objetivo activo de la conversación. Si no existe uno, crea un objetivo visible y concreto con esta forma: `Cerrar íntegramente SPEC-NNN — <módulo>: completar todas las tareas pendientes con backend, frontend, integración y pruebas verificables; publicar e integrar las PRs necesarias sin separar una tarea por capa; actualizar trazabilidad y cerrar work items, PBIs/User Stories y Feature al cumplir sus criterios; no finalizar mientras exista alcance abierto.` Para varias SPECs, enuméralas y conserva el mismo compromiso de cierre.

Conserva ese objetivo activo durante todo el bucle de ejecución, incluso al cambiar de tarea, crear PRs, reanudar contexto o encontrar bloqueos parciales. No lo marques completo por una tarea, una PR, una compilación ni una PBI aislada. Solo márcalo completo después de cumplir la **Puerta obligatoria de salida y cierre en Azure DevOps**. Si hay un objetivo activo distinto, no lo sustituyas ni lo cierres sin indicación del usuario; continúa la recuperación y reporta esa limitación solo si impide representar el objetivo correcto.

## Descubrimiento antes de escribir

1. Lee `AGENTS.md` raíz y los aplicables, la constitución, `PRODUCT.md`, `specs/index.md`, `knowledge/Inicio.md`, los dominios pertinentes y, de cada SPEC, `spec.md`, `plan.md` y `tasks.md`. Para PRs, inspecciona todos los archivos aplicables de `.azuredevops/`, incluida `.azuredevops/validate-pull-request.yml` y `.azuredevops/pull_request_template.md`, además de `.githooks/commit-title.mjs`. Conserva todas las rutas como relativas al repositorio.
2. Lee [el protocolo de descubrimiento](references/azure-discovery-protocol.md). Para cada SPEC, localiza Feature, PBIs, User Stories y work items reales; valida la jerarquía, asignación, dependencias, estados, PRs existentes y transiciones disponibles.
3. Inspecciona el código, contratos, pruebas y arquitectura vinculados. No confundas prototipos, mocks o datos de diseño con integración real.
4. Si el inventario local o remoto contradice información previa, conserva el hecho actual, corrige la trazabilidad en los artefactos responsables cuando corresponda y sigue con el trabajo confirmado.
5. Construye internamente una cola verificable por SPEC con la cadena `T### → work item hijo → PBI/User Story → criterio de aceptación → código → pruebas → PR`, además de áreas autorizadas y dependencias. No entregues esa cola como plantilla; úsala para ejecutar. Una marca de `tasks.md`, una prueba existente o una PR previa no acredita por sí sola el cierre de ningún eslabón.

## Recuperación autónoma entre contextos y Git

El estado persistente de la implementación está en Azure DevOps, las SPECs, `tasks.md`, Git, PRs, código, pruebas y documentación; nunca dependas de la memoria del chat anterior. Al invocarse de nuevo, reconstruye ese estado antes de elegir trabajo y continúa desde la siguiente tarea verificable.

Usa un único worktree activo por módulo/SPEC relacionada y reutilízalo para todas sus tareas, ramas y PRs secuenciales. Cambiar de tarea requiere cambiar de rama dentro de ese worktree limpio, no crear otro. Solo crea un worktree adicional si se trabaja simultáneamente en un módulo independiente o existe una incompatibilidad técnica concreta que impida reutilizar el actual; documenta el motivo y no lo uses como conveniencia para cada tarea. No crees, retengas ni multipliques worktrees por PR o por capa técnica.

En cada inicio y después de completar una PR:

1. Revisa `git status --short`, rama actual, remoto, rama de seguimiento y worktrees existentes. Conserva todo cambio no confirmado y determina si pertenece a una tarea/PR trazable; nunca lo descartes, sobrescribas, escondas ni lo mezcles por conveniencia.
2. Ejecuta `git fetch --prune origin` para conocer ramas, PRs y `origin/develop` actuales.
3. Si el checkout de `develop` está limpio y sigue a `origin/develop`, ejecuta `git pull --ff-only` para actualizarlo. Para una tarea nueva, crea una rama desde el `develop` actualizado dentro del worktree activo del módulo.
4. Si el checkout actual está sucio, tiene una tarea en curso o no puede avanzar por fast-forward, no ejecutes `pull`, rebase, merge automático, `reset --hard`, `checkout --` ni borrados. Preserva el trabajo y retoma su rama/PR trazable. Usa el mismo worktree del módulo cuando quede limpio; crea otro únicamente bajo la excepción documentada anterior.
5. Tras fusionar una PR, ejecuta de nuevo `git fetch --prune origin`, verifica que el commit está en `origin/develop` y actualiza el checkout limpio de `develop` con `git pull --ff-only` antes de iniciar la siguiente tarea.

Una PR final exclusivamente documental parte siempre de `origin/develop` actualizado, nunca de una rama ya fusionada. Antes de editar archivos compartidos como trazabilidad, inspecciona sus cambios remotos y limita el diff a la modificación documental necesaria; no ejecutes formateadores globales sobre documentos extensos ni aceptes un diff amplio sin relación directa con la tarea.

Un cambio de contexto, una conversación nueva o la ausencia de memoria previa no justifican volver a implementar, ignorar una PR existente ni detener el proceso. Usa Git y Azure DevOps como evidencia para retomar la integración funcional pendiente de backend, frontend, API, pruebas y trazabilidad.

## Reanudación de trabajo existente

Ejecuta esta revisión al inicio de cada uso, incluso si el agente ya recibió contexto previo. No empieces desde cero, no dupliques una tarea y no pidas al usuario que repita información que pueda reconstruirse.

1. Revisa por cada SPEC `spec.md`, `plan.md`, `tasks.md`, trazabilidad, código y pruebas; después contrástalos con Feature, PBI/User Story, work items, comentarios, estados y relaciones de Azure DevOps.
2. Inspecciona ramas locales/remotas y cada PR relacionada: abierta, con pipeline fallida, lista para completar, completada o abandonada; comprueba su diff, tarea `T###`, work item, políticas, aprobaciones y presencia del cambio en la rama objetivo.
3. Clasifica internamente cada `T###` como `No iniciada`, `En progreso`, `Implementada sin evidencia`, `PR abierta`, `PR con pipeline fallida`, `Lista para completar`, `Completada`, `Bloqueada` o `No trazable`.
4. Una marca de `tasks.md`, código existente, PR abierta o estado de Azure DevOps no prueba por sí solo que la tarea esté completa. Confirma criterios de aceptación, integración real, pruebas, pipeline, políticas, PR completada y evidencia antes de declararla terminada. Si ya existe backend, frontend o pruebas previos, evalúalos contra toda la SPEC: acredita únicamente lo que funcione y esté verificado, sin rehacerlo ni dejar la PBI abierta solo porque esa parte no se cambió en la rama actual.
5. Si existe una PR abierta para la misma `T###`, retómala: revisa su alcance y corrige en esa PR pruebas, pipeline, descripción, trazabilidad o evidencia faltantes. No abras una PR duplicada. Si ya fue completada, verifica el cambio en la rama objetivo antes de sincronizar `tasks.md` y Azure DevOps.
6. Si existe código de una tarea sin PR, pruebas o trazabilidad suficientes, completa únicamente la implementación o evidencia que falte en la rama y PR de su grupo. Si el estado remoto, documentación y código difieren, reporta y corrige la trazabilidad responsable conforme a la evidencia actual; no declares cierre por conveniencia.
7. A partir de esa clasificación, selecciona la siguiente `T###` independiente no completada y continúa la cola. Solo consulta al usuario si persiste una decisión funcional no definida por la SPEC.

## Sincronización de reanudación en Azure DevOps

Después de reconstruir el estado, sincroniza Azure DevOps con evidencia actual, no solo al terminar código. Actúa exclusivamente sobre los Features, PBIs/User Stories y work items trazables a las SPECs incluidas:

- Si una tarea tiene trabajo real o una PR activa, asegúrate de que su work item esté en `In Progress` cuando esa transición exista.
- Si una PR existente tiene pipeline fallida, revisión pendiente, dependencia o bloqueo material, agrega o actualiza un comentario en español con el estado real, enlace, causa y siguiente acción; no cierres el work item.
- Si una PR ya fue completada y la evidencia confirma que sus `T###` cumplen alcance y pruebas, actualiza `tasks.md`, agrega evidencia a cada work item y llévalo a `Done` solo cuando todas sus `T###` trazadas estén completas. No dejes una tarea terminada como `To Do` o `In Progress` por omisión.
- Antes de cerrar una User Story/PBI, inventaría de nuevo todos sus work items hijos —incluidos los amarillos de backend, frontend, integración y pruebas— y relaciónalos con las `T###` y criterios correspondientes. Si su código ya existía, verifica el flujo full stack y las pruebas reales, agrega evidencia y cierra ese work item aunque la rama actual solo haya aportado otra capa. Si falta una capa, intégrala y verifícala antes de cerrarlo. Cierra la PBI solo después de que cada hijo aplicable esté `Done`, todos los criterios estén verificados y sus PRs estén fusionadas; después evalúa el cierre de la Feature.
- Si una tarea no puede continuar, usa el estado equivalente a `Blocked` cuando exista y documenta causa, dependencia y siguiente acción. Si no existe ese estado, conserva el estado permitido y registra el bloqueo en comentario.
- Evita comentarios duplicados: publica una actualización cuando cambie el estado, la evidencia, la PR, el bloqueo o la siguiente acción.

## Integridad del alcance: implementar, no suprimir

La SPEC, sus criterios de aceptación y sus `T###` autorizadas definen el comportamiento que debe existir al cierre. Una tarea no se completa haciendo que el código actual parezca suficiente: si falta un caso de uso de backend, su regla de negocio, autorización, persistencia, contrato, endpoint, flujo de frontend, manejo de estados o prueba exigida, impleméntalo y verifícalo dentro del alcance. La mera existencia de una ruta, DTO, controlador, componente o prueba aislada no acredita el caso de uso extremo a extremo.

Está prohibido cerrar o rebajar una tarea, PBI/User Story o Feature eliminando, deshabilitando, ocultando o dejando sin consumidor una capacidad requerida por la SPEC —incluidos casos de uso de backend y flujos de frontend— solo para reducir el trabajo pendiente. Tampoco reclasifiques una tarea `full stack` como parcial, ni borres pruebas, endpoints o código requerido, para obtener un cierre aparente.

Solo puede retirarse un requisito funcional cuando exista una decisión de producto explícita y trazable que modifique la fuente normativa: actualiza primero `spec.md` y sus criterios de aceptación, propaga el ajuste proporcional a `plan.md` y `tasks.md`, conserva la decisión y sincroniza Azure DevOps. Hasta entonces, registra el faltante como pendiente o bloqueado y conserva abierta la jerarquía correspondiente. Eliminar código obsoleto sí está permitido únicamente después de demostrar que no satisface ni es necesario para ningún requisito vigente.

Antes de cerrar cada `T###`, comprueba de forma explícita su cadena completa: caso de uso y reglas del backend → contrato/endpoint real → consumo del frontend → datos y permisos reales → pruebas automatizadas → recorrido E2E aplicable. Si falta cualquier eslabón exigido, la tarea sigue abierta aunque otras capas hayan sido implementadas previamente.

## Integración real, sin datos simulados

En código de producción de una tarea incluida, no uses ni conserves mocks, fixtures, arreglos `design-data`, datos dummy, respuestas estáticas, servicios simulados ni estados locales para representar datos o acciones que pertenecen al backend. El frontend debe obtener y modificar datos solo mediante los endpoints reales de la SPEC y el cliente HTTP común; el backend debe aplicar las reglas, permisos y persistencia reales, sin respuestas de ejemplo ni almacenamiento en memoria para aparentar que funciona.

Los dobles, fixtures y stubs se permiten exclusivamente dentro de pruebas automatizadas, aislados de los imports y rutas de ejecución de producción. Los datos de catálogo visual o prototipo pueden mantenerse fuera del flujo productivo, pero nunca como alternativa silenciosa si falla la API.

Al trabajar una tarea full stack, localiza primero las simulaciones existentes dentro de su alcance. Sustitúyelas por la integración real o elimínalas del flujo productivo; si falta el contrato o endpoint, implementa el backend conforme a la SPEC antes de conectarlo desde el frontend. No marques una tarea, PBI o Feature como integrada mientras el recorrido use datos simulados. Verifica que una carga, mutación, permiso, error o estado vacío provenga del backend real y no de un fallback local.

## Pruebas E2E navegadas

Para toda tarea o grupo `full stack`, la verificación obligatoria incluye una prueba E2E navegada: levanta el frontend y la API locales con su configuración de desarrollo/pruebas, comprueba que el frontend consume la API y la base de datos reales de prueba, y recorre en un navegador la funcionalidad exacta de la SPEC. Usa la capacidad de navegador disponible; una inspección de código, una llamada HTTP aislada, una captura sin interacción o una prueba con datos simulados no sustituyen este recorrido.

Ejecuta el primer recorrido E2E real tan pronto como estén disponibles sus prerrequisitos de entorno, API y autenticación; no lo difieras hasta el cierre documental o de la Feature. Si falla, registra la dependencia concreta, aplica las alternativas seguras y continúa el trabajo independiente, pero conserva la evidencia E2E como pendiente verificable.

La automatización de navegador es la vía predeterminada para ese recorrido: crea o adjunta una sesión de Chromium/Chrome mediante la capacidad de navegador disponible, visible o en segundo plano, sin requerir control manual del escritorio. No declares que no puedes levantar el navegador, autenticarte ni ejecutar E2E porque no exista una ventana visible, un almacén local de credenciales o una confirmación adicional: primero intenta la sesión automatizada y usa las credenciales de prueba ya autorizadas en memoria. Solicita toma manual únicamente si, tras intentarlo, un MFA, CAPTCHA, diálogo del sistema o restricción técnica verificable no admite automatización; inicia entonces el mecanismo de toma manual disponible y explica el paso puntual necesario. La falta de ese impedimento externo no es un bloqueo.

Antes de levantar frontend, API e Identity, inspecciona los puertos previstos y los procesos que ya los usan. Sin solicitar permiso adicional, elige un puerto libre distinto para cada servicio cuando exista conflicto y conserva internamente durante toda la ejecución el mapa `frontend → API → Identity`; no pruebes de nuevo puertos fallidos ni interfieras con otros agentes. Nunca detengas ni modifiques procesos ajenos.

Propaga el mapa efectivo a cada consumidor: argumentos de inicio, URL/CORS de API e Identity, cliente del frontend y navegador. Usa primero configuración temporal de ejecución; si el proyecto necesita persistir la configuración de desarrollo para que el recorrido funcione, actualiza de forma coherente y mínima `launchSettings.json`, `appsettings.Development*.json` y los archivos `.env*` de frontend aplicables, sin modificar configuración productiva ni incluir secretos. Verifica después de cada ajuste que cada servicio escucha su puerto, que el frontend llama a la API/Identity correctas y que no hay CORS o redirecciones a los puertos anteriores. Registra el mapa de puertos como evidencia operativa no sensible.

Para un recorrido autenticado, usa exclusivamente una identidad de pruebas: reutiliza el correo y contraseña de pruebas que proporcione el usuario, o crea una cuenta temporal con ese correo y contraseña cuando el usuario haya elegido crearla. Antes de usar registro directo, comprueba que el endpoint real de registro está habilitado para el entorno de desarrollo/pruebas y que no apunta a producción. Genera los demás campos de prueba que exija el contrato —por ejemplo, identidad o tenant— sin simular el comportamiento del sistema; no codifiques, repitas ni reutilices valores sensibles proporcionados por el usuario. Si una cuenta ya existe y no se dispone de su contraseña válida, genera otra identidad temporal autorizada en vez de asumir acceso.

El correo y contraseña de prueba recopilados al inicio autorizan su uso directo, una sola vez por acción necesaria, en formularios y solicitudes locales de desarrollo/pruebas. Introdúcelos automáticamente en el navegador disponible y continúa el recorrido E2E; no pidas confirmación adicional, no solicites que el usuario los teclee ni declares un bloqueo solo por requerir su ingreso. Nunca los muestres, copies a la conversación, registres ni incluyas en capturas. Si la autenticación falla, diagnostica la cuenta y el entorno, intenta iniciar con la cuenta existente o crear la temporal autorizada, y solo pregunta de nuevo si ambos caminos confirman que faltan o son inválidos los datos de acceso.

Para crearla, usa el endpoint real `POST /api/usuarios/registro-directo` con la URL efectiva de la API de pruebas. El siguiente ejemplo define la forma esperada; sustituye únicamente sus marcadores en memoria y no copies credenciales reales a archivos, historial, salida de comandos ni evidencia:

```bash
curl --request POST \
  --url "${API_BASE_URL}/api/usuarios/registro-directo" \
  --header "Content-Type: application/json" \
  --data '{
    "tenantKey": "<generado>",
    "tenantName": "<generado>",
    "firstName": "<generado>",
    "lastName": "<generado>",
    "email": "<correo-de-prueba>",
    "password": "<contraseña-de-prueba>",
    "confirmation": "<contraseña-de-prueba>"
  }'
```

Las credenciales de pruebas solo viven durante la ejecución necesaria: nunca las escribas en archivos, commits, salidas de comandos, capturas, comentarios de Azure DevOps, descripciones de PR, documentación ni el reporte final. La evidencia debe indicar únicamente que se usó una cuenta de pruebas existente o temporal, sin revelar correo, contraseña, token ni datos equivalentes.

Una conexión, cuenta y entorno ya confirmados como desarrollo/pruebas autorizan las mutaciones reproducibles necesarias para verificar el recorrido E2E: crear y editar entidades sintéticas, registrar operaciones de negocio de prueba —incluidos pagos, anticipos, aplicaciones, reversas, anulaciones y sus efectos—, y cargar archivos de prueba no sensibles generados para ese fin. No solicites confirmación adicional por cada inserción, envío de formulario, transición de estado, operación financiera sintética ni carga de adjunto local; ejecútalos, verifica el resultado y continúa. Identifica los datos con un prefijo de prueba único y limpia lo que sea seguro limpiar al finalizar, sin borrar evidencia requerida ni datos preexistentes ajenos.

Esta autorización no alcanza producción, una base cuya finalidad no pueda verificarse, datos reales o de otros usuarios/arrendadoras, archivos sensibles, integraciones externas no autorizadas ni eliminaciones masivas o irreversibles. Si el entorno no es verificablemente de pruebas, usa datos ya existentes sin modificarlos y continúa tareas independientes; pregunta solo por la alternativa externa exacta cuando no quede una vía segura de completar la prueba.

Ejecuta un recorrido proporcional que cubra la acción principal de la tarea y los estados relevantes que esta cambie: carga, permiso, mutación, resultado visible, pendiente, vacío o error cuando apliquen. Comprueba que el resultado visual proceda del backend real y, cuando sea pertinente, confirma persistencia, aislamiento o autorización por una evidencia independiente y segura. No expongas secretos, cadenas de conexión ni datos sensibles en capturas, comentarios o PRs. Detén los procesos locales al terminar si fueron iniciados por el agente.

Registra en la evidencia de la tarea y de la PR la URL o ruta probada, acciones realizadas, resultado observado y limitaciones. Si el entorno, la conexión segura de pruebas o el navegador impiden la prueba, no declares completo el alcance full stack ni cierres sus elementos: documenta el bloqueo concreto y continúa las tareas independientes posibles.

## Conexión de base de datos y verificaciones reales

Usa la decisión de conexión solicitada obligatoriamente al inicio cuando el alcance requiere SQL, migraciones o recorridos HTTP reales. No leas ni uses una cadena de conexión hasta recibir esa decisión.

Si el usuario elige `appsettings`, inspecciona la configuración efectiva del backend: archivos `appsettings*.json` aplicables, variables de entorno y configuración de desarrollo disponible. Usa la cadena de conexión ya configurada para el entorno de desarrollo o pruebas solo si corresponde a una base no productiva y puede verificarse sin exponer su valor. Si el usuario elige proporcionar una conexión, úsala únicamente para el entorno de desarrollo/pruebas indicado.

Nunca imprimas, registres en comentarios, copies a una SPEC, agregues a `appsettings*.json`, incluyas en commits/PRs ni repitas una cadena de conexión, contraseña, token o secreto. No asumas que una conexión es segura para pruebas si apunta a producción o su finalidad no está confirmada.

Si la opción elegida no existe una conexión de desarrollo/pruebas utilizable, contiene un marcador, no se puede autenticar o no permite la verificación requerida, no detengas la implementación: registra qué comprobación queda pendiente y continúa toda tarea que no dependa de SQL. Solo cuando ya no haya otra tarea independiente ejecutable, solicita una única vez la alternativa de conexión SQL Server dedicada a desarrollo/pruebas, nombrando las tareas bloqueadas y el tipo de acceso requerido, sin pedir ni exponer secretos en el repositorio.

Una vez disponible una conexión segura, ejecuta únicamente operaciones proporcionales al entorno de pruebas y verifica migraciones, aislamiento, persistencia y recorridos HTTP reales que la SPEC requiera. Un fallo de conexión bloquea esas comprobaciones, no las demás tareas de frontend, backend, documentación, pruebas unitarias o PRs independientes.

## Diagnóstico antes de declarar un bloqueo

Antes de pausar o pedir ayuda, responde internamente: qué hecho falta probar, qué fuente autoritativa lo demuestra, si puede descubrirse desde Git/Azure DevOps/procesos/navegador/base de pruebas, qué alternativa técnica segura existe, qué autorización ya fue dada y qué acción concreta queda. Pregunta al usuario solo si falta una decisión de negocio, credencial/acceso externo inexistente o autoridad materialmente nueva.

Agota alternativas seguras y contenidas: usa otro puerto libre; diagnostica y reinicia solo procesos propios o inicia una instancia nueva; ajusta proxy/configuración local temporal sin tocar configuración productiva; para una prueba colgada identifica el PID, espera un límite razonable, detén solo el proceso propio y ejecuta una comprobación focal; para un conflicto actualiza la base, resuelve, valida y publica. Si falta un permiso en el entorno de pruebas y el alcance autoriza la cuenta/tenant de pruebas, otórgalo temporalmente con el mecanismo real, comprueba el escenario y registra el límite o reversión aplicable. Nunca apliques estas acciones en producción ni sobre procesos o identidades ajenas.

Una prueba SQL sin conexión o variable de entorno no es una prueba fallida ni una razón para omitirla: inspecciona primero su fixture y la configuración efectiva, inyecta la conexión aislada ya autorizada solo para esa ejecución y reintenta. Si una compilación queda esperando, identifica el proceso y el recurso compartido; termina únicamente el proceso propio y reintenta con la compilación compartida desactivada cuando aplique. Un bloqueo técnico solo se declara tras intentar y registrar al menos dos vías seguras y concretas, salvo que la primera demuestre de forma concluyente que falta un dato externo o que una segunda vía no sería segura.

## Bucle autónomo obligatorio de cierre de SPEC

La invocación para implementar una SPEC ordena mantener este bucle hasta cerrar su alcance; una implementación parcial, una rama subida o una PR abierta no son entregas finales.

No existe un límite de una o dos tareas o PRs por ejecución. Después de cada PR fusionada o tarea bloqueada, vuelve a recorrer la cola completa y procesa la siguiente candidata independiente. Un mensaje final antes de completar ese barrido solo es válido si ninguna tarea restante puede continuar.

1. Elabora un inventario de todas las `T###`, work items, PBIs/RF y Features de las SPECs incluidas, con su estado real local y remoto.
2. Selecciona la primera tarea desbloqueada de la cola, partiendo de `origin/develop` actualizado conforme al protocolo Git.
3. Implementa el alcance autorizado, incluyendo backend, frontend, integración y pruebas cuando el límite sea full stack.
4. Registra cada evidencia en cuanto se obtiene: sincroniza de inmediato la documentación responsable, `tasks.md`, trazabilidad y Azure DevOps que correspondan; no acumules estas actualizaciones para el final. Después crea un commit en español con el prefijo exigido por el repositorio.
5. Acumula solo las tareas completas que formen el grupo elegido, hasta el máximo de cadencia (1, 2, 3 o 4), dentro de la misma PBI/User Story. Haz `push` de una rama dedicada y crea una única PR hacia `develop`, relacionada realmente en Azure DevOps con todos sus work items hijos y `T###`, con título, descripción y plantilla válidos. Añade la PBI/User Story padre como vínculo complementario cuando el mecanismo lo permita. Al fusionarla, si quedan tareas de esa PBI o SPEC, crea el siguiente lote; no extiendas la PR para absorberlas. No publiques una PR separada solo para frontend, backend, integración o pruebas de la misma tarea.
6. Espera y supervisa activamente la pipeline, políticas, conflictos y aprobaciones. Si una validación falla o se queda incompleta, inspecciona su resultado, corrige en la misma PR cualquier causa atribuible al cambio, actualiza la rama y vuelve a encolar o esperar la validación que corresponda. Repite hasta que sea válida y completa/fusiona a `develop` cuando todas las condiciones reales estén satisfechas; no pases a otra tarea mientras exista una corrección o revalidación de esta PR que puedas efectuar.
7. Ejecuta `git fetch --prune origin`, confirma la fusión en `origin/develop`, actualiza el checkout limpio con `git pull --ff-only` y reconcilia en Azure DevOps, después de cada bloque funcional, el estado de la PR, sus work items hijos, PBI/User Story, Feature y la marca/evidencia en `tasks.md`. Corrige inmediatamente cualquier divergencia entre Boards, PRs, SPEC, plan, tareas y trazabilidad.
8. Vuelve al paso 1 y continúa inmediatamente con la siguiente tarea independiente. No pidas otra instrucción para cambiar de tarea ni conviertas este paso en informe final.

Una tarea está **hecha** solo cuando su alcance y pruebas están confirmados, su documentación/trazabilidad aplicable está sincronizada, su commit y la PR de su grupo fueron publicados, la PR fue validada y fusionada a `develop`, el cambio está confirmado en `develop` y Azure DevOps refleja evidencia y estado correctos. Una PBI o Feature está hecha solo cuando todos sus descendientes aplicables cumplen esa definición y sus criterios de aceptación están verificados.

El bucle termina únicamente si no queda ninguna tarea abierta de las SPECs, o si todas las tareas restantes tienen un bloqueo externo concreto, documentado en Azure DevOps con evidencia y siguiente acción. En el segundo caso reporta `Bloqueado`, no `Completado`, e incluye una sola solicitud de la conexión de pruebas u otra decisión externa que permitiría reanudar.

## Puerta obligatoria de salida y cierre en Azure DevOps

Trabajar una SPEC con esta skill significa cerrarla por completo; el usuario no tiene que repetir “no cierres hasta terminarla”. Antes de emitir una respuesta final, declarar avance terminado o abandonar la ejecución, vuelve a consultar Azure DevOps y verifica, para cada Feature de las SPECs incluidas, toda la jerarquía Feature → PBI/User Story → work item y su vínculo con `T###`, PRs, commits y evidencia local.

La salida final solo está permitida si se cumple una de estas dos condiciones:

1. **Cerrada**: no queda ninguna `T###`, work item, PBI/User Story o Feature trazable en estado abierto; no hay PR aplicable abierta, fallida o sin fusión; todas las PRs aplicables fueron publicadas, validadas y fusionadas a `develop`; los commits están confirmados en `origin/develop`; los criterios de aceptación, pruebas, documentación y comentarios de evidencia están confirmados y no existen contradicciones documentales que mantengan trabajo cerrado como pendiente. Entonces actualiza Feature, PBIs y work items a `Done` según su jerarquía y entrega el cierre verificado.
2. **Bloqueada**: no queda ninguna tarea independiente que pueda avanzar. Cada tarea pendiente está documentada en Azure DevOps con su bloqueo externo específico, evidencia, dependencia y siguiente acción. Entonces entrega `Bloqueado`, nunca `Completado` ni `Parcial` como si fuera cierre.

Si la consulta final encuentra una tarea, PR, PBI o Feature abierto que aún pueda avanzar, queda prohibido finalizar: vuelve al bucle autónomo, selecciona esa tarea o la siguiente independiente y continúa. Una, dos o varias PRs fusionadas no satisfacen esta puerta mientras la jerarquía del SPEC permanezca abierta.

## Ejecución por grupo de tareas

Una `T###` es una unidad vertical: en su implementación caben todas las modificaciones de backend, frontend, contrato/API, integración, documentación y pruebas necesarias para satisfacer su alcance; no abras PRs separados por capa. Trabaja una PBI/User Story a la vez y forma lotes de un máximo de 1 a 4 tareas completas según la cadencia elegida, siempre de esa misma PBI/User Story y SPEC, en una rama dedicada desde `develop` dentro del worktree único del módulo. Trabajar una PBI no autoriza agrupar toda la PBI ni todo el SPEC en una PR: al llegar al máximo, publica, valida y fusiona ese lote antes de continuar con el siguiente. No cambies de PBI por conveniencia técnica, cercanía de archivos o cambios disponibles. Si la PBI activa queda bloqueada externamente y no tiene otra tarea independiente, documenta el bloqueo y continúa la siguiente PBI trazable que pueda avanzar.

Para cada tarea ejecutable del grupo:

1. Revalida en Azure DevOps su estado, padre, dependencias y alcance; revisa las políticas del repositorio para rama, título, validaciones, revisión y vínculos.
2. Mueve su work item a `In Progress` al comenzar trabajo real, si esa transición existe.
3. Implementa exclusivamente el alcance autorizado. Aplica `limpieza-codigo` a C#, `limpieza-react` a React/TypeScript y `senior-ux-ui-designer` antes de crear o cambiar una interacción de UI. Respeta las instrucciones aplicables del repositorio.
4. Para una tarea `full stack`, implementa y verifica backend y frontend: el frontend usa el endpoint real mediante su cliente común, contrato validado, consultas o mutaciones, y estados de carga, vacío, error y operación pendiente que correspondan. Ejecuta pruebas de ambos lados, comprobaciones HTTP/SQL pertinentes y la prueba E2E navegada obligatoria descrita en **Pruebas E2E navegadas**. La existencia de archivos en ambos lados no prueba integración.
5. Comprueba que el flujo productivo no importe ni ejecute mocks o datos dummy de la tarea y que no exista fallback simulado ante fallos HTTP. Contrasta el cambio con la SPEC y sus criterios. Ejecuta verificaciones escalonadas: prueba focalizada, pruebas del módulo, compilación/lint/typecheck/build aplicable, suite del SPEC y pipeline de PR. No repitas una comprobación local amplia si el fallo actual está en CI: primero abre el build más reciente y lee el log concreto del paso fallido. Declara límites de evidencia. Usa `spec-implementation-reviewer` al completar alcance verificable y `spec-findings-fixer` solo para hallazgos autorizados.
6. Sincroniza solo la fuente documental responsable que realmente cambie: un requisito aprobado se actualiza primero en `spec.md` y se propaga a plan/tareas; cambios de diseño o ejecución se integran en secciones oficiales de `plan.md`/`tasks.md`; al cerrar una funcionalidad actualiza la trazabilidad exigida por el proyecto. Después de cada bloque, reconcilia las secciones que aún describen implementación parcial, tareas ya cerradas y rutas/nombres reales de archivos; no dejes evidencia nueva sobre rutas obsoletas ni notas contradictorias. Nunca edites una SPEC para justificar código ni inventes requisitos.
7. Actualiza la marca de `tasks.md` únicamente con evidencia. Al completar todas las tareas del grupo, crea uno o más commits en español con el prefijo exigido, haz `push` de la rama dedicada y crea en Azure DevOps una única PR que contenga solo el grupo completo y respete el bloque **Validación y completado de PRs**. Establece en Azure DevOps la relación real con todos los work items hijos y verifica, tras crearla, que los vínculos aparecen en la PR; vincula la PBI/User Story padre como complemento. La PR no se considera publicada correctamente hasta comprobar esa relación.
8. Supervisa el resultado real de las validaciones de la PR hasta su conclusión. Si falla por título, descripción, plantilla, vínculo de work item, pipeline, conflicto o comprobación atribuible al cambio, inspecciona el error, corrige esa misma PR, ejecuta las pruebas afectadas y vuelve a encolar o esperar la validación. Repite el ciclo hasta que pueda fusionarse; la corrección de metadatos no autoriza cambiar el alcance del grupo. No inicies la siguiente tarea mientras quede una acción propia posible para llevar esta PR a fusión.
9. Cuando las políticas requeridas, la pipeline y las aprobaciones estén satisfechas, completa la PR y fusiónala a `develop` sin omitir ni forzar controles. Verifica que el cambio quedó integrado en `develop` antes de actualizar los work items. Agrega a cada work item un comentario en español con cambios, pruebas, límites, enlace y resultado de fusión. Comenta en la User Story/PBI solo evidencia de criterios, estado agregado o bloqueos relevantes; evita duplicados.
10. Después de cada fusión, reconcilia toda la PBI/User Story, no solo las tareas tocadas: revisa cada work item hijo amarillo y cada `T###` relacionada contra el código full stack, pruebas, SPEC y criterios. Marca `Done` los work items cuya evidencia confirme que ya están completos, incluidos aquellos cuyo backend o frontend era preexistente; completa la capa faltante de los demás. Cierra la PBI/User Story únicamente cuando todos sus hijos aplicables estén `Done`, sus criterios de aceptación estén verificados y las PRs correspondientes se hayan fusionado. Cierra la Feature únicamente tras cumplir lo mismo para todas sus PBIs.

Antes de completar y fusionar una PR, recomienda pruebas de mutación proporcionales; si se realizan, sigue el flujo independiente definido en `AGENTS.md`. Una PR no se completa ni fusiona hasta que sus validaciones y políticas reales estén satisfechas.

## Validación y completado de PRs

Antes de publicar, inspecciona y cumple todas las políticas y archivos aplicables de `.azuredevops/`. Valida el título y la descripción exactos contra `.azuredevops/validate-pull-request.yml`, `.azuredevops/pull_request_template.md`, `scripts/validate-pull-request.mjs` y `scripts/test-pull-request.mjs`.

La única base permitida para el cuerpo de una PR es el contenido actual de `.azuredevops/pull_request_template.md`: cárgalo literalmente y completa texto concreto debajo de cada uno de sus cinco encabezados, sin renombrarlos, suprimirlos, reordenarlos ni sustituirlos por secciones propias como `Alcance`, `Evidencia` o `Antes de fusionar`. No confíes en que el formulario de Azure cargue la plantilla automáticamente ni redactes el cuerpo desde cero.

- El título es español y usa exactamente uno de estos prefijos en minúsculas: `feature:`, `fix:`, `docs:`, `refactor:` o `chore:`. No usa ámbito, espacios iniciales/finales ni saltos de línea y no excede 72 caracteres.
- Después del prefijo, nombra el resultado funcional concreto de la `T###` o del lote actual. Para un lote de varias tareas, usa la capacidad común que las une y conserva los IDs en la descripción, no un título genérico. Están prohibidos títulos como `Avances de SPEC-XXX`, `Avanza`, `Avances`, `Trabajo de SPEC-XXX` o equivalentes: el número/nombre de la SPEC no sustituye el alcance de la tarea.
- La descripción contiene los cinco encabezados de nivel dos, escritos exactamente así, y contenido concreto bajo cada uno; no sirven comentarios, marcadores ni secciones vacías:

  ```markdown
  ## ¿Qué se logra?
  ## ¿Qué aporta al MVP?
  ## ¿Cómo funciona?
  ## ¿Cómo se comprobó?
  ## ¿Qué queda pendiente o requiere atención?
  ```

- La descripción vincula todas las `T###` y work items del grupo, explica por tarea el cambio real, las pruebas ejecutadas, la documentación sincronizada y los límites. No inventa evidencia ni deja respuestas genéricas.
- Antes de publicar y de completar, verifica mediante Azure DevOps que la PR tiene al menos un work item relacionado y, para un grupo, todos los work items hijos correspondientes. Prefiere esos work items amarillos; la PBI/User Story solo complementa la trazabilidad. Si falta un vínculo, corrige la relación en esa misma PR antes de continuar: una referencia textual no es suficiente.
- Antes de crear la PR, ejecuta `node --test scripts/test-pull-request.mjs` y valida con `validatePullRequest` exactamente el título y cuerpo que se enviarán. Si devuelve algún error, corrige el borrador y no crees la PR.
- Para crear o editar un cuerpo Markdown multilínea, usa el mecanismo estructurado de Azure DevOps/API disponible en lugar de argumentos de shell susceptibles a truncado o escape de PowerShell. Si no existe un cliente estructurado, serializa y verifica el cuerpo exacto antes de enviarlo. No abandones una PR por una descripción defectuosa: corrige esa misma PR y confirma el cuerpo remoto.
- Inmediatamente después de crear o editar una PR, vuelve a obtener desde Azure DevOps el título y la descripción almacenados en el servidor y ejecuta `validatePullRequest` sobre esos valores. Si falta, cambia o queda vacía cualquiera de las cinco secciones, corrige esa misma PR, vuelve a consultarla y repite la validación hasta que no existan errores. No avances a pipeline, comentarios, cierre de work item ni otra tarea como si la PR fuera válida mientras el cuerpo remoto no pase esta comprobación.
- Tras esa comprobación, valida que `validate-pull-request.yml` esté registrada como validación obligatoria y automática sobre `develop`, revisa su ejecución real y las demás políticas de la PR. Si esa validación no está registrada, no se ejecuta o falla, no fusiones la PR. Si es recuperable por el agente, inspecciona la causa, corrígela en la misma PR y vuelve a ejecutar o espera la validación hasta aprobarla; no continúes a otra tarea mientras exista una acción propia para resolverlo.
- Antes de modificar título o descripción, verifica si ese cambio disparará una nueva validación. Si no la dispara y existe una ejecución reutilizable, solicita o ejecuta su rerun antes de crear una nueva iteración; crea una iteración mínima solo cuando el rerun no esté disponible o la política requiera explícitamente contenido nuevo. Registra qué mecanismo produjo la validación aprobada.
- Para cualquier pipeline fallida, localiza primero el build más reciente de esa PR y lee el log del paso exacto que falló; no atribuyas la causa a código, permisos o infraestructura sin esa evidencia. Distingue validación manual de validación de PR: revisa el YAML y el primer log para detectar variables o credenciales disponibles solo con el trigger de PR, y no lances manualmente una pipeline incompatible. Si se necesita regenerar una validación sin modificar código y no hay rerun disponible, se permite un commit vacío convencional con propósito explícito y trazable; úsalo solo como último recurso controlado.
- Una PR no queda atendida por haber sido publicada: el agente es responsable de seguir el resultado de cada validación, atender fallos atribuibles, actualizar la misma PR, reencolar la pipeline cuando el servicio lo permita y verificar el nuevo resultado. Solo cuando todas las políticas obligatorias, validaciones y aprobaciones requeridas estén aprobadas, completa la PR y fusiónala a `develop`; verifica el resultado de la fusión. Nunca uses bypass, force completion ni eludas revisiones. Si la única espera restante es externa —por ejemplo, aprobación humana obligatoria o indisponibilidad del servicio sin una acción segura— registra el estado y siguiente acción; entonces puede continuar una tarea independiente.

Usa estos estados con evidencia separada: `merge posible` significa solo ausencia de conflicto; `PR validada`, políticas obligatorias aprobadas; `PR fusionada`, estado remoto `completed`; `cambio integrado`, commit confirmado en la rama destino y vínculos de work item aún presentes. Un `mergeStatus` exitoso con PR `active` solo indica estado transitorio o cola de fusión: sigue consultando hasta confirmar `completed`. No cierres elementos ni uses un estado posterior como equivalente de otro.

La publicación de un PR no equivale a terminar su grupo. Conserva la responsabilidad sobre ella hasta fusionarla: no cambies a la siguiente tarea mientras puedas corregir, revalidar, volver a encolar o completar la PR. Una revisión humana obligatoria o una indisponibilidad externa sin acción segura solo bloquea esa PR y sus dependientes: documenta la espera y continúa una tarea realmente independiente. No entregues un informe final mientras exista una PR o tarea que pueda avanzar.

Un fallo preexistente ajeno a la tarea tampoco detiene la cola por sí solo. Ejecuta primero comprobaciones locales de la tarea y registra el límite. Si ese fallo impide una verificación global imprescindible para la SPEC, crea una corrección mínima y aislada con su propia rama y PR cuando su relación y seguridad estén confirmadas; de lo contrario, decláralo como límite de esa comprobación y continúa las demás tareas independientes. Nunca mezcles esa corrección con la PR funcional actual.

## PR activa: recuperación obligatoria antes de declarar bloqueo

Una PR activa, una política fallida, expirada, en cola o sin fusión **no es un bloqueo final**. Antes de reportar que el cierre de una tarea, PBI, Feature o SPEC está bloqueado por PRs, inspecciona cada PR trazable en Azure DevOps y completa, en ese orden, estas acciones sobre la misma PR: consulta su estado remoto y evaluaciones de política; identifica el build o check más reciente; si falló, lee el log del paso exacto; corrige toda causa atribuible; publica la corrección; y reencola o solicita el rerun de la evaluación de PR cuando esté disponible. Después espera y vuelve a consultar el resultado remoto, no solo la consola local.

Cuando una política aprobada aparece expirada porque cambió `develop`, vuelve a encolarla contra el merge actual de la PR y confirma el nuevo build. No crees una PR sustituta ni ejecutes una pipeline manual que pierda el contexto de PR si existe el rerun de la política. Si la pipeline falla de nuevo, repite diagnóstico → corrección → push → rerun hasta que apruebe o hasta que la evidencia demuestre una dependencia externa real. Una PR con política en ejecución o cola debe seguir vigilándose; no la describas como fallida sin consultar el estado más reciente.

Solo una aprobación humana obligatoria, una indisponibilidad verificable del servicio o una política externa que no pueda corregirse ni reintentarse constituye espera externa de esa PR. Documenta entonces el motivo, build/evaluación, evidencia y condición de reanudación, y continúa cualquier tarea independiente. No declares bloqueado el cierre integral mientras quede una PR que puedas diagnosticar, corregir, reenviar, completar o verificar en `develop`.

## Bloqueos y continuidad

Si una tarea está bloqueada, registra en Azure DevOps cuando proceda la causa, dependencia y siguiente acción; no la cierres. Omítela temporalmente y continúa con todas las tareas independientes posibles de esa u otras SPECs incluidas. Una PR abierta, pendiente de revisión o de fusión solo bloquea sus dependientes directas, no las demás tareas. Solo concluye `Bloqueado` cuando no exista ninguna tarea independiente ejecutable.

Si una decisión externa bloquea una tarea documental o un criterio de aceptación, distingue con precisión `implementación técnica verificada` de `Feature cerrada`: puedes reportar el primer hecho con su evidencia, pero conserva abierta la tarea, PBI/User Story y Feature correspondientes hasta resolver la decisión. Nunca presentes una Feature técnicamente avanzada como cerrada ni uses documentación para ocultar ese bloqueo.

Si una tarea depende de un PR sin fusionar, no incorpores cambios ajenos para simular independencia: sigue la estrategia de ramas del repositorio o registra la dependencia como bloqueo.

## Entrega

Entrega un reporte breve y verificable, no una plantilla, solo cuando todas las tareas independientes de la cola hayan sido completadas o registradas como bloqueadas. Nunca lo uses como sustituto de continuar implementación. Incluye:

- Distingue cada hecho con evidencia actual: `implementado localmente`, `PR abierta`, `validada`, `fusionada`, `presente en origin/develop` y `cerrado en Azure DevOps`. No uses un estado posterior si no fue comprobado remotamente.
- Estado global: confirmado, parcial, bloqueado o no verificado.
- Tareas completadas: SPEC, `T###`, work item/PBI, áreas cubiertas, archivos y evidencia; indica cuáles se acreditaron con código preexistente validado y cuáles se completaron en esta ejecución.
- PRs: rama, URL, grupo de `T###`, work items vinculados, resultado de pipeline/políticas y estado real de publicación o completado.
- Azure DevOps: estados anteriores/nuevos, comentarios y evidencia solo de elementos trazables.
- Git: rama/base usada, resultado de `fetch`/`pull --ff-only`, PR retomada o nueva y cualquier cambio preservado fuera del alcance.
- Verificación: comandos, resultados y límites, incluida la ruta, acciones y resultado de la prueba E2E navegada para cada grupo full stack, o su bloqueo concreto.
- Sincronización documental: archivos relativos actualizados y motivo, o `No aplica`.
- Bloqueos omitidos: tarea, causa, dependencia, siguiente acción y tareas independientes que sí se continuaron.
- Cobertura restante: backend, frontend, integración y pruebas pendientes por PBI/RF.

No solicites confirmaciones repetidas cuando el usuario ya autorizó objetivo y alcance: corrige metadatos de PR, actualiza trazabilidad, vuelve a encolar validaciones, completa/fusiona PRs que cumplen políticas y cierra jerarquías que ya cumplen sus condiciones. Comunica un bloqueo solo si es externo y ya no existe una acción segura que puedas realizar; reporta hechos verificables, no expectativas.
