# Cambios de la base de datos v2 → v3

Correcciones pedidas por el profesor tras la defensa del Avance 2. Scripts: `BDScrumManager_MySQL.sql` (estructura completa v3), `BDScrumManager_MySQL_datos_iniciales.sql` (datos de ejemplo v3), `BDScrumManager_MySQL_v2_a_v3_migracion.sql` (migración de una base v2 ya existente).

| # | Qué pidió el profesor | Tabla / columna que lo resuelve |
|---|---|---|
| 1 | El rol de desarrollador debe llamarse "Desarrollador", no "Miembro del Equipo" | `Roles.Nombre` (valor del check actualizado) |
| 2 | Capacidad de cada desarrollador por Sprint, para planificar sin excederla | `ProyectoMiembros.CapacidadPuntosSprint` |
| 3 | Duración por defecto del Sprint, para proyectar fechas de entrega | `Proyectos.DuracionSprintDias` (default 14) |
| 4 | Las historias nuevas no deben quedar "sin estimar" (null); inician en 0 | `HistoriasUsuario.Estimacion` (not null, default 0) |
| 5 | Estimar historias en equipo con Planning Poker (moderador, rondas, consenso) | `SesionesPlanningPoker` (sesión por historia) + `VotosPlanningPoker` (voto por usuario y ronda) |
| 6 | Registrar las reuniones del Sprint (Refinamiento, Planificación, Revisión, Retrospectiva, Diaria) con hora y asistencia | `Reuniones` (fecha, horario, tipo, estado) + `ReunionParticipantes` (asistencia) |
| 7 | Dejar trazabilidad de quién aprueba o rechaza cada criterio de aceptación, y en qué reunión | `CriteriosAceptacion.Estado` (actualizado por el trigger `tr_Aprobaciones_ActualizarCriterio`) + `Aprobaciones.IdReunion` |
| 8 | Dividir una tarea en microtareas con su propio avance en horas | `Microtareas` (usuario, descripción, horas, completada) |
| 9 | Impedimentos con prioridad, vínculo a tarea/historia, quién reporta y quién resuelve | Ya existía en v2: `Impedimentos.Severidad`, `IdTarea`, `IdHistoria`, `IdReportadoPor`, `IdResponsable` — sin cambios |
| 10 | Tareas con fecha límite y horas estimadas | Ya existía en v2: `Tareas.FechaEntregaEstimada`, `HorasEstimadas` — sin cambios |
| 11 | Avisar antes de que algo venza, por proyecto o de forma global | `ParametrosAlerta` (días de anticipación de vencimiento y de impedimento sin resolver; solo dentro de la aplicación, sin correo) |
| 12 | Avisar dentro de la aplicación (vencimientos, tareas e historias terminadas, impedimentos) | `Notificaciones` (tipo, título, mensaje, enlace, leída) |
| 13 | Recordar el proyecto activo de cada usuario entre sesiones, para elegirlo una sola vez en el Dashboard | `Usuarios.IdUltimoProyecto` |

## Fase 3 (corrección del profesor sobre el Avance 2): usar la capacidad y la duración del Sprint

Las columnas `ProyectoMiembros.CapacidadPuntosSprint` y `Proyectos.DuracionSprintDias` (filas 2 y 3) ya existían en v3, pero hasta la Fase 3 ningún flujo las usaba. El profesor pidió que la capacidad del equipo se usara de verdad para planificar y proyectar fechas, en vez de que el Scrum Master digitara la capacidad del Sprint a mano.

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| La capacidad del Sprint no debe depender de lo que el Scrum Master escriba a mano | Al crear un Sprint (`Sprints/Create`), el campo de capacidad es de solo lectura: la API la calcula como la suma de `CapacidadPuntosSprint` de los Developer del proyecto (`CapacidadHelper`, endpoint `POST /api/sprints`) |
| No se debe poder crear un Sprint si el equipo no tiene capacidad definida | `POST /api/sprints` rechaza la creación (400) con un mensaje explicando que hay que asignar la capacidad de los desarrolladores antes de crear el Sprint |
| El Product Owner y el Scrum Master deben poder editar la capacidad y duración del Sprint del proyecto | Pestaña "Capacidad y entrega" en `Proyectos/Detalle`; endpoints `GET`/`PUT /api/proyectos/{id}/capacidad` (rol `ProyectosCapacidad` = Product Owner o Scrum Master; el Administrador no entra) |
| Proyectar la fecha de entrega del proyecto a partir del Backlog pendiente y la capacidad del equipo | `GET /api/proyectos/{id}/proyeccion`: puntos pendientes, capacidad por Sprint, Sprints necesarios y fecha estimada, visible en el Dashboard, en Planificación y en `Proyectos/Detalle` |

