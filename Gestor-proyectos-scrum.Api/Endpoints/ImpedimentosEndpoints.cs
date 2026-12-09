using Dapper;
using Gestor_proyectos_scrum.Api.Data;
using Gestor_proyectos_scrum.Api.Models;
using Gestor_proyectos_scrum.Api.Services;
using MySqlConnector;

namespace Gestor_proyectos_scrum.Api.Endpoints;

/// <summary>HU-09 (Fase 4a): Impedimentos. Cualquier miembro del proyecto puede reportar uno,
/// vinculado a una tarea o historia del Sprint activo; solo el Scrum Master prioriza, asigna
/// responsable, marca "Llevar a reunión" y resuelve. El Product Owner solo los lista.</summary>
public static class ImpedimentosEndpoints
{
    private static readonly string[] SeveridadesValidas = ["Crítica", "Alta", "Media", "Baja"];
    private static readonly string[] EstadosValidos = ["Abierto", "En atención", "Resuelto", "Cancelado"];
    private static readonly string[] RolesLectura = { RolNombres.ProductOwner, RolNombres.ScrumMaster };
    private static readonly string[] RolesGestion = { RolNombres.ScrumMaster };
    private static readonly string[] RolesRegistrar = { RolNombres.ProductOwner, RolNombres.ScrumMaster, RolNombres.Desarrollador };

    /// <summary>Entrega final: comentar y ver el detalle propio no son por rol sino por relación
    /// con el impedimento (quien lo reportó, su responsable de atención, o cualquier Scrum Master);
    /// este arreglo solo abre la puerta del rol, la relación se valida dentro de cada endpoint.</summary>
    private static readonly string[] RolesComentar = { RolNombres.ProductOwner, RolNombres.ScrumMaster, RolNombres.Desarrollador };

    private const string SqlImpedimentoBase = @"
        SELECT
            i.IdImpedimento, i.IdSprint, s.Nombre AS SprintNombre, s.IdProyecto, p.Codigo AS ProyectoCodigo,
            i.IdHistoria, h.Codigo AS HistoriaCodigo,
            i.IdTarea, t.Titulo AS TareaTitulo,
            i.Titulo, i.Descripcion, i.Severidad, i.Estado,
            i.IdReportadoPor, CONCAT(ur.Nombre, ' ', ur.Apellidos) AS ReportadoPorNombre,
            i.IdResponsable,
            CASE WHEN ures.IdUsuario IS NULL THEN NULL ELSE CONCAT(ures.Nombre, ' ', ures.Apellidos) END AS ResponsableNombre,
            i.FechaReporte, i.CausaRaiz, i.Solucion, i.FechaResolucion, i.LlevarAReunion,
            DATEDIFF(COALESCE(i.FechaResolucion, NOW()), i.FechaReporte) AS DiasAbierto,
            CASE WHEN i.Estado <> 'Resuelto'
                      AND DATEDIFF(NOW(), i.FechaReporte) > COALESCE(pa.DiasImpedimentoSinResolver, pag.DiasImpedimentoSinResolver, 3)
                 THEN 1 ELSE 0 END AS SuperaAlerta
        FROM Impedimentos i
        INNER JOIN Sprints s ON s.IdSprint = i.IdSprint
        INNER JOIN Proyectos p ON p.IdProyecto = s.IdProyecto
        LEFT JOIN HistoriasUsuario h ON h.IdHistoria = i.IdHistoria
        LEFT JOIN Tareas t ON t.IdTarea = i.IdTarea
        INNER JOIN Usuarios ur ON ur.IdUsuario = i.IdReportadoPor
        LEFT JOIN Usuarios ures ON ures.IdUsuario = i.IdResponsable
        LEFT JOIN ParametrosAlerta pa ON pa.IdProyecto = s.IdProyecto
        LEFT JOIN ParametrosAlerta pag ON pag.IdProyecto IS NULL";

    public static void MapImpedimentosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/impedimentos").WithTags("HU-09 Impedimentos");

