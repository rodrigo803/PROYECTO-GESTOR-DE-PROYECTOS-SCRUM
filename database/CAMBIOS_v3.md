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
