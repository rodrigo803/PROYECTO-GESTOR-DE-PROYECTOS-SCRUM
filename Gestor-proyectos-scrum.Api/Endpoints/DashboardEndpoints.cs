using Dapper;
using Gestor_proyectos_scrum.Api.Data;
using Gestor_proyectos_scrum.Api.Models;
using Gestor_proyectos_scrum.Api.Services;
using MySqlConnector;

namespace Gestor_proyectos_scrum.Api.Endpoints;

/// <summary>
/// HU-10: Dashboard e Indicadores. Consolida métricas del proyecto activo, estado del Sprint
/// seleccionado, curva Burndown (ideal vs. real desde checkpoints inmutables AvanceTareas),
/// comparativo semanal (vw_AvanceSemanal), velocidad histórica, avance por historia (vw_AvanceHistoria),
/// tareas en riesgo (vw_AlertasTareas), carga de trabajo por desarrollador, línea de tiempo de
/// checkpoints recientes y ceremonias SCRUM.
/// </summary>
public static class DashboardEndpoints
{
    private static readonly string[] RolesDashboard = { RolNombres.ProductOwner, RolNombres.ScrumMaster };
    private static readonly string[] MesesCortos = ["Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"];

    public static void MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dashboard").WithTags("HU-10 Dashboard e Indicadores");