## Fase 4a (HU-09): Impedimentos

Módulo nuevo (no existía controller ni pantalla; el sidebar mostraba "Próximamente"). Se agrega la columna `Impedimentos.LlevarAReunion` (boolean, default false) a la estructura v3 y como `ALTER` en la migración v2→v3, para que el Scrum Master marque qué impedimentos se deben tratar en la próxima reunión del Sprint; el resto de las columnas de `Impedimentos` y la tabla `SeguimientoImpedimentos` ya existían desde v2 sin cambios.

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| Registrar un impedimento vinculado a una tarea o historia del Sprint activo, desde cualquier rol del equipo | `POST /api/impedimentos` (Product Owner, Scrum Master o Desarrollador, siempre que sea miembro del proyecto); pantalla `Impedimentos/Create` |
| Listar los impedimentos del proyecto, filtrando por estado y severidad, resaltando los que llevan abiertos más días de la cuenta | `GET /api/impedimentos` (días abiertos y bandera `SuperaAlerta` según `ParametrosAlerta.DiasImpedimentoSinResolver` del proyecto, o el global si no tiene uno propio); `Impedimentos/Index` resalta esas filas |
| Solo el Scrum Master prioriza, asigna responsable, marca "llevar a reunión" y resuelve; el Product Owner solo ve | `PATCH .../severidad`, `.../responsable`, `.../llevar-a-reunion` y `POST .../resolver` exigen rol Scrum Master (`Permisos.ImpedimentosGestionar`); el Product Owner solo tiene `Permisos.ImpedimentosVer` |
| Dejar trazabilidad de cada cambio | Cada acción inserta en `SeguimientoImpedimentos` (con el nuevo Estado cuando cambia) y en `Auditoria`; el historial se ve en `Impedimentos/Details` |
| Marcar visualmente las tareas bloqueadas por un impedimento activo | Ya existía desde HU-07: `TareaDto.Bloqueada` (vista `vw_AlertasTareas`/subconsulta a `Impedimentos`), visible en Tareas y en el Sprint Backlog |

## Fase 5a (HU-08): Reuniones y aprobación de criterios

Las tablas `Reuniones`, `ReunionParticipantes` y la columna `Aprobaciones.IdReunion` ya existían en v3 (y en los datos iniciales, con 5 reuniones de ejemplo); no hizo falta tocar la estructura. Sí se corrigieron los datos iniciales: con la nueva regla de que una historia solo pasa a Lista/En Sprint si todos sus criterios están Aprobados, las historias que ya estaban Lista, En Sprint o Terminada necesitaban esas Aprobaciones formales (antes no las tenían).

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| PO y SM crean, editan y cancelan reuniones (tipo, fecha, horas, Sprint opcional, participantes, notas) | `GET/POST/PUT /api/reuniones`, `POST .../cancelar` (rol `Permisos.ReunionesGestionar`); pantallas `Reuniones/Create` y `Reuniones/Edit` |
| Al terminar, registrar asistencia y notas, y quedar Realizada | `POST /api/reuniones/{id}/realizar`; formulario de asistencia en `Reuniones/Details` |
| Lista de próximas y pasadas; mostrar los impedimentos "Llevar a reunión" | `Reuniones/Index` separa por fecha/estado; `Reuniones/Details` lista los impedimentos del proyecto con `LlevarAReunion = 1` |
| El Desarrollador ve sus reuniones, solo lectura | `Permisos.ReunionesVer` incluye Desarrollador; enlace nuevo en `_SidebarCliente`, sin botones de gestión |
| Dentro de una reunión de Refinamiento: listar criterios Pendientes y que el PO los apruebe/rechace (rechazo exige comentario), quedando con la reunión | `GET /api/reuniones/{id}/criterios-pendientes`, `POST .../criterios/{id}/aprobar`\|`rechazar` (rol `Permisos.CriteriosAprobar` = Product Owner; valida que la reunión sea de tipo Refinamiento); inserta en `Aprobaciones` con `IdReunion`, el trigger existente actualiza `CriteriosAceptacion.Estado` |
| Una historia solo pasa a Lista si TODOS sus criterios están Aprobados, en Backlog y en las candidatas de Planificación | `BacklogEndpoints` (crear/editar historia) y `PlanificacionEndpoints` (candidatas y comprometer, revalidado con `FOR UPDATE`) rechazan el cambio si queda algún criterio sin Aprobar |