        // GET /api/impedimentos?idProyecto=&estado=&severidad=&idResponsable= (PO ve, SM gestiona)
        group.MapGet("/", async (int idProyecto, string? estado, string? severidad, int? idResponsable, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            if (idProyecto <= 0)
            {
                return Results.BadRequest(new ApiErrorResponse("Debe indicar el proyecto para listar sus impedimentos."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var sql = SqlImpedimentoBase + " WHERE s.IdProyecto = @IdProyecto";
            var parametros = new DynamicParameters();
            parametros.Add("IdProyecto", idProyecto);

            if (!string.IsNullOrWhiteSpace(estado))
            {
                if (!EstadosValidos.Contains(estado.Trim()))
                {
                    return Results.BadRequest(new ApiErrorResponse("El filtro de estado debe ser 'Abierto', 'En atención', 'Resuelto' o 'Cancelado'."));
                }

                sql += " AND i.Estado = @Estado";
                parametros.Add("Estado", estado.Trim());
            }

            if (!string.IsNullOrWhiteSpace(severidad))
            {
                if (!SeveridadesValidas.Contains(severidad.Trim()))
                {
                    return Results.BadRequest(new ApiErrorResponse("El filtro de severidad debe ser 'Crítica', 'Alta', 'Media' o 'Baja'."));
                }

                sql += " AND i.Severidad = @Severidad";
                parametros.Add("Severidad", severidad.Trim());
            }

            if (idResponsable.HasValue && idResponsable > 0)
            {
                sql += " AND i.IdResponsable = @IdResponsable";
                parametros.Add("IdResponsable", idResponsable.Value);
            }

            sql += @"
                ORDER BY
                    CASE WHEN i.Estado IN ('Resuelto', 'Cancelado') THEN 1 ELSE 0 END,
                    CASE i.Severidad
                        WHEN 'Crítica' THEN 1
                        WHEN 'Alta' THEN 2
                        WHEN 'Media' THEN 3
                        ELSE 4
                    END,
                    i.FechaReporte ASC;";

            var impedimentos = await conexion.QueryAsync<ImpedimentoDto>(sql, parametros);

            var indicadores = await conexion.QueryFirstOrDefaultAsync<ImpedimentosIndicadoresDto>(@"
                SELECT
                    SUM(CASE WHEN i.Estado = 'Abierto' THEN 1 ELSE 0 END) AS Abiertos,
                    SUM(CASE WHEN i.Estado = 'En atención' THEN 1 ELSE 0 END) AS EnAtencion,
                    SUM(CASE WHEN i.Estado = 'Resuelto' THEN 1 ELSE 0 END) AS Resueltos,
                    SUM(CASE WHEN i.Estado = 'Cancelado' THEN 1 ELSE 0 END) AS Cancelados,
                    (SELECT AVG(DATEDIFF(i2.FechaResolucion, i2.FechaReporte))
                     FROM Impedimentos i2 INNER JOIN Sprints s2 ON s2.IdSprint = i2.IdSprint
                     WHERE s2.IdProyecto = @IdProyecto AND i2.Estado = 'Resuelto') AS DiasPromedioResolucion
                FROM Impedimentos i
                INNER JOIN Sprints s ON s.IdSprint = i.IdSprint
                WHERE s.IdProyecto = @IdProyecto;",
                new { IdProyecto = idProyecto }) ?? new ImpedimentosIndicadoresDto();

            return Results.Ok(new ImpedimentosListadoDto { Impedimentos = impedimentos.ToList(), Indicadores = indicadores });
        })
        .RequireRoles(RolesLectura);

        // GET /api/impedimentos/por-tarea/{idTarea:int} (Fase 7: para "Mis Tareas" del Desarrollador,
        // ve el estado -Abierto/En atención/Resuelto- y el comentario de resolución de SUS tareas)
        group.MapGet("/por-tarea/{idTarea:int}", async (int idTarea, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            var tarea = await conexion.QueryFirstOrDefaultAsync<(int IdProyecto, int? IdResponsable)>(
                @"select s.IdProyecto, t.IdResponsable
                  from Tareas t
                  join SprintHistorias sh on sh.IdSprintHistoria = t.IdSprintHistoria
                  join Sprints s on s.IdSprint = sh.IdSprint
                  where t.IdTarea = @IdTarea;",
                new { IdTarea = idTarea });

            if (tarea.IdProyecto == 0)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la tarea con ID {idTarea}."));
            }

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, tarea.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (RequireRolesFilter.ObtenerRolUsuarioActual(httpContext) == RolNombres.Desarrollador && tarea.IdResponsable != idActor)
            {
                return Results.Json(new ApiErrorResponse("Solo puedes ver los impedimentos de tus propias tareas."), statusCode: StatusCodes.Status403Forbidden);
            }

            var impedimentos = await conexion.QueryAsync<ImpedimentoDto>(
                SqlImpedimentoBase + " WHERE i.IdTarea = @IdTarea ORDER BY i.FechaReporte DESC;",
                new { IdTarea = idTarea });

            return Results.Ok(impedimentos.ToList());
        })
        .RequireRoles(RolesRegistrar);

        // GET /api/impedimentos/{id:int} (detalle con historial de SeguimientoImpedimentos)
        group.MapGet("/{id:int}", async (int id, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            var impedimento = await ObtenerImpedimentoPorIdAsync(conexion, id);
            if (impedimento is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el impedimento con ID {id}."));
            }

            var idActorDetalle = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, idActorDetalle))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            // Entrega final: el Desarrollador solo puede ver el detalle si lo reportó o es su responsable.
            if (RequireRolesFilter.ObtenerRolUsuarioActual(httpContext) == RolNombres.Desarrollador
                && impedimento.IdReportadoPor != idActorDetalle && impedimento.IdResponsable != idActorDetalle)
            {
                return Results.Json(new ApiErrorResponse("Solo puedes ver los impedimentos que reportaste o que tienes asignados."), statusCode: StatusCodes.Status403Forbidden);
            }

            var seguimiento = (await conexion.QueryAsync<SeguimientoImpedimentoDto>(@"
                SELECT
                    si.IdSeguimiento, si.IdImpedimento, si.IdUsuario,
                    CONCAT(u.Nombre, ' ', u.Apellidos) AS UsuarioNombre,
                    si.Comentario, si.Evidencia, si.EstadoNuevo, si.Fecha
                FROM SeguimientoImpedimentos si
                INNER JOIN Usuarios u ON u.IdUsuario = si.IdUsuario
                WHERE si.IdImpedimento = @IdImpedimento
                ORDER BY si.Fecha DESC, si.IdSeguimiento DESC;",
                new { IdImpedimento = id })).ToList();

            return Results.Ok(new ImpedimentoDetalleDto { Impedimento = impedimento, Seguimiento = seguimiento });
        })
        .RequireRoles(RolesRegistrar);

