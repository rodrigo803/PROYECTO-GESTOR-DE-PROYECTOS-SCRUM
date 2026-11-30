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