## Fase 5b: Planning Poker

La tabla `SesionesPlanningPoker` ya existía en v3, pero sin `IdReunion` (vínculo opcional a una reunión), `RondaActual` ni `Revelada`; se agregaron esas tres columnas (estructura v3 y migración v2→v3). El valor "?" de una carta se guarda como el entero 99 en `VotosPlanningPoker.Valor` (que es `int >= 0`) para no tocar ese check; la API lo traduce de vuelta a "?" al responder.

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| PO o SM abren una sesión para una historia del proyecto activo, con sus criterios Aprobados, opcionalmente vinculada a una reunión de Refinamiento o Planificación | `GET /api/planning-poker/historias-elegibles`, `POST /api/planning-poker` (rol `Permisos.PlanningPokerModerar`); pantalla `PlanningPoker/Create` |
| Votan los Desarrolladores y el Scrum Master; el PO modera y no vota; un voto por usuario por ronda, se puede cambiar mientras no esté revelada | `POST /api/planning-poker/{id}/votar` (rol `Permisos.PlanningPokerVotar` = Scrum Master + Desarrollador; `INSERT ... ON DUPLICATE KEY UPDATE`) |
| Mientras no se revela, se ve quién votó pero no el valor; el moderador revela y se ven los votos, el mínimo, el máximo y el promedio | `GET /api/planning-poker/{id}` cambia de `quienesVotaron` a `votos` + `minimo`/`maximo`/`promedio` según `Revelada`; `POST .../revelar` (solo PO/SM) |
| El moderador abre una nueva ronda o cierra con la estimación final, que actualiza `HistoriasUsuario.Estimacion` y queda en Auditoría | `POST .../nueva-ronda`, `POST .../cerrar` (rol `Permisos.PlanningPokerModerar`) |
| Pantallas en ambas vistas, con enlace "Planning Poker" en los dos sidebars | Un solo `PlanningPokerController` + vistas (Index, Create, Details): los botones de moderar/votar se muestran según el rol, igual que en Reuniones |

## Fase 6: trasladar pendientes al cerrar Sprint, y Avance del Sprint/proyecto

Sin cambios de estructura. Se corrigió el cierre de Sprint (`PATCH /api/sprints/{id}/estado`, de Rodrigo): antes, al cerrar, las historias incompletas se devolvían solas al Backlog (`HistoriasUsuario.Estado = 'Lista'`, `SprintHistorias.Resultado = 'Devuelta'/'Replanificada'` como simple etiqueta, sin mover nada realmente); con eso, la sección "Historias no terminadas" de Planificación (que filtra `Resultado = 'Comprometida'` en un Sprint Cerrado) nunca volvía a encontrar nada. Ahora el cierre deja esas historias tal cual, `Comprometida` en el Sprint ya Cerrado con sus tareas sin finalizar intactas, para que el SM decida después. De paso se corrigió un bug ya existente en ese mismo endpoint: la validación de membresía corría dentro de la transacción de cierre sin pasarle la transacción a `MembresiaHelper.EsMiembroDeProyectoAsync`, y MySqlConnector la rechazaba con "transaction associated with this command is not the connection's active transaction" en cualquier cambio de estado del Sprint.

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| "Trasladar todas al siguiente Sprint": elige un Sprint Planificado y replanifica todas las historias pendientes (con sus tareas no finalizadas) en una sola transacción | `POST /api/planificacion/proyectos/{id}/trasladar-pendientes` (rol `Permisos.PlanificacionPlanificar`); botón nuevo junto a "Historias no terminadas" en `Planificacion/Index`, reutiliza `MoverHistoriaAUnSprintAsync` (la misma lógica de "Replanificar" una historia) |
| Si el total supera la capacidad del destino, no traslada nada y dice cuántos puntos sobran | La validación compara contra la capacidad disponible del Sprint destino antes de mover cualquier historia; mensaje con historias/puntos pendientes y puntos que sobran |
| Aviso en Sprints cuando, al cerrar, quedan historias sin terminar, con enlace a esa sección | `Sprints/Details`, Sprint ya Cerrado: si quedan historias `Comprometida`, una alerta con enlace a Planificación |
| Avance del Sprint: puntos comprometidos vs. completados, y por historia sus tareas con estado y % | Pantalla nueva `Avance/Index` (rol `Permisos.AvanceVer` = PO y SM); `GET /api/avance/sprints/{id}` usa `vw_AvanceSprint`/`vw_AvanceHistoria` para el avance ponderado por esfuerzo de tareas, y calcula aparte los puntos por `Estimacion` de la historia; enlace nuevo en el sidebar |
| Dashboard: puntos completados del proyecto vs. total estimado, con barra de progreso | Se agregaron `PuntosCompletados`/`PuntosEstimadosTotal` a `GET /api/proyectos/{id}/proyeccion` (ya usado por el Dashboard); barra de progreso en `Home/Index` |