        // GET /api/impedimentos/asignados-a-mi?idProyecto= (Entrega final, HU-09 punto 3: el
        // responsable de atención, sea cual sea su rol, ve en su Dashboard lo que tiene asignado)
        group.MapGet("/asignados-a-mi", async (int idProyecto, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);

            if (idProyecto <= 0 || !await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var impedimentos = await conexion.QueryAsync<ImpedimentoDto>(
                SqlImpedimentoBase + @"
                WHERE s.IdProyecto = @IdProyecto AND i.IdResponsable = @IdActor AND i.Estado IN ('Abierto', 'En atención')
                ORDER BY i.FechaReporte ASC;",
                new { IdProyecto = idProyecto, IdActor = idActor });

            return Results.Ok(impedimentos.ToList());
        })
        .RequireRoles(RolesRegistrar);

        // GET /api/impedimentos/mios?idProyecto= (Entrega final, HU-09 punto 5: vista cliente del
        // Desarrollador, lo que reportó y lo que tiene asignado, en cualquier estado)
        group.MapGet("/mios", async (int idProyecto, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);

            if (idProyecto <= 0 || !await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var impedimentos = await conexion.QueryAsync<ImpedimentoDto>(
                SqlImpedimentoBase + @"
                WHERE s.IdProyecto = @IdProyecto AND (i.IdReportadoPor = @IdActor OR i.IdResponsable = @IdActor)
                ORDER BY CASE WHEN i.Estado IN ('Resuelto', 'Cancelado') THEN 1 ELSE 0 END, i.FechaReporte DESC;",
                new { IdProyecto = idProyecto, IdActor = idActor });

            return Results.Ok(impedimentos.ToList());
        })
        .RequireRoles(RolesRegistrar);