        // GET /api/dashboard/proyectos/{idProyecto:int}?idSprint=
        group.MapGet("/proyectos/{idProyecto:int}", async (
            int idProyecto,
            int? idSprint,
            HttpContext httpContext,
            ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idUsuarioActual = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);

            // 1. Validar que el proyecto exista y obtener su contexto + líderes SCRUM
            var proyecto = await conexion.QueryFirstOrDefaultAsync<ProyectoContextoRow>(@"
                SELECT
                    p.IdProyecto,
                    p.Codigo AS ProyectoCodigo,
                    p.Nombre AS ProyectoNombre,
                    p.Descripcion AS ProyectoDescripcion,
                    p.Estado AS ProyectoEstado,
                    p.FechaInicio AS ProyectoFechaInicio,
                    p.FechaFin AS ProyectoFechaFin,
                    p.DuracionSprintDias,
                    (SELECT CONCAT(u.Nombre, ' ', u.Apellidos)
                     FROM ProyectoMiembros pm INNER JOIN Usuarios u ON u.IdUsuario = pm.IdUsuario
                     WHERE pm.IdProyecto = p.IdProyecto AND pm.RolProyecto = 'Product Owner'
                     ORDER BY pm.FechaIngreso ASC LIMIT 1) AS ProductOwnerNombre,
                    (SELECT CONCAT(u.Nombre, ' ', u.Apellidos)
                     FROM ProyectoMiembros pm INNER JOIN Usuarios u ON u.IdUsuario = pm.IdUsuario
                     WHERE pm.IdProyecto = p.IdProyecto AND pm.RolProyecto = 'Scrum Master'
                     ORDER BY pm.FechaIngreso ASC LIMIT 1) AS ScrumMasterNombre
                FROM Proyectos p
                WHERE p.IdProyecto = @IdProyecto;",
                new { IdProyecto = idProyecto });

            if (proyecto is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el proyecto con ID {idProyecto}."));
            }

            // 2. Validar membresía del usuario actual en el proyecto
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, idUsuarioActual))
            {
                return Results.Json(
                    new ApiErrorResponse("No tienes acceso a ese proyecto."),
                    statusCode: StatusCodes.Status403Forbidden);
            }

            var respuesta = new DashboardResumenDto
            {
                IdProyecto = proyecto.IdProyecto,
                ProyectoCodigo = proyecto.ProyectoCodigo,
                ProyectoNombre = proyecto.ProyectoNombre,
                ProyectoDescripcion = proyecto.ProyectoDescripcion,
                ProyectoEstado = proyecto.ProyectoEstado,
                ProyectoFechaInicio = proyecto.ProyectoFechaInicio,
                ProyectoFechaFin = proyecto.ProyectoFechaFin,
                DuracionSprintDias = proyecto.DuracionSprintDias,
                ProductOwnerNombre = proyecto.ProductOwnerNombre,
                ScrumMasterNombre = proyecto.ScrumMasterNombre
            };

            // 3. Cargar Sprints del proyecto (orden cronológico)
            var sprintsProyecto = (await conexion.QueryAsync<DashboardSprintOpcionDto>(@"
                SELECT IdSprint, Nombre, Estado, FechaInicio, FechaFin
                FROM Sprints
                WHERE IdProyecto = @IdProyecto
                ORDER BY FechaInicio ASC, IdSprint ASC;",
                new { IdProyecto = idProyecto })).ToList();

            respuesta.SprintsProyecto = sprintsProyecto;

            // 4. Cargar serie de Velocidad Histórica por Sprint (orden cronológico)
            var velocidadHistorica = (await conexion.QueryAsync<VelocidadSprintDto>(@"
                SELECT
                    s.IdSprint,
                    s.Nombre AS NombreSprint,
                    s.Estado,
                    s.CapacidadPuntos,
                    COALESCE(SUM(CASE WHEN sh.Resultado IN ('Comprometida', 'Terminada') THEN h.Estimacion ELSE 0 END), 0) AS PuntosComprometidos,
                    COALESCE(SUM(CASE WHEN sh.Resultado = 'Terminada' THEN h.Estimacion ELSE 0 END), 0) AS PuntosCompletados
                FROM Sprints s
                LEFT JOIN SprintHistorias sh ON sh.IdSprint = s.IdSprint
                LEFT JOIN HistoriasUsuario h ON h.IdHistoria = sh.IdHistoria
                WHERE s.IdProyecto = @IdProyecto
                GROUP BY s.IdSprint, s.Nombre, s.Estado, s.CapacidadPuntos, s.FechaInicio
                ORDER BY s.FechaInicio ASC, s.IdSprint ASC;",
                new { IdProyecto = idProyecto })).ToList();

            respuesta.VelocidadHistorica = velocidadHistorica;

            // 5. Calcular KPIs globales de salud del proyecto (incluyendo embudo de Backlog y Criterios)
            respuesta.SaludProyecto = await ConstruirSaludProyectoAsync(conexion, idProyecto, sprintsProyecto, velocidadHistorica);

            // 6. Cargar próximas ceremonias / reuniones recientes del proyecto
            respuesta.ProximasReuniones = (await conexion.QueryAsync<DashboardReunionResumenDto>(@"
                SELECT
                    r.IdReunion,
                    r.Tipo,
                    s.Nombre AS SprintNombre,
                    r.Fecha,
                    r.HoraInicio,
                    r.HoraFin,
                    r.Estado,
                    r.Notas,
                    (SELECT COUNT(*) FROM ReunionParticipantes rp WHERE rp.IdReunion = r.IdReunion) AS TotalParticipantes
                FROM Reuniones r
                LEFT JOIN Sprints s ON s.IdSprint = r.IdSprint
                WHERE r.IdProyecto = @IdProyecto AND r.Estado <> 'Cancelada'
                ORDER BY
                    CASE WHEN r.Estado = 'Programada' THEN 0 ELSE 1 END ASC,
                    CASE WHEN r.Estado = 'Programada' THEN r.Fecha END ASC,
                    r.Fecha DESC,
                    r.HoraInicio ASC
                LIMIT 5;",
                new { IdProyecto = idProyecto })).ToList();

            // 7. Seleccionar Sprint a analizar:
            //    idSprint solicitado (si pertenece al proyecto) -> 'Activo' -> último 'Cerrado' -> próximo 'Planificado'
            var idSprintTarget = ResolverIdSprintAnalizado(sprintsProyecto, idSprint);

            // 8. Cargar carga de trabajo por Desarrollador del proyecto (en el Sprint seleccionado, o 0 si no hay Sprint)
            respuesta.CargaDesarrolladores = await ConstruirCargaDesarrolladoresAsync(conexion, idProyecto, idSprintTarget);

            if (!idSprintTarget.HasValue)
            {
                return Results.Ok(respuesta);
            }

            // 9. Cargar métricas completas del Sprint analizado (usando vw_AvanceSprint)
            var sprintActual = await ConstruirSprintActualAsync(conexion, idSprintTarget.Value);
            respuesta.SprintActual = sprintActual;

            if (sprintActual is null)
            {
                return Results.Ok(respuesta);
            }

            // 10. Calcular serie del Burndown Chart desde checkpoints inmutables (AvanceTareas)
            respuesta.Burndown = await ConstruirBurndownAsync(conexion, sprintActual);

            // 11. Consultar comparativo semanal directamente desde vw_AvanceSemanal
            respuesta.AvanceSemanal = (await conexion.QueryAsync<AvanceSemanalPuntoDto>(@"
                SELECT
                    Semana,
                    COALESCE(TotalPuntos, 0) AS TotalPuntos,
                    COALESCE(PuntosGanadosSemana, 0) AS PuntosGanadosSemana,
                    COALESCE(AvanceAcumulado, 0) AS AvanceAcumulado
                FROM vw_AvanceSemanal
                WHERE IdSprint = @IdSprint
                ORDER BY Semana ASC;",
                new { IdSprint = sprintActual.IdSprint })).ToList();

            // 12. Consultar avance detallado por Historia de Usuario desde vw_AvanceHistoria
            respuesta.AvanceHistorias = (await conexion.QueryAsync<DashboardHistoriaAvanceDto>(@"
                SELECT
                    vah.IdSprintHistoria,
                    vah.IdHistoria,
                    vah.Codigo,
                    h.Quiero,
                    h.Prioridad,
                    vah.Estimacion,
                    sh.Resultado,
                    vah.TotalTareas,
                    COALESCE(vah.PuntosTotales, 0) AS PuntosTotales,
                    COALESCE(vah.AvancePonderado, 0) AS AvancePonderado,
                    COALESCE(vah.AvanceSimple, 0) AS AvanceSimple,
                    COALESCE(vah.HorasEstimadas, 0) AS HorasEstimadas,
                    COALESCE(vah.HorasReales, 0) AS HorasReales
                FROM vw_AvanceHistoria vah
                INNER JOIN SprintHistorias sh ON sh.IdSprintHistoria = vah.IdSprintHistoria
                INNER JOIN HistoriasUsuario h ON h.IdHistoria = vah.IdHistoria
                WHERE vah.IdSprint = @IdSprint
                ORDER BY h.OrdenPrioridad ASC, vah.IdSprintHistoria ASC;",
                new { IdSprint = sprintActual.IdSprint })).ToList();

            // 13. Consultar alertas de tareas en riesgo desde vw_AlertasTareas
            respuesta.TareasEnRiesgo = (await conexion.QueryAsync<AlertaTareaDashboardDto>(@"
                SELECT
                    va.IdTarea,
                    h.Codigo AS HistoriaCodigo,
                    va.Titulo,
                    CASE WHEN u.IdUsuario IS NULL THEN NULL ELSE CONCAT(u.Nombre, ' ', u.Apellidos) END AS ResponsableNombre,
                    va.Estado,
                    va.PorcentajeAvance,
                    va.UltimoMovimiento,
                    COALESCE(va.DiasSinMovimiento, 0) AS DiasSinMovimiento,
                    va.Bloqueada,
                    va.Atrasada
                FROM vw_AlertasTareas va
                INNER JOIN Tareas t ON t.IdTarea = va.IdTarea
                INNER JOIN SprintHistorias sh ON sh.IdSprintHistoria = t.IdSprintHistoria
                INNER JOIN HistoriasUsuario h ON h.IdHistoria = sh.IdHistoria
                LEFT JOIN Usuarios u ON u.IdUsuario = va.IdResponsable
                WHERE va.IdSprint = @IdSprint
                ORDER BY va.Bloqueada DESC, va.Atrasada DESC, va.DiasSinMovimiento DESC, va.IdTarea ASC;",
                new { IdSprint = sprintActual.IdSprint })).ToList();

            // 14. Consultar últimos checkpoints inmutables (AvanceTareas) del Sprint analizado
            respuesta.UltimosCheckpoints = (await conexion.QueryAsync<DashboardCheckpointRecienteDto>(@"
                SELECT
                    a.IdAvance,
                    a.IdTarea,
                    t.Titulo AS TareaTitulo,
                    h.Codigo AS HistoriaCodigo,
                    CONCAT(u.Nombre, ' ', u.Apellidos) AS UsuarioNombre,
                    a.Fecha,
                    a.PorcentajeAnterior,
                    a.PorcentajeNuevo,
                    a.HorasTrabajadas,
                    a.EstadoAnterior,
                    a.EstadoNuevo,
                    a.Justificacion,
                    a.IdImpedimento,
                    imp.Titulo AS ImpedimentoTitulo
                FROM AvanceTareas a
                INNER JOIN Tareas t ON t.IdTarea = a.IdTarea
                INNER JOIN SprintHistorias sh ON sh.IdSprintHistoria = t.IdSprintHistoria
                INNER JOIN HistoriasUsuario h ON h.IdHistoria = sh.IdHistoria
                INNER JOIN Usuarios u ON u.IdUsuario = a.IdUsuario
                LEFT JOIN Impedimentos imp ON imp.IdImpedimento = a.IdImpedimento
                WHERE sh.IdSprint = @IdSprint
                ORDER BY a.Fecha DESC, a.IdAvance DESC
                LIMIT 8;",
                new { IdSprint = sprintActual.IdSprint })).ToList();

            return Results.Ok(respuesta);
        })
        .RequireRoles(RolesDashboard);
    }

    private static int? ResolverIdSprintAnalizado(List<DashboardSprintOpcionDto> sprints, int? idSprintSolicitado)
    {
        if (sprints.Count == 0)
        {
            return null;
        }

        if (idSprintSolicitado.HasValue && sprints.Any(s => s.IdSprint == idSprintSolicitado.Value))
        {
            return idSprintSolicitado.Value;
        }

        var activo = sprints.FirstOrDefault(s =>
            string.Equals(s.Estado, "Activo", StringComparison.OrdinalIgnoreCase));
        if (activo is not null)
        {
            return activo.IdSprint;
        }

        var ultimoCerrado = sprints
            .Where(s => string.Equals(s.Estado, "Cerrado", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(s => s.FechaFin)
            .ThenByDescending(s => s.IdSprint)
            .FirstOrDefault();
        if (ultimoCerrado is not null)
        {
            return ultimoCerrado.IdSprint;
        }

        var proximoPlanificado = sprints
            .Where(s => string.Equals(s.Estado, "Planificado", StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.FechaInicio)
            .ThenBy(s => s.IdSprint)
            .FirstOrDefault();

        return proximoPlanificado?.IdSprint ?? sprints[0].IdSprint;
    }

    private static async Task<DashboardSaludProyectoDto> ConstruirSaludProyectoAsync(
        MySqlConnection conexion,
        int idProyecto,
        List<DashboardSprintOpcionDto> sprints,
        List<VelocidadSprintDto> velocidadHistorica)
    {
        var sprintsCerradosVelocidad = velocidadHistorica
            .Where(v => string.Equals(v.Estado, "Cerrado", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var velocidadPromedio = sprintsCerradosVelocidad.Count > 0
            ? Math.Round((decimal)sprintsCerradosVelocidad.Average(v => v.PuntosCompletados), 1)
            : 0m;

        var salud = await conexion.QuerySingleAsync<DashboardSaludProyectoDto>(@"
            SELECT
                (SELECT COUNT(*) FROM ProyectoMiembros pm WHERE pm.IdProyecto = @IdProyecto AND pm.RolProyecto = 'Desarrollador') AS TotalDesarrolladores,
                (SELECT COALESCE(SUM(pm.CapacidadPuntosSprint), 0) FROM ProyectoMiembros pm WHERE pm.IdProyecto = @IdProyecto AND pm.RolProyecto = 'Desarrollador') AS CapacidadEquipoSprint,
                (SELECT COUNT(*) FROM HistoriasUsuario h WHERE h.IdProyecto = @IdProyecto) AS TotalHistoriasBacklog,
                (SELECT COALESCE(SUM(CASE WHEN h.Prioridad = 'Alta' THEN 1 ELSE 0 END), 0) FROM HistoriasUsuario h WHERE h.IdProyecto = @IdProyecto) AS HistoriasPrioridadAlta,
                (SELECT COALESCE(SUM(CASE WHEN h.Estado = 'Terminada' THEN 1 ELSE 0 END), 0) FROM HistoriasUsuario h WHERE h.IdProyecto = @IdProyecto) AS HistoriasTerminadasProyecto,
                (SELECT COALESCE(SUM(CASE WHEN h.Estado = 'En Sprint' THEN 1 ELSE 0 END), 0) FROM HistoriasUsuario h WHERE h.IdProyecto = @IdProyecto) AS HistoriasEnSprint,
                (SELECT COALESCE(SUM(CASE WHEN h.Estado = 'Lista' THEN 1 ELSE 0 END), 0) FROM HistoriasUsuario h WHERE h.IdProyecto = @IdProyecto) AS HistoriasListas,
                (SELECT COALESCE(SUM(CASE WHEN h.Estado = 'Pendiente' THEN 1 ELSE 0 END), 0) FROM HistoriasUsuario h WHERE h.IdProyecto = @IdProyecto) AS HistoriasPendientes,
                (SELECT COALESCE(SUM(CASE WHEN h.Estimacion = 0 AND h.Estado <> 'Terminada' THEN 1 ELSE 0 END), 0) FROM HistoriasUsuario h WHERE h.IdProyecto = @IdProyecto) AS HistoriasSinEstimar,
                (SELECT COUNT(*) FROM CriteriosAceptacion ca INNER JOIN HistoriasUsuario hc ON hc.IdHistoria = ca.IdHistoria WHERE hc.IdProyecto = @IdProyecto) AS CriteriosTotales,
                (SELECT COALESCE(SUM(CASE WHEN ca.Estado = 'Aprobado' THEN 1 ELSE 0 END), 0) FROM CriteriosAceptacion ca INNER JOIN HistoriasUsuario hc ON hc.IdHistoria = ca.IdHistoria WHERE hc.IdProyecto = @IdProyecto) AS CriteriosAprobados,
                (SELECT COALESCE(SUM(CASE WHEN ca.Estado = 'Pendiente' THEN 1 ELSE 0 END), 0) FROM CriteriosAceptacion ca INNER JOIN HistoriasUsuario hc ON hc.IdHistoria = ca.IdHistoria WHERE hc.IdProyecto = @IdProyecto) AS CriteriosPendientes,
                (SELECT COALESCE(SUM(CASE WHEN ca.Estado = 'Rechazado' THEN 1 ELSE 0 END), 0) FROM CriteriosAceptacion ca INNER JOIN HistoriasUsuario hc ON hc.IdHistoria = ca.IdHistoria WHERE hc.IdProyecto = @IdProyecto) AS CriteriosRechazados,
                (SELECT COALESCE(SUM(CASE WHEN i.Estado IN ('Abierto', 'En atención') THEN 1 ELSE 0 END), 0)
                 FROM Impedimentos i INNER JOIN Sprints si ON si.IdSprint = i.IdSprint WHERE si.IdProyecto = @IdProyecto) AS ImpedimentosAbiertos,
                (SELECT COALESCE(SUM(CASE WHEN i.Estado IN ('Abierto', 'En atención') AND i.Severidad IN ('Crítica', 'Alta') THEN 1 ELSE 0 END), 0)
                 FROM Impedimentos i INNER JOIN Sprints si ON si.IdSprint = i.IdSprint WHERE si.IdProyecto = @IdProyecto) AS ImpedimentosCriticosOAltos,
                (SELECT COALESCE(SUM(CASE WHEN i.Estado IN ('Abierto', 'En atención') AND i.LlevarAReunion = 1 THEN 1 ELSE 0 END), 0)
                 FROM Impedimentos i INNER JOIN Sprints si ON si.IdSprint = i.IdSprint WHERE si.IdProyecto = @IdProyecto) AS ImpedimentosLlevarAReunion,
                (SELECT COUNT(*) FROM Reuniones re WHERE re.IdProyecto = @IdProyecto AND re.Estado = 'Programada') AS ReunionesProgramadas,
                (SELECT COUNT(*) FROM Retrospectivas rt INNER JOIN Sprints sr ON sr.IdSprint = rt.IdSprint WHERE sr.IdProyecto = @IdProyecto) AS RetrospectivasRegistradas,
                (SELECT COUNT(*) FROM SesionesPlanningPoker sp INNER JOIN HistoriasUsuario hp ON hp.IdHistoria = sp.IdHistoria WHERE hp.IdProyecto = @IdProyecto AND sp.Estado = 'Abierta') AS SesionesPokerAbiertas;",
            new { IdProyecto = idProyecto });

        salud.SprintsTotales = sprints.Count;
        salud.SprintsActivos = sprints.Count(s => string.Equals(s.Estado, "Activo", StringComparison.OrdinalIgnoreCase));
        salud.SprintsPlanificados = sprints.Count(s => string.Equals(s.Estado, "Planificado", StringComparison.OrdinalIgnoreCase));
        salud.SprintsCerrados = sprints.Count(s => string.Equals(s.Estado, "Cerrado", StringComparison.OrdinalIgnoreCase));
        salud.VelocidadPromedio = velocidadPromedio;

        return salud;
    }

    private static async Task<List<DashboardCargaDesarrolladorDto>> ConstruirCargaDesarrolladoresAsync(
        MySqlConnection conexion,
        int idProyecto,
        int? idSprint)
    {
        var filas = await conexion.QueryAsync<DashboardCargaDesarrolladorDto>(@"
            SELECT
                u.IdUsuario,
                CONCAT(u.Nombre, ' ', u.Apellidos) AS NombreCompleto,
                u.Correo,
                pm.CapacidadPuntosSprint,
                COALESCE(td.TareasAsignadas, 0) AS TareasAsignadas,
                COALESCE(td.TareasEnProgreso, 0) AS TareasEnProgreso,
                COALESCE(td.TareasFinalizadas, 0) AS TareasFinalizadas,
                COALESCE(td.TareasBloqueadas, 0) AS TareasBloqueadas,
                COALESCE(td.PuntosEsfuerzoAsignados, 0) AS PuntosEsfuerzoAsignados,
                COALESCE(td.HorasEstimadas, 0) AS HorasEstimadas,
                COALESCE(td.HorasReales, 0) AS HorasReales,
                COALESCE(td.AvancePonderado, 0) AS AvancePonderado
            FROM ProyectoMiembros pm
            INNER JOIN Usuarios u ON u.IdUsuario = pm.IdUsuario
            LEFT JOIN (
                SELECT
                    t.IdResponsable,
                    COUNT(t.IdTarea) AS TareasAsignadas,
                    SUM(CASE WHEN t.Estado IN ('En progreso', 'En revisión') THEN 1 ELSE 0 END) AS TareasEnProgreso,
                    SUM(CASE WHEN t.Estado = 'Finalizado' THEN 1 ELSE 0 END) AS TareasFinalizadas,
                    SUM(CASE WHEN t.Estado <> 'Finalizado' AND EXISTS (
                        SELECT 1 FROM Impedimentos i
                        WHERE i.IdTarea = t.IdTarea AND i.Estado IN ('Abierto', 'En atención')
                    ) THEN 1 ELSE 0 END) AS TareasBloqueadas,
                    COALESCE(SUM(t.PuntosEsfuerzo), 0) AS PuntosEsfuerzoAsignados,
                    COALESCE(SUM(t.HorasEstimadas), 0) AS HorasEstimadas,
                    COALESCE(SUM(t.HorasReales), 0) AS HorasReales,
                    CAST(CASE WHEN COALESCE(SUM(t.PuntosEsfuerzo), 0) = 0 THEN 0
                              ELSE SUM(t.PuntosEsfuerzo * t.PorcentajeAvance) / SUM(t.PuntosEsfuerzo)
                         END AS DECIMAL(5,1)) AS AvancePonderado
                FROM Tareas t
                INNER JOIN SprintHistorias sh ON sh.IdSprintHistoria = t.IdSprintHistoria
                WHERE (@IdSprint IS NOT NULL AND sh.IdSprint = @IdSprint)
                GROUP BY t.IdResponsable
            ) td ON td.IdResponsable = u.IdUsuario
            WHERE pm.IdProyecto = @IdProyecto AND pm.RolProyecto = 'Desarrollador'
            ORDER BY PuntosEsfuerzoAsignados DESC, u.Nombre ASC;",
            new { IdProyecto = idProyecto, IdSprint = idSprint });

        return filas.ToList();
    }

    private static async Task<DashboardSprintActualDto?> ConstruirSprintActualAsync(MySqlConnection conexion, int idSprint)
    {
        var fila = await conexion.QueryFirstOrDefaultAsync<DashboardSprintActualDto>(@"
            SELECT
                s.IdSprint,
                s.Nombre,
                s.Objetivo,
                s.Estado,
                s.FechaInicio,
                s.FechaFin,
                s.CapacidadPuntos,
                COALESCE(sh_res.PuntosComprometidos, 0) AS PuntosComprometidos,
                COALESCE(sh_res.PuntosCompletados, 0) AS PuntosCompletados,
                COALESCE(sh_res.TotalHistorias, 0) AS TotalHistorias,
                COALESCE(sh_res.HistoriasTerminadas, 0) AS HistoriasTerminadas,
                COALESCE(sh_res.HistoriasComprometidas, 0) AS HistoriasComprometidas,
                COALESCE(v.TotalTareas, 0) AS TotalTareas,
                COALESCE(v.Pendientes, 0) AS TareasPendientes,
                COALESCE(v.EnProgreso, 0) AS TareasEnProgreso,
                COALESCE(v.EnRevision, 0) AS TareasEnRevision,
                COALESCE(v.Finalizadas, 0) AS TareasFinalizadas,
                COALESCE(v.AvancePonderado, 0) AS AvancePonderado,
                COALESCE((
                    SELECT CAST(COALESCE(AVG(t2.PorcentajeAvance), 0) AS DECIMAL(5,1))
                    FROM Tareas t2
                    INNER JOIN SprintHistorias sh2 ON sh2.IdSprintHistoria = t2.IdSprintHistoria
                    WHERE sh2.IdSprint = s.IdSprint
                ), 0) AS AvanceSimple,
                COALESCE(v.HorasEstimadas, 0) AS HorasEstimadas,
                COALESCE(v.HorasReales, 0) AS HorasReales
            FROM Sprints s
            LEFT JOIN vw_AvanceSprint v ON v.IdSprint = s.IdSprint
            LEFT JOIN (
                SELECT
                    sh.IdSprint,
                    COUNT(sh.IdSprintHistoria) AS TotalHistorias,
                    SUM(CASE WHEN sh.Resultado = 'Terminada' THEN 1 ELSE 0 END) AS HistoriasTerminadas,
                    SUM(CASE WHEN sh.Resultado = 'Comprometida' THEN 1 ELSE 0 END) AS HistoriasComprometidas,
                    COALESCE(SUM(CASE WHEN sh.Resultado IN ('Comprometida', 'Terminada') THEN h.Estimacion ELSE 0 END), 0) AS PuntosComprometidos,
                    COALESCE(SUM(CASE WHEN sh.Resultado = 'Terminada' THEN h.Estimacion ELSE 0 END), 0) AS PuntosCompletados
                FROM SprintHistorias sh
                INNER JOIN HistoriasUsuario h ON h.IdHistoria = sh.IdHistoria
                GROUP BY sh.IdSprint
            ) sh_res ON sh_res.IdSprint = s.IdSprint
            WHERE s.IdSprint = @IdSprint;",
            new { IdSprint = idSprint });

        if (fila is null)
        {
            return null;
        }

        var inicio = fila.FechaInicio.Date;
        var fin = fila.FechaFin.Date;
        var hoy = DateTime.Today;

        var diasTotales = Math.Max(1, (fin - inicio).Days + 1);
        int diasTranscurridos;
        int diasRestantes;

        if (string.Equals(fila.Estado, "Cerrado", StringComparison.OrdinalIgnoreCase))
        {
            diasTranscurridos = diasTotales;
            diasRestantes = 0;
        }
        else if (hoy < inicio)
        {
            diasTranscurridos = 0;
            diasRestantes = diasTotales;
        }
        else if (hoy > fin)
        {
            diasTranscurridos = diasTotales;
            diasRestantes = 0;
        }
        else
        {
            diasTranscurridos = Math.Clamp((hoy - inicio).Days + 1, 0, diasTotales);
            diasRestantes = Math.Max(0, (fin - hoy).Days);
        }

        fila.DiasTotales = diasTotales;
        fila.DiasTranscurridos = diasTranscurridos;
        fila.DiasRestantes = diasRestantes;

        return fila;
    }

    private static async Task<List<BurndownPuntoDto>> ConstruirBurndownAsync(
        MySqlConnection conexion,
        DashboardSprintActualDto sprint)
    {
        // 1. Obtener esfuerzo total de las tareas del Sprint
        var totalEsfuerzoTareas = await conexion.ExecuteScalarAsync<decimal>(@"
            SELECT COALESCE(SUM(t.PuntosEsfuerzo), 0)
            FROM Tareas t
            INNER JOIN SprintHistorias sh ON sh.IdSprintHistoria = t.IdSprintHistoria
            WHERE sh.IdSprint = @IdSprint;",
            new { IdSprint = sprint.IdSprint });

        var totalEsfuerzo = totalEsfuerzoTareas > 0
            ? totalEsfuerzoTareas
            : sprint.PuntosComprometidos;

        if (totalEsfuerzo <= 0)
        {
            return new List<BurndownPuntoDto>();
        }

        // 2. Obtener puntos de esfuerzo ganados por día desde AvanceTareas
        var avancesPorDia = (await conexion.QueryAsync<AvanceDiaRow>(@"
            SELECT
                DATE(a.Fecha) AS FechaDia,
                COALESCE(SUM(t.PuntosEsfuerzo * (a.PorcentajeNuevo - a.PorcentajeAnterior) / 100.0), 0) AS PuntosGanados
            FROM AvanceTareas a
            INNER JOIN Tareas t ON t.IdTarea = a.IdTarea
            INNER JOIN SprintHistorias sh ON sh.IdSprintHistoria = t.IdSprintHistoria
            WHERE sh.IdSprint = @IdSprint
            GROUP BY DATE(a.Fecha)
            ORDER BY FechaDia ASC;",
            new { IdSprint = sprint.IdSprint })).ToList();

        var inicio = sprint.FechaInicio.Date;
        var fin = sprint.FechaFin.Date;
        var hoy = DateTime.Today;
        var nDias = Math.Max(1, (fin - inicio).Days);

        // Si dura más de 31 días, agrupar inteligentemente los puntos del eje X incluyendo siempre inicio y fin
        var indicesDias = new List<int>();
        if (nDias <= 31)
        {
            for (var i = 0; i <= nDias; i++)
            {
                indicesDias.Add(i);
            }
        }
        else
        {
            var paso = (int)Math.Ceiling(nDias / 24.0);
            for (var i = 0; i < nDias; i += paso)
            {
                indicesDias.Add(i);
            }
            if (indicesDias[^1] != nDias)
            {
                indicesDias.Add(nDias);
            }
        }

        var esActivo = string.Equals(sprint.Estado, "Activo", StringComparison.OrdinalIgnoreCase);
        var esPlanificado = string.Equals(sprint.Estado, "Planificado", StringComparison.OrdinalIgnoreCase);

        var puntos = new List<BurndownPuntoDto>(indicesDias.Count);
        foreach (var i in indicesDias)
        {
            var fechaPunto = inicio.AddDays(i);
            var ideal = Math.Max(0m, Math.Round(totalEsfuerzo * (1m - (decimal)i / nDias), 2));

            decimal? realRestante;
            if ((esActivo || esPlanificado) && fechaPunto > hoy)
            {
                realRestante = null;
            }
            else
            {
                var puntosGanadosHastaFecha = avancesPorDia
                    .Where(a => a.FechaDia.Date <= fechaPunto)
                    .Sum(a => a.PuntosGanados);

                realRestante = Math.Max(0m, Math.Round(totalEsfuerzo - puntosGanadosHastaFecha, 2));
            }

            puntos.Add(new BurndownPuntoDto
            {
                Fecha = fechaPunto,
                Etiqueta = FormatearEtiquetaDia(fechaPunto),
                IdealRestante = ideal,
                RealRestante = realRestante
            });
        }

        return puntos;
    }

    private static string FormatearEtiquetaDia(DateTime fecha)
    {
        var mes = MesesCortos[Math.Clamp(fecha.Month - 1, 0, 11)];
        return $"{fecha.Day:00} {mes}";
    }

    private sealed class ProyectoContextoRow
    {
        public int IdProyecto { get; set; }
        public string ProyectoCodigo { get; set; } = string.Empty;
        public string ProyectoNombre { get; set; } = string.Empty;
        public string ProyectoDescripcion { get; set; } = string.Empty;
        public string ProyectoEstado { get; set; } = string.Empty;
        public DateTime ProyectoFechaInicio { get; set; }
        public DateTime ProyectoFechaFin { get; set; }
        public int DuracionSprintDias { get; set; }
        public string? ProductOwnerNombre { get; set; }
        public string? ScrumMasterNombre { get; set; }
    }

    private sealed class AvanceDiaRow
    {
        public DateTime FechaDia { get; set; }
        public decimal PuntosGanados { get; set; }
    }
}