## Fase 7: microtareas y reportar impedimento desde "Mis Tareas"

La tabla `Microtareas` ya existía en v3 sin ningún código de aplicación; no hizo falta tocar la estructura. Se amplió el acceso de lectura de `GET /api/tareas/{id}` (detalle de una tarea) para incluir también al Desarrollador, pero solo sobre su propia tarea (403 si no es el responsable); antes ese endpoint era exclusivo de PO/SM. Se agregó `GET /api/impedimentos/por-tarea/{idTarea}` (mismo criterio: PO/SM ven cualquiera, el Desarrollador solo las de sus propias tareas) para que "Mis Tareas" muestre el estado y el comentario de resolución sin exponer los impedimentos de otros.

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| El Desarrollador crea microtareas (descripción, fecha, horas > 0) dentro de su tarea, las marca completadas y ve el total de horas de la tarea y del día | Pantalla nueva `Tareas/DetalleCliente/{id}` (enlace "Detalle" en cada tarea de `Tareas/Cliente`); `GET/POST /api/tareas/{id}/microtareas`, `POST /api/microtareas/{id}/completar` (rol Desarrollador, solo si es el responsable de la tarea) |
| Editar o eliminar solo sus propias microtareas, mientras la tarea no esté Finalizada | `PUT`/`DELETE /api/microtareas/{id}` validan `IdUsuario` del autor y que la tarea no esté `Finalizado` |
| El SM ve las microtareas y horas en el detalle de la tarea (vista administrativa), solo lectura | `Tareas/Details` (PO/SM) agrega una sección de solo lectura con la lista y los totales, sin botones de edición |
| Botón "Reportar impedimento" en cada tarea propia (descripción y severidad), reutilizando el endpoint existente | `Tareas/DetalleCliente` llama a `POST /api/impedimentos` (el mismo de HU-09), autogenerando el título a partir del título de la tarea |
| En Mis Tareas, la tarea con impedimento activo se ve marcada, y el Desarrollador ve el estado (Abierto/En atención/Resuelto) y el comentario de resolución de sus impedimentos | La marca ya existía (`TareaDto.Bloqueada`); la lista de impedimentos con estado y `Solucion` se agregó en `Tareas/DetalleCliente`, vía el nuevo `GET /api/impedimentos/por-tarea/{id}` |
| Reemplazar el "Próximamente" de Impedimentos en `_SidebarCliente` si ya no aplica | Se quitó: la función ahora vive dentro de "Mis Tareas" por tarea, no como pantalla separada |

## Fase 8: Alertas en el Dashboard (calculadas al abrir, sin tabla de notificaciones)