        // POST /api/impedimentos (cualquier miembro del proyecto: PO, SM o Desarrollador)
        group.MapPost("/", async (
            CrearImpedimentoRequest req,
            HttpContext httpContext,
            ConexionDbApi db,
            AuditoriaService auditoria) =>
        {
            var errorBase = ValidarMetadatos(req.Titulo, req.Descripcion, req.Severidad);
            if (errorBase is not null)
            {
                return Results.BadRequest(new ApiErrorResponse(errorBase));
            }

            if ((req.IdHistoria is null || req.IdHistoria <= 0) && (req.IdTarea is null || req.IdTarea <= 0))
            {
                return Results.BadRequest(new ApiErrorResponse("Debe vincular el impedimento a una tarea o a una historia del Sprint activo."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, req.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var sprintActivo = await conexion.QueryFirstOrDefaultAsync<(int IdSprint, string Nombre)>(
                "SELECT IdSprint, Nombre FROM Sprints WHERE IdProyecto = @IdProyecto AND Estado = 'Activo' LIMIT 1;",
                new { req.IdProyecto });

            if (sprintActivo.IdSprint == 0)
            {
                return Results.BadRequest(new ApiErrorResponse("No hay un Sprint activo en este proyecto; no se puede registrar el impedimento."));
            }

            int? idHistoriaFinal = (req.IdHistoria.HasValue && req.IdHistoria > 0) ? req.IdHistoria : null;
            int? idTareaFinal = null;

            if (req.IdTarea.HasValue && req.IdTarea > 0)
            {
                // La tarea debe pertenecer a una historia comprometida en el Sprint activo; de ahí
                // se deriva también IdHistoria, para que el impedimento quede vinculado a ambos.
                var tareaInfo = await conexion.QueryFirstOrDefaultAsync<(int IdHistoria, int IdSprint)>(@"
                    SELECT sh.IdHistoria, sh.IdSprint
                    FROM Tareas t
                    INNER JOIN SprintHistorias sh ON sh.IdSprintHistoria = t.IdSprintHistoria
                    WHERE t.IdTarea = @IdTarea;",
                    new { req.IdTarea });

                if (tareaInfo.IdSprint != sprintActivo.IdSprint)
                {
                    return Results.BadRequest(new ApiErrorResponse("La tarea indicada no pertenece al Sprint activo de este proyecto."));
                }

                idTareaFinal = req.IdTarea;
                idHistoriaFinal = tareaInfo.IdHistoria;
            }
            else if (idHistoriaFinal.HasValue)
            {
                var perteneceAlSprintActivo = await conexion.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM SprintHistorias WHERE IdHistoria = @IdHistoria AND IdSprint = @IdSprint;",
                    new { IdHistoria = idHistoriaFinal, IdSprint = sprintActivo.IdSprint });

                if (perteneceAlSprintActivo == 0)
                {
                    return Results.BadRequest(new ApiErrorResponse("La historia indicada no está comprometida en el Sprint activo de este proyecto."));
                }
            }

            const string insertSql = @"
                INSERT INTO Impedimentos (IdSprint, IdHistoria, IdTarea, Titulo, Descripcion, Severidad, Estado, IdReportadoPor)
                VALUES (@IdSprint, @IdHistoria, @IdTarea, @Titulo, @Descripcion, @Severidad, 'Abierto', @IdReportadoPor);
                SELECT LAST_INSERT_ID();";

            var nuevoId = await conexion.ExecuteScalarAsync<int>(insertSql, new
            {
                sprintActivo.IdSprint,
                IdHistoria = idHistoriaFinal,
                IdTarea = idTareaFinal,
                Titulo = req.Titulo.Trim(),
                Descripcion = req.Descripcion.Trim(),
                Severidad = req.Severidad.Trim(),
                IdReportadoPor = idActor
            });

            await RegistrarSeguimientoAsync(conexion, nuevoId, idActor, "Impedimento reportado.", "Abierto");

            await auditoria.RegistrarAsync(conexion, idActor, "Reportar", "Impedimentos", nuevoId,
                $"Impedimento '{req.Titulo.Trim()}' ({req.Severidad.Trim()}) reportado en el Sprint '{sprintActivo.Nombre}'.");

            return Results.Created($"/api/impedimentos/{nuevoId}", new ApiMessageResponse("Impedimento reportado correctamente.", nuevoId));
        })
        .RequireRoles(RolesRegistrar);

        // PATCH /api/impedimentos/{id:int}/severidad (Requiere rol: Scrum Master)
        group.MapPatch("/{id:int}/severidad", async (
            int id,
            CambiarSeveridadImpedimentoRequest req,
            HttpContext httpContext,
            ConexionDbApi db,
            AuditoriaService auditoria) =>
        {
            if (string.IsNullOrWhiteSpace(req.Severidad) || !SeveridadesValidas.Contains(req.Severidad.Trim()))
            {
                return Results.BadRequest(new ApiErrorResponse("La severidad debe ser 'Crítica', 'Alta', 'Media' o 'Baja'."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var impedimento = await ObtenerImpedimentoPorIdAsync(conexion, id);
            if (impedimento is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el impedimento con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (impedimento.Estado is "Resuelto" or "Cancelado")
            {
                return Results.BadRequest(new ApiErrorResponse($"No se puede cambiar la severidad de un impedimento ya {impedimento.Estado}."));
            }

            var severidadNueva = req.Severidad.Trim();
            await conexion.ExecuteAsync(
                "UPDATE Impedimentos SET Severidad = @Severidad WHERE IdImpedimento = @IdImpedimento;",
                new { Severidad = severidadNueva, IdImpedimento = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            await RegistrarSeguimientoAsync(conexion, id, idActor,
                $"Cambió la severidad de '{impedimento.Severidad}' a '{severidadNueva}'.", null);

            await auditoria.RegistrarAsync(conexion, idActor, "Cambiar Severidad", "Impedimentos", id,
                $"Impedimento #{id}: severidad {impedimento.Severidad} -> {severidadNueva}.");

            return Results.Ok(new ApiMessageResponse("Severidad actualizada correctamente.", id));
        })
        .RequireRoles(RolesGestion);

        // PATCH /api/impedimentos/{id:int}/responsable (Requiere rol: Scrum Master)
        group.MapPatch("/{id:int}/responsable", async (
            int id,
            AsignarResponsableImpedimentoRequest req,
            HttpContext httpContext,
            ConexionDbApi db,
            AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var impedimento = await ObtenerImpedimentoPorIdAsync(conexion, id);
            if (impedimento is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el impedimento con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (impedimento.Estado is "Resuelto" or "Cancelado")
            {
                return Results.BadRequest(new ApiErrorResponse($"No se puede reasignar el responsable de un impedimento ya {impedimento.Estado}."));
            }

            var responsable = await conexion.QueryFirstOrDefaultAsync<(int IdUsuario, string Nombre, string Apellidos)>(
                "SELECT IdUsuario, Nombre, Apellidos FROM Usuarios WHERE IdUsuario = @IdUsuario AND Activo = 1;",
                new { IdUsuario = req.IdResponsable });

            if (responsable.IdUsuario == 0)
            {
                return Results.BadRequest(new ApiErrorResponse("El responsable seleccionado no existe o se encuentra inactivo."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, req.IdResponsable))
            {
                return Results.BadRequest(new ApiErrorResponse("El responsable debe ser miembro del proyecto del impedimento."));
            }

            var estadoNuevo = string.Equals(impedimento.Estado, "Abierto", StringComparison.OrdinalIgnoreCase) ? "En atención" : null;

            await conexion.ExecuteAsync(@"
                UPDATE Impedimentos
                SET IdResponsable = @IdResponsable, Estado = @Estado
                WHERE IdImpedimento = @IdImpedimento;",
                new { req.IdResponsable, Estado = estadoNuevo ?? impedimento.Estado, IdImpedimento = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            var nombreResponsable = $"{responsable.Nombre} {responsable.Apellidos}".Trim();
            await RegistrarSeguimientoAsync(conexion, id, idActor,
                $"Asignó a {nombreResponsable} como responsable de resolverlo.", estadoNuevo);

            await auditoria.RegistrarAsync(conexion, idActor, "Asignar Responsable", "Impedimentos", id,
                $"Impedimento #{id}: responsable asignado a {nombreResponsable}.");

            return Results.Ok(new ApiMessageResponse("Responsable asignado correctamente.", id));
        })
        .RequireRoles(RolesGestion);

        // PATCH /api/impedimentos/{id:int}/llevar-a-reunion (Requiere rol: Scrum Master)
        group.MapPatch("/{id:int}/llevar-a-reunion", async (
            int id,
            MarcarLlevarAReunionImpedimentoRequest req,
            HttpContext httpContext,
            ConexionDbApi db,
            AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var impedimento = await ObtenerImpedimentoPorIdAsync(conexion, id);
            if (impedimento is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el impedimento con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (impedimento.Estado is "Resuelto" or "Cancelado")
            {
                return Results.BadRequest(new ApiErrorResponse($"No tiene sentido llevar a reunión un impedimento ya {impedimento.Estado}."));
            }

            await conexion.ExecuteAsync(
                "UPDATE Impedimentos SET LlevarAReunion = @LlevarAReunion WHERE IdImpedimento = @IdImpedimento;",
                new { req.LlevarAReunion, IdImpedimento = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            await RegistrarSeguimientoAsync(conexion, id, idActor,
                req.LlevarAReunion ? "Marcó el impedimento para tratarlo en la próxima reunión." : "Quitó la marca de llevar a reunión.",
                null);

            await auditoria.RegistrarAsync(conexion, idActor, "Llevar a Reunión", "Impedimentos", id,
                $"Impedimento #{id}: LlevarAReunion = {req.LlevarAReunion}.");

            return Results.Ok(new ApiMessageResponse(
                req.LlevarAReunion ? "Impedimento marcado para la próxima reunión." : "Se quitó la marca de llevar a reunión.", id));
        })
        .RequireRoles(RolesGestion);

        // POST /api/impedimentos/{id:int}/resolver (Requiere rol: Scrum Master)
        group.MapPost("/{id:int}/resolver", async (
            int id,
            ResolverImpedimentoRequest req,
            HttpContext httpContext,
            ConexionDbApi db,
            AuditoriaService auditoria) =>
        {
            if (string.IsNullOrWhiteSpace(req.CausaRaiz) || req.CausaRaiz.Trim().Length > 300)
            {
                return Results.BadRequest(new ApiErrorResponse("La causa raíz es obligatoria y no debe superar los 300 caracteres."));
            }

            if (string.IsNullOrWhiteSpace(req.Solucion) || req.Solucion.Trim().Length > 500)
            {
                return Results.BadRequest(new ApiErrorResponse("La solución es obligatoria y no debe superar los 500 caracteres."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var impedimento = await ObtenerImpedimentoPorIdAsync(conexion, id);
            if (impedimento is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el impedimento con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (impedimento.Estado is "Resuelto" or "Cancelado")
            {
                return Results.Conflict(new ApiErrorResponse($"Este impedimento ya está {impedimento.Estado}."));
            }

            if (impedimento.IdResponsable is null)
            {
                return Results.BadRequest(new ApiErrorResponse("Debes asignar un responsable antes de resolver el impedimento."));
            }

            var causaRaiz = req.CausaRaiz.Trim();
            var solucion = req.Solucion.Trim();

            await conexion.ExecuteAsync(@"
                UPDATE Impedimentos
                SET Estado = 'Resuelto', CausaRaiz = @CausaRaiz, Solucion = @Solucion, FechaResolucion = NOW()
                WHERE IdImpedimento = @IdImpedimento;",
                new { CausaRaiz = causaRaiz, Solucion = solucion, IdImpedimento = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            var comentarioLimpio = string.IsNullOrWhiteSpace(req.Comentario) ? null : req.Comentario.Trim();
            await RegistrarSeguimientoAsync(conexion, id, idActor,
                comentarioLimpio ?? $"Impedimento resuelto. Causa raíz: {causaRaiz}. Solución: {solucion}.",
                "Resuelto");

            await auditoria.RegistrarAsync(conexion, idActor, "Resolver", "Impedimentos", id,
                $"Impedimento '{impedimento.Titulo}' resuelto. Causa raíz: {causaRaiz}.");

            return Results.Ok(new ApiMessageResponse("Impedimento resuelto correctamente.", id));
        })
        .RequireRoles(RolesGestion);

        // POST /api/impedimentos/{id:int}/reabrir (Requiere rol: Scrum Master; motivo obligatorio)
        group.MapPost("/{id:int}/reabrir", async (
            int id,
            ReabrirImpedimentoRequest req,
            HttpContext httpContext,
            ConexionDbApi db,
            AuditoriaService auditoria) =>
        {
            if (string.IsNullOrWhiteSpace(req.Motivo) || req.Motivo.Trim().Length > 500)
            {
                return Results.BadRequest(new ApiErrorResponse("El motivo para reabrir es obligatorio y no debe superar los 500 caracteres."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var impedimento = await ObtenerImpedimentoPorIdAsync(conexion, id);
            if (impedimento is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el impedimento con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (impedimento.Estado is not ("Resuelto" or "Cancelado"))
            {
                return Results.BadRequest(new ApiErrorResponse("Solo se puede reabrir un impedimento Resuelto o Cancelado."));
            }

            var motivo = req.Motivo.Trim();

            await conexion.ExecuteAsync(@"
                UPDATE Impedimentos
                SET Estado = 'Abierto', CausaRaiz = NULL, Solucion = NULL, FechaResolucion = NULL
                WHERE IdImpedimento = @IdImpedimento;",
                new { IdImpedimento = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            await RegistrarSeguimientoAsync(conexion, id, idActor, $"Reabierto. Motivo: {motivo}", "Abierto", null);

            await auditoria.RegistrarAsync(conexion, idActor, "Reabrir", "Impedimentos", id,
                $"Impedimento #{id}: reabierto desde {impedimento.Estado}. Motivo: {motivo}.");

            return Results.Ok(new ApiMessageResponse("Impedimento reabierto correctamente.", id));
        })
        .RequireRoles(RolesGestion);

        // POST /api/impedimentos/{id:int}/cancelar (Requiere rol: Scrum Master; motivo obligatorio)
        group.MapPost("/{id:int}/cancelar", async (
            int id,
            CancelarImpedimentoRequest req,
            HttpContext httpContext,
            ConexionDbApi db,
            AuditoriaService auditoria) =>
        {
            if (string.IsNullOrWhiteSpace(req.Motivo) || req.Motivo.Trim().Length > 500)
            {
                return Results.BadRequest(new ApiErrorResponse("El motivo para cancelar es obligatorio y no debe superar los 500 caracteres."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var impedimento = await ObtenerImpedimentoPorIdAsync(conexion, id);
            if (impedimento is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el impedimento con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (impedimento.Estado is "Resuelto" or "Cancelado")
            {
                return Results.BadRequest(new ApiErrorResponse($"Este impedimento ya está {impedimento.Estado}."));
            }

            var motivo = req.Motivo.Trim();

            await conexion.ExecuteAsync(
                "UPDATE Impedimentos SET Estado = 'Cancelado' WHERE IdImpedimento = @IdImpedimento;",
                new { IdImpedimento = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            await RegistrarSeguimientoAsync(conexion, id, idActor, $"Cancelado. Motivo: {motivo}", "Cancelado", null);

            await auditoria.RegistrarAsync(conexion, idActor, "Cancelar", "Impedimentos", id,
                $"Impedimento #{id}: cancelado. Motivo: {motivo}.");

            return Results.Ok(new ApiMessageResponse("Impedimento cancelado correctamente.", id));
        })
        .RequireRoles(RolesGestion);

        // POST /api/impedimentos/{id:int}/comentarios (Entrega final, HU-09 punto 2: no es por rol,
        // solo puede comentar quien lo reportó, su responsable de atención, o el Scrum Master)
        group.MapPost("/{id:int}/comentarios", async (
            int id,
            ComentarImpedimentoRequest req,
            HttpContext httpContext,
            ConexionDbApi db,
            AuditoriaService auditoria) =>
        {
            if (string.IsNullOrWhiteSpace(req.Comentario) || req.Comentario.Trim().Length > 500)
            {
                return Results.BadRequest(new ApiErrorResponse("El comentario es obligatorio y no debe superar los 500 caracteres."));
            }

            if (req.Evidencia is not null && req.Evidencia.Trim().Length > 300)
            {
                return Results.BadRequest(new ApiErrorResponse("La evidencia no debe superar los 300 caracteres."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var impedimento = await ObtenerImpedimentoPorIdAsync(conexion, id);
            if (impedimento is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el impedimento con ID {id}."));
            }

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, impedimento.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var esScrumMaster = RequireRolesFilter.ObtenerRolUsuarioActual(httpContext) == RolNombres.ScrumMaster;
            if (!esScrumMaster && impedimento.IdReportadoPor != idActor && impedimento.IdResponsable != idActor)
            {
                return Results.Json(
                    new ApiErrorResponse("Solo quien reportó el impedimento, su responsable de atención o el Scrum Master pueden comentar."),
                    statusCode: StatusCodes.Status403Forbidden);
            }

            var comentario = req.Comentario.Trim();
            var evidencia = string.IsNullOrWhiteSpace(req.Evidencia) ? null : req.Evidencia.Trim();

            await RegistrarSeguimientoAsync(conexion, id, idActor, comentario, null, evidencia);

            await auditoria.RegistrarAsync(conexion, idActor, "Comentar", "Impedimentos", id,
                $"Impedimento #{id}: nuevo comentario de seguimiento.");

            return Results.Ok(new ApiMessageResponse("Comentario agregado correctamente.", id));
        })
        .RequireRoles(RolesComentar);
    }

    private static async Task RegistrarSeguimientoAsync(MySqlConnection conexion, int idImpedimento, int idUsuario, string comentario, string? estadoNuevo, string? evidencia = null)
    {
        await conexion.ExecuteAsync(@"
            INSERT INTO SeguimientoImpedimentos (IdImpedimento, IdUsuario, Comentario, Evidencia, EstadoNuevo, Fecha)
            VALUES (@IdImpedimento, @IdUsuario, @Comentario, @Evidencia, @EstadoNuevo, NOW());",
            new { IdImpedimento = idImpedimento, IdUsuario = idUsuario, Comentario = comentario, Evidencia = evidencia, EstadoNuevo = estadoNuevo });
    }

    private static async Task<ImpedimentoDto?> ObtenerImpedimentoPorIdAsync(MySqlConnection conexion, int id) =>
        await conexion.QueryFirstOrDefaultAsync<ImpedimentoDto>(
            SqlImpedimentoBase + " WHERE i.IdImpedimento = @IdImpedimento;",
            new { IdImpedimento = id });

    private static string? ValidarMetadatos(string? titulo, string? descripcion, string? severidad)
    {
        if (string.IsNullOrWhiteSpace(titulo) || titulo.Trim().Length > 150)
        {
            return "El título del impedimento es obligatorio y no debe superar los 150 caracteres.";
        }

        if (string.IsNullOrWhiteSpace(descripcion) || descripcion.Trim().Length > 500)
        {
            return "La descripción del impedimento es obligatoria y no debe superar los 500 caracteres.";
        }

        if (string.IsNullOrWhiteSpace(severidad) || !SeveridadesValidas.Contains(severidad.Trim()))
        {
            return "La severidad debe ser 'Crítica', 'Alta', 'Media' o 'Baja'.";
        }

        return null;
    }
}