Sin cambios de estructura: `ParametrosAlerta` ya existía en v3 (con una fila global y otra para "Fintech Mobile App"), pero sin ningún endpoint para editarla. No se usó `vw_AlertasTareas` para las alertas de fecha porque no expone `FechaEntregaEstimada` y solo cubre el Sprint Activo (las alertas también necesitan Sprints Planificados); sí se reutilizó su mismo criterio de "bloqueada" (ya existente en `TareaDto.Bloqueada`) y el patrón `LEFT JOIN ParametrosAlerta` (proyecto y global) que ya usaba `ImpedimentosEndpoints` para `SuperaAlerta`.

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| Recuadro "Alertas" para PO, SM y Desarrollador (este último solo las suyas) con tareas por vencer/vencidas, impedimentos abiertos (resaltando los que superan los días sin resolver) e historias del Sprint activo con tareas atrasadas, cada una con enlace | `GET /api/alertas/proyectos/{id}` (rol `Permisos.AlertasVer`; para Desarrollador filtra por `IdResponsable`/`IdReportadoPor`); partial `_Alertas` incluida en `Home/Index` (PO/SM) y `Home/InicioCliente` (Desarrollador), con enlaces a `Tareas/Details`\|`DetalleCliente`, `Impedimentos/Details` y `Avance/Index`\|`Tareas/Cliente` según el rol |
| El SM o el PO editan los días de anticipación e impedimento sin resolver del proyecto activo, validando >= 0 | `PUT /api/alertas/proyectos/{id}/parametros` (rol `Permisos.AlertasGestionar`, `INSERT ... ON DUPLICATE KEY UPDATE` sobre `ParametrosAlerta`); modal "Parámetros" en la tarjeta de Alertas, solo visible para PO/SM |
| Si no hay fechas en las tareas, avisar "Agrega fechas a las tareas para activar el seguimiento" | Como `Tareas.FechaEntregaEstimada` no admite nulos, se interpretó como "el proyecto (o el Desarrollador) todavía no tiene tareas"; `AlertasProyectoDto.SinTareas` controla ese aviso |

## Entrega final: flujo de estados completo de Impedimentos (HU-09)

Se amplía `Impedimentos.Estado` con un cuarto valor, `'Cancelado'` (Reabrir simplemente vuelve el impedimento a `'Abierto'`, limpiando `CausaRaiz`/`Solucion`/`FechaResolucion`; no se agregó una tabla ni columnas nuevas para el motivo, se guarda como `Comentario` en `SeguimientoImpedimentos`, igual que los demás cambios de estado). Se agregó la columna `SeguimientoImpedimentos.Evidencia` para que los comentarios de seguimiento lleven, opcionalmente, un texto o un enlace. El ALTER exacto para bases ya creadas queda en la sección 14 de `BDScrumManager_MySQL_v2_a_v3_migracion.sql` (los checks de `Estado` y `EstadoNuevo` se crearon sin nombre en v3, así que el script los busca por contenido antes de reemplazarlos). Comentar en el historial de un impedimento dejó de ser por rol: ahora valida relación (quien lo reportó, su responsable de atención, o cualquier Scrum Master), igual para ver el detalle desde la vista cliente.

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| Flujo explícito Abierto → En atención (al asignar responsable) → Resuelto (solución obligatoria); Reabrir y Cancelar con motivo, solo el Scrum Master; fecha de resolución y días abierto visibles | `POST /api/impedimentos/{id}/reabrir` y `.../cancelar` (rol `Permisos.ImpedimentosGestionar`, motivo obligatorio ≤500 caracteres); botones "Reabrir"/"Cancelar" en `Impedimentos/Details` según el estado; `FechaResolucion` y `DiasAbierto` ya se mostraban en el detalle |
| Comentarios de seguimiento del SM, el responsable de atención y quien reportó, con evidencia opcional, en la misma línea de tiempo que los cambios de estado | `POST /api/impedimentos/{id}/comentarios` (abierto a los 3 roles, pero valida relación adentro: 403 si no corresponde); se inserta en `SeguimientoImpedimentos` con `EstadoNuevo = NULL`; el historial de `Impedimentos/Details` y `DetalleCliente` muestra `Evidencia` como enlace si empieza con `http(s)://` |
| El responsable de atención ve en su Dashboard los impedimentos que tiene asignados | `GET /api/impedimentos/asignados-a-mi` (cualquier rol, filtra por `IdResponsable` propio y estado Abierto/En atención); partial `_ImpedimentosAsignados` en `Home/Index` e `Home/InicioCliente` |
| Listado con filtros por estado, severidad y responsable; indicadores de abiertos/en atención/resueltos y tiempo promedio de resolución | `GET /api/impedimentos` agrega `idResponsable` y devuelve `{ Impedimentos, Indicadores }`; tarjetas de indicadores y filtro de responsable nuevos en `Impedimentos/Index` |
| Vista cliente: el Desarrollador ve los impedimentos que reportó y los que tiene asignados, y puede comentar | `GET /api/impedimentos/mios`; pantallas nuevas `Impedimentos/Cliente` (listas separadas) y `Impedimentos/DetalleCliente` (con el mismo formulario de comentario); enlace "Mis Impedimentos" en `_SidebarCliente` |
| Responsive en las pantallas nuevas y modificadas | `Impedimentos/Index` y `Cliente` mantienen tabla en escritorio y tarjetas en móvil, igual que el resto de la app |

## Entrega final: Planning Poker, roles correctos y acta de la sesión

El error reportado ("los Desarrolladores no pueden votar") no estaba en `RequireRoles` ni en el filtro de la Api, que ya incluían a Desarrollador en `RolesVotar`; de todas formas el modelo de roles cambia por completo en esta entrega (antes PO+SM moderaban y SM+Desarrollador votaban) y quedó re-verificado con curl. Se agrega la columna `SesionesPlanningPoker.Nota` (justificación obligatoria al cerrar, mismo patrón que `CausaRaiz`/`Solucion` en Impedimentos) con un nuevo check `ck_SesionesPlanningPoker_CerradaDocumentada`; las sesiones Cerradas sembradas en `BDScrumManager_MySQL_datos_iniciales.sql` y las de bases ya migradas sin `Nota` se completaron (la migración trae un `UPDATE` antes de crear el check). Consenso y "sugerir otra ronda" se calculan al vuelo a partir de los votos ya guardados (sin columnas nuevas): consenso si todos los votos (incluyendo "?") son idénticos; se sugiere otra ronda si los votos numéricos quedan separados por más de una carta en la secuencia 0,1,2,3,5,8,13,21. La actualización automática es un `location.reload()` cada 5 segundos mientras la ronda esté abierta y sin revelar (sin SignalR, tal como se pidió).

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| Solo el Scrum Master abre la sesión y modera (revelar, nueva ronda, cerrar); solo los Desarrolladores votan; el PO solo ve | `RolesModerar`/`Permisos.PlanningPokerModerar` = Scrum Master; `RolesVotar`/`Permisos.PlanningPokerVotar` = Desarrollador; `PerfilActivoViewModel.PuedeModerarPlanningPoker`/`PuedeVotarPlanningPoker` actualizados; botones en `PlanningPoker/Details` ya se mostraban según esas propiedades |
| Cartas 0,1,2,3,5,8,13,21,"?"; cualquier otro valor se rechaza | Ya validado contra `CartasValidas`/`CartasNumericasValidas` en `POST /votar` y `/cerrar` (sin cambios; reverificado con curl) |
| Actualización automática cada 5 segundos mientras la ronda esté abierta, mostrando quién votó | `setTimeout(() => location.reload(), 5000)` en `PlanningPoker/Details` mientras `Abierta` y no revelada; "Quién ha votado" ya existía |
| Historial de rondas anteriores dentro de la sesión | `GET /api/planning-poker/{id}` agrega `Historial` (rondas `< RondaActual`, siempre ya reveladas) con sus votos, mínimo/máximo/promedio y Consenso/SugerirOtraRonda; sección nueva en `PlanningPoker/Details` |
| Al revelar: Consenso si todos coinciden; sugerir otra ronda si min/máx quedan muy separados | Se calcula en `ConstruirDetalleAsync`/`EvaluarConsenso` para la ronda actual revelada y para cada ronda del historial; aviso verde/amarillo en `PlanningPoker/Details` |
| Al cerrar: estimación final + nota obligatoria; acta consultable desde la historia y la reunión vinculada | `POST /cerrar` exige `Nota` (≤500, 400 si falta); `GET /api/planning-poker` agrega `idHistoria`/`idReunion`; enlace "Poker" por historia en `Backlog/Index` y sección "Sesiones de Planning Poker" en `Reuniones/Details` (reuniones de Refinamiento/Planificación), ambos abren `PlanningPoker/Index` o `/Details` filtrados |
| Responsive | `PlanningPoker/Details` ya se apoya en columnas Bootstrap que se apilan en móvil, igual que el resto de pantallas de detalle de la app |

## Entrega final: Eventos SCRUM requeridos en Reuniones (sin tocar Retrospectiva, HU-11)

Se agregan dos tablas (`EvidenciaDiaria`, `AcuerdosReunion`) y se reutiliza lo que ya existía: `Aprobaciones` para la retroalimentación del Sprint Review, y `SesionesPlanningPoker.IdReunion` (que ya soportaba vincularse a una reunión) para el botón de Refinamiento. También se relaja a solo lectura el permiso de `GET /api/planning-poker/historias-elegibles` (antes exigía Scrum Master) para que la agenda de Refinamiento la pueda ver el Product Owner, y se agrega `PUT /api/backlog/historias/{id}/prioridad` para el ajuste rápido de prioridad desde ahí.

| Qué pidió el profesor | Dónde se ve en la app |
|---|---|
| Creación con días recurrentes (L, K, M, J, V, S, D) entre una fecha de inicio y una de fin | `GuardarReunionRequest.DiasSemana`/`FechaFin`; `POST /api/reuniones` crea una reunión por cada día marcado (o una sola si no se marca ninguno); botones de día y campo de fecha de fin en `Reuniones/Create`, que se auto-llenan con las fechas del Sprint elegido |
| No programar en fecha anterior a hoy ni hoy con hora ya pasada; hora fin > inicio; fecha fin ≥ inicio; al menos una reunión resultante | Las 4 validaciones viven en `POST /api/reuniones` (400 con mensaje específico cada una); probadas con curl: fecha pasada, hora fin < inicio y recurrencia L-V que generó las 5 fechas correctas |
| Daily Scrum: cada Desarrollador registra ayer/hoy/bloqueo; desde el bloqueo puede crear un impedimento vinculado a una tarea suya; la reunión muestra el resumen de todos | Tabla `EvidenciaDiaria` (única por reunión+usuario); `POST /api/reuniones/{id}/evidencia-diaria`; si marca "crear impedimento" se llama primero a `POST /api/impedimentos` (reutilizado tal cual) y el id queda enlazado; sección "Daily Scrum" en `Reuniones/Details` |
| Sprint Review: el PO registra retroalimentación por historia; la reunión muestra aceptadas/rechazadas | `POST /api/reuniones/{id}/historias/{idHistoria}/retroalimentar` inserta en `Aprobaciones` (IdCriterio/IdTarea nulos, ya exigía comentario para Rechazado); listado por historia del Sprint con el último resultado en `GET /api/reuniones/{id}` y sección "Sprint Review" en `Reuniones/Details` |
| Refinamiento: agenda automática con criterios pendientes, historias sin estimar (con botón para que el SM abra Planning Poker vinculado) e impedimentos "Llevar a reunión"; el PO ajusta la prioridad desde ahí | Los criterios pendientes e impedimentos ya existían; se agrega la sección "Historias sin estimar" reutilizando `GET /api/planning-poker/historias-elegibles` y el botón llama a `PlanningPokerController.Create` con `IdReunion` ya soportado; el ajuste de prioridad usa el nuevo `PUT /api/backlog/historias/{id}/prioridad` |
| Acuerdos de cada reunión: responsable y fecha límite, se pueden marcar cumplidos | Tabla `AcuerdosReunion`; `POST /api/reuniones/{id}/acuerdos` y `POST /api/reuniones/{id}/acuerdos/{idAcuerdo}/cumplir`; sección "Acuerdos" en `Reuniones/Details`, visible en cualquier tipo de reunión |
| Endpoints en `MapScrumApi`, permisos según la matriz, responsive | Todo nuevo vive dentro de `MapReunionesEndpoints`/`MapBacklogEndpoints`, ya registrados; Desarrollador solo registra su evidencia, PO solo retroalimenta/ajusta prioridad, PO+SM gestionan acuerdos; `Reuniones/Details` sigue el mismo patrón de tarjetas apiladas en móvil que el resto de la app |

## Entrega final: correcciones de pruebas en navegador (ruta/layout del Desarrollador, "Developer", Sprint Review, Acuerdos)

| Qué se corrigió | Dónde |
|---|---|
| El Desarrollador caía en `Home/Index` (administrativo) al entrar con `ReturnUrl=/` o al navegar a `/`, y veía el layout/sidebar administrativos en pantallas compartidas (Reuniones, Planning Poker, Acceso/Denegado) | `AccesoController.Entrar` ignora un `ReturnUrl` administrativo para Desarrollador (lista blanca de rutas de vista cliente) y cae a `InicioCliente`; `HomeController.Index` redirige a Desarrollador a `InicioCliente` en vez de dejarlo en el Dashboard; `_ViewStart.cshtml` elige `_LayoutCliente` para cualquier vista si el rol es Desarrollador, en vez de depender de que cada vista lo declare |
| Aparecía "Developer" en pantallas (p. ej. participantes de Reuniones) | `ProyectoMiembros.RolProyecto` usa `'Desarrollador'` en el script v3, los datos iniciales y el código (`ProyectosEndpoints`, `CapacidadHelper`, vistas de Proyectos); migración (sección 17) agrega el `UPDATE` para bases ya existentes |
| Sprint Review dejaba aceptar una historia con tareas sin Finalizar (HU-04) y usaba una lógica de aprobación propia | `POST /api/reuniones/{id}/historias/{idHistoria}/retroalimentar` ahora llama a `PlanificacionEndpoints.AceptarHistoriaAsync`/`RechazarHistoriaAsync` (antes `private`, ahora `internal`, reutilizadas tal cual, con el mismo bloqueo por tareas sin Finalizar y la misma actualización de `SprintHistorias`/`HistoriasUsuario`/`Aprobaciones`/Auditoría); se agregó un comentario opcional al aceptar (`AceptarHistoriaRequest`); `Reuniones/Details` oculta los botones de una historia ya decidida **en esa reunión** (el listado y el "ya decidida" ahora filtran por `IdReunion`) y muestra "Aceptada"/"Rechazada" en vez de "Aprobado"/"Rechazado" |
| El Responsable de un Acuerdo salía vacío si la reunión no tenía participantes | El `<select>` de Responsable en `Reuniones/Details` ahora lista los miembros del proyecto (`ReunionDetailsViewModel.MiembrosProyecto`), no los participantes de la reunión; si el proyecto no tiene miembros, muestra "Agrega participantes a la reunión para asignar responsables"; al crear una reunión, todos los miembros del proyecto quedan marcados como participantes por defecto |

## Entrega final: HU-08 Tablero Kanban (integración del trabajo de Jesús)

| Qué se integró | Dónde |
|---|---|
| Tareas planificadas de una historia ANTES de comprometerla a un Sprint, con tablero Kanban de 4 columnas (Pendiente / En progreso / En revisión / Finalizado) | Tabla nueva `TareasBacklog` (sección 18 de la migración; ya incluida en el script v3 fresco); `KanbanEndpoints.cs` (`GET /api/kanban/proyectos/{id}`, `POST /api/kanban/tareas/{id}/estado`, `POST /api/kanban/tareas/{id}/responsable`); `TableroController`/`Views/Tablero/Index.cshtml` |
| El Product Owner agrega/edita/quita tareas de una historia desde el mismo modal del Backlog | `BacklogEndpoints.SincronizarTareasAsync` (misma transacción que guardar la historia); `GuardarHistoriaRequest.Tareas`; UI en `Views/Backlog/Index.cshtml` + `backlog-jesus.js` |
| El Desarrollador solo puede mover sus propias tareas de estado; PO/SM pueden asignar responsable (debe ser miembro activo del proyecto) | Reglas dentro de `KanbanEndpoints.cs`, usando `MembresiaHelper` y `Permisos` ya existentes, sin tocar la matriz de permisos |
| Enlace "Tablero Kanban" habilitado en ambos sidebars (antes "Próximamente") | `_Sidebar.cshtml` y `_SidebarCliente.cshtml`; se conservó "Mis Impedimentos" en el de cliente |

Archivos de Jesús reubicados de la raíz del repo (donde los subió) a `Gestor-proyectos-scrum/...` para que compilen con la solución.
