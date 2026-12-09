using Dapper;
using Gestor_proyectos_scrum.Api.Data;
using Gestor_proyectos_scrum.Api.Models;
using Gestor_proyectos_scrum.Api.Services;
using MySqlConnector;

namespace Gestor_proyectos_scrum.Api.Endpoints;

/// <summary>Fase 5a: Reuniones (Refinamiento, Planificación, Revisión, Retrospectiva, Diaria) y,
/// dentro de una reunión de Refinamiento, la aprobación/rechazo formal de los criterios de
/// aceptación Pendientes de las historias del proyecto. El Product Owner y el Scrum Master
/// crean/editan/cancelan reuniones y registran asistencia; el Desarrollador solo las ve. Solo
/// el Product Owner aprueba o rechaza criterios.</summary>
public static class ReunionesEndpoints
{
    private static readonly string[] TiposValidos = ["Refinamiento", "Planificación", "Revisión", "Retrospectiva", "Diaria"];
    private static readonly string[] RolesVer = { RolNombres.ProductOwner, RolNombres.ScrumMaster, RolNombres.Desarrollador };
    private static readonly string[] RolesGestion = { RolNombres.ProductOwner, RolNombres.ScrumMaster };
    private static readonly string[] RolesAprobarCriterios = { RolNombres.ProductOwner };

    private const string SqlReunionBase = @"
        SELECT r.IdReunion, r.IdProyecto, p.Codigo AS ProyectoCodigo, r.IdSprint, s.Nombre AS SprintNombre,
               r.Tipo, r.Fecha, r.HoraInicio, r.HoraFin, r.Estado, r.Notas,
               (SELECT COUNT(*) FROM ReunionParticipantes rp WHERE rp.IdReunion = r.IdReunion) AS CantidadParticipantes
        FROM Reuniones r
        INNER JOIN Proyectos p ON p.IdProyecto = r.IdProyecto
        LEFT JOIN Sprints s ON s.IdSprint = r.IdSprint";

    public static void MapReunionesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reuniones").WithTags("Fase 5a Reuniones");

        // GET /api/reuniones?idProyecto=&estado=&tipo=
        group.MapGet("/", async (int idProyecto, string? estado, string? tipo, HttpContext ctx, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            if (idProyecto <= 0)
            {
                return Results.BadRequest(new ApiErrorResponse("Debe indicar el proyecto para listar sus reuniones."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var sql = SqlReunionBase + " WHERE r.IdProyecto = @IdProyecto";
            var parametros = new DynamicParameters();
            parametros.Add("IdProyecto", idProyecto);

            if (!string.IsNullOrWhiteSpace(estado))
            {
                sql += " AND r.Estado = @Estado";
                parametros.Add("Estado", estado.Trim());
            }

            if (!string.IsNullOrWhiteSpace(tipo))
            {
                sql += " AND r.Tipo = @Tipo";
                parametros.Add("Tipo", tipo.Trim());
            }

            sql += " ORDER BY r.Fecha DESC, r.HoraInicio DESC;";

            var reuniones = await conexion.QueryAsync<ReunionDto>(sql, parametros);
            return Results.Ok(reuniones.ToList());
        })
        .RequireRoles(RolesVer);

        // GET /api/reuniones/{id:int} (detalle: participantes + impedimentos "llevar a reunión" del proyecto)
        group.MapGet("/{id:int}", async (int id, HttpContext ctx, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            var reunion = await ObtenerReunionPorIdAsync(conexion, id);
            if (reunion is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var participantes = (await conexion.QueryAsync<ParticipanteReunionDto>(@"
                SELECT rp.IdUsuario, CONCAT(u.Nombre, ' ', u.Apellidos) AS NombreCompleto,
                       pm.RolProyecto, rp.Asistio
                FROM ReunionParticipantes rp
                INNER JOIN Usuarios u ON u.IdUsuario = rp.IdUsuario
                LEFT JOIN ProyectoMiembros pm ON pm.IdProyecto = @IdProyecto AND pm.IdUsuario = rp.IdUsuario
                WHERE rp.IdReunion = @IdReunion
                ORDER BY NombreCompleto;",
                new { IdReunion = id, reunion.IdProyecto })).ToList();

            var impedimentos = (await conexion.QueryAsync<ReunionImpedimentoResumenDto>(@"
                SELECT i.IdImpedimento, i.Titulo, i.Severidad, i.Estado
                FROM Impedimentos i
                INNER JOIN Sprints s ON s.IdSprint = i.IdSprint
                WHERE s.IdProyecto = @IdProyecto AND i.LlevarAReunion = 1 AND i.Estado <> 'Resuelto'
                ORDER BY i.FechaReporte;",
                new { reunion.IdProyecto })).ToList();

            var detalle = new ReunionDetalleDto { Reunion = reunion, Participantes = participantes, ImpedimentosLlevarAReunion = impedimentos };

            if (reunion.Tipo == "Diaria")
            {
                detalle.EvidenciaDiaria = (await conexion.QueryAsync<EvidenciaDiariaDto>(@"
                    SELECT ed.IdEvidencia, ed.IdUsuario, CONCAT(u.Nombre, ' ', u.Apellidos) AS NombreCompleto,
                           ed.QueHizoAyer, ed.QueHaraHoy, ed.Bloqueo, ed.IdImpedimento, ed.Fecha
                    FROM EvidenciaDiaria ed
                    INNER JOIN Usuarios u ON u.IdUsuario = ed.IdUsuario
                    WHERE ed.IdReunion = @Id
                    ORDER BY NombreCompleto;",
                    new { Id = id })).ToList();
            }

            if (reunion.Tipo == "Revisión" && reunion.IdSprint is not null)
            {
                detalle.HistoriasRevision = (await conexion.QueryAsync<HistoriaRevisionDto>(@"
                    SELECT h.IdHistoria, h.Codigo, h.Quiero, ap.Resultado, ap.Comentario, ap.Fecha
                    FROM SprintHistorias sh
                    INNER JOIN HistoriasUsuario h ON h.IdHistoria = sh.IdHistoria
                    LEFT JOIN Aprobaciones ap ON ap.IdHistoria = h.IdHistoria AND ap.IdReunion = @Id
                        AND ap.IdCriterio IS NULL AND ap.IdTarea IS NULL
                        AND ap.Fecha = (
                            SELECT MAX(ap2.Fecha) FROM Aprobaciones ap2
                            WHERE ap2.IdHistoria = h.IdHistoria AND ap2.IdReunion = @Id AND ap2.IdCriterio IS NULL AND ap2.IdTarea IS NULL)
                    WHERE sh.IdSprint = @IdSprint
                    ORDER BY h.OrdenPrioridad;",
                    new { reunion.IdSprint, Id = id })).ToList();
            }

            detalle.Acuerdos = (await conexion.QueryAsync<AcuerdoReunionDto>(@"
                SELECT a.IdAcuerdo, a.Descripcion, a.IdResponsable, CONCAT(u.Nombre, ' ', u.Apellidos) AS ResponsableNombre,
                       a.FechaLimite, a.Cumplido, a.FechaCumplimiento
                FROM AcuerdosReunion a
                INNER JOIN Usuarios u ON u.IdUsuario = a.IdResponsable
                WHERE a.IdReunion = @Id
                ORDER BY a.Cumplido, a.FechaLimite;",
                new { Id = id })).ToList();

            return Results.Ok(detalle);
        })
        .RequireRoles(RolesVer);

        // POST /api/reuniones (PO o SM; con FechaFin/DiasSemana crea una reunión por cada día marcado)
        group.MapPost("/", async (GuardarReunionRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            var error = await ValidarReunionAsync(null, req, ctx, db);
            if (error is not null)
            {
                return error;
            }

            var hoy = DateTime.Today;
            if (req.Fecha!.Value.Date < hoy)
            {
                return Results.BadRequest(new ApiErrorResponse("No se puede programar una reunión en una fecha anterior a hoy."));
            }

            if (req.Fecha.Value.Date == hoy && req.HoraInicio!.Value <= DateTime.Now.TimeOfDay)
            {
                return Results.BadRequest(new ApiErrorResponse("No se puede programar una reunión hoy con una hora que ya pasó."));
            }

            if (req.FechaFin is not null && req.FechaFin.Value.Date < req.Fecha.Value.Date)
            {
                return Results.BadRequest(new ApiErrorResponse("La fecha de fin debe ser igual o posterior a la fecha de inicio."));
            }

            var diasSeleccionados = req.DiasSemana
                .Select(MapearDiaSemana)
                .Where(d => d is not null)
                .Select(d => d!.Value)
                .ToHashSet();

            List<DateTime> fechas;
            if (diasSeleccionados.Count == 0)
            {
                fechas = new List<DateTime> { req.Fecha.Value.Date };
            }
            else
            {
                var fin = (req.FechaFin ?? req.Fecha.Value).Date;
                fechas = new List<DateTime>();
                for (var d = req.Fecha.Value.Date; d <= fin; d = d.AddDays(1))
                {
                    if (diasSeleccionados.Contains(d.DayOfWeek))
                    {
                        fechas.Add(d);
                    }
                }

                if (fechas.Count == 0)
                {
                    return Results.BadRequest(new ApiErrorResponse("Con los días marcados no resulta ninguna reunión entre la fecha de inicio y la de fin."));
                }
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            using var transaccion = await conexion.BeginTransactionAsync();
            try
            {
                var ids = new List<int>();
                foreach (var fecha in fechas)
                {
                    var idReunion = await conexion.ExecuteScalarAsync<int>(@"
                        INSERT INTO Reuniones (IdProyecto, IdSprint, Tipo, Fecha, HoraInicio, HoraFin, Estado, Notas)
                        VALUES (@IdProyecto, @IdSprint, @Tipo, @Fecha, @HoraInicio, @HoraFin, 'Programada', @Notas);
                        SELECT LAST_INSERT_ID();",
                        new
                        {
                            req.IdProyecto, req.IdSprint, Tipo = req.Tipo.Trim(), Fecha = fecha,
                            HoraInicio = req.HoraInicio!.Value, HoraFin = req.HoraFin!.Value,
                            Notas = string.IsNullOrWhiteSpace(req.Notas) ? null : req.Notas.Trim()
                        },
                        transaccion);

                    await InsertarParticipantesAsync(conexion, idReunion, req.ParticipantesIds, transaccion);
                    ids.Add(idReunion);
                }

                var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
                var mensaje = ids.Count == 1
                    ? "Reunión programada correctamente."
                    : $"{ids.Count} reuniones de {req.Tipo.Trim()} programadas correctamente.";
                await auditoria.RegistrarAsync(conexion, idActor, "Crear", "Reuniones", ids[0],
                    ids.Count == 1
                        ? $"Reunión de {req.Tipo.Trim()} programada para el {fechas[0]:dd/MM/yyyy}."
                        : $"{ids.Count} reuniones de {req.Tipo.Trim()} programadas entre el {fechas[0]:dd/MM/yyyy} y el {fechas[^1]:dd/MM/yyyy}.",
                    transaccion);

                await transaccion.CommitAsync();
                return Results.Created($"/api/reuniones/{ids[0]}", new ApiMessageResponse(mensaje, ids[0]));
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        })
        .RequireRoles(RolesGestion);

        // PUT /api/reuniones/{id:int} (PO o SM; solo si está Programada)
        group.MapPut("/{id:int}", async (int id, GuardarReunionRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            var error = await ValidarReunionAsync(id, req, ctx, db);
            if (error is not null)
            {
                return error;
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            using var transaccion = await conexion.BeginTransactionAsync();
            try
            {
                await conexion.ExecuteAsync(@"
                    UPDATE Reuniones
                    SET IdSprint = @IdSprint, Tipo = @Tipo, Fecha = @Fecha, HoraInicio = @HoraInicio,
                        HoraFin = @HoraFin, Notas = @Notas
                    WHERE IdReunion = @Id;",
                    new
                    {
                        req.IdSprint, Tipo = req.Tipo.Trim(), Fecha = req.Fecha!.Value.Date,
                        HoraInicio = req.HoraInicio!.Value, HoraFin = req.HoraFin!.Value,
                        Notas = string.IsNullOrWhiteSpace(req.Notas) ? null : req.Notas.Trim(), Id = id
                    },
                    transaccion);

                await conexion.ExecuteAsync("DELETE FROM ReunionParticipantes WHERE IdReunion = @Id;", new { Id = id }, transaccion);
                await InsertarParticipantesAsync(conexion, id, req.ParticipantesIds, transaccion);

                var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
                await auditoria.RegistrarAsync(conexion, idActor, "Editar", "Reuniones", id,
                    $"Reunión #{id} editada ({req.Tipo.Trim()}, {req.Fecha!.Value:dd/MM/yyyy}).", transaccion);

                await transaccion.CommitAsync();
                return Results.Ok(new ApiMessageResponse("Reunión actualizada correctamente.", id));
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        })
        .RequireRoles(RolesGestion);

        // POST /api/reuniones/{id:int}/cancelar (PO o SM; solo si está Programada)
        group.MapPost("/{id:int}/cancelar", async (int id, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var reunion = await ObtenerReunionPorIdAsync(conexion, id);
            if (reunion is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (reunion.Estado != "Programada")
            {
                return Results.BadRequest(new ApiErrorResponse("Solo se puede cancelar una reunión que esté Programada."));
            }

            await conexion.ExecuteAsync("UPDATE Reuniones SET Estado = 'Cancelada' WHERE IdReunion = @Id;", new { Id = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
            await auditoria.RegistrarAsync(conexion, idActor, "Cancelar", "Reuniones", id, $"Reunión #{id} cancelada.");

            return Results.Ok(new ApiMessageResponse("Reunión cancelada.", id));
        })
        .RequireRoles(RolesGestion);

        // POST /api/reuniones/{id:int}/realizar (PO o SM; solo si está Programada; registra asistencia y notas)
        group.MapPost("/{id:int}/realizar", async (int id, RealizarReunionRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var reunion = await ObtenerReunionPorIdAsync(conexion, id);
            if (reunion is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (reunion.Estado != "Programada")
            {
                return Results.BadRequest(new ApiErrorResponse("Solo se puede marcar como Realizada una reunión que esté Programada."));
            }

            using var transaccion = await conexion.BeginTransactionAsync();
            try
            {
                await conexion.ExecuteAsync(@"
                    UPDATE Reuniones SET Estado = 'Realizada', Notas = @Notas WHERE IdReunion = @Id;",
                    new { Notas = string.IsNullOrWhiteSpace(req.Notas) ? reunion.Notas : req.Notas.Trim(), Id = id }, transaccion);

                foreach (var a in req.Asistencia)
                {
                    await conexion.ExecuteAsync(
                        "UPDATE ReunionParticipantes SET Asistio = @Asistio WHERE IdReunion = @Id AND IdUsuario = @IdUsuario;",
                        new { a.Asistio, Id = id, a.IdUsuario }, transaccion);
                }

                var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
                await auditoria.RegistrarAsync(conexion, idActor, "Realizar", "Reuniones", id,
                    $"Reunión #{id} marcada como Realizada; asistencia registrada.", transaccion);

                await transaccion.CommitAsync();
                return Results.Ok(new ApiMessageResponse("Reunión marcada como Realizada.", id));
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        })
        .RequireRoles(RolesGestion);

        // GET /api/reuniones/{id:int}/criterios-pendientes (solo en reuniones de Refinamiento; PO/SM)
        group.MapGet("/{id:int}/criterios-pendientes", async (int id, HttpContext ctx, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var (reunion, error) = await ValidarReunionDeRefinamientoAsync(conexion, id, ctx);
            if (error is not null)
            {
                return error;
            }

            var pendientes = (await conexion.QueryAsync<CriterioPendienteDto>(@"
                SELECT ca.IdCriterio, ca.IdHistoria, h.Codigo AS HistoriaCodigo, h.Quiero AS HistoriaQuiero,
                       ca.Descripcion, ca.Estado
                FROM CriteriosAceptacion ca
                INNER JOIN HistoriasUsuario h ON h.IdHistoria = ca.IdHistoria
                WHERE h.IdProyecto = @IdProyecto AND ca.Estado = 'Pendiente'
                ORDER BY h.OrdenPrioridad, ca.IdCriterio;",
                new { reunion!.IdProyecto })).ToList();

            return Results.Ok(pendientes);
        })
        .RequireRoles(RolesGestion);

        // POST /api/reuniones/{id:int}/criterios/{idCriterio:int}/aprobar (solo Product Owner)
        group.MapPost("/{id:int}/criterios/{idCriterio:int}/aprobar", async (
            int id, int idCriterio, DecidirCriterioRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            return await DecidirCriterioAsync(id, idCriterio, "Aprobado", req.Comentario, ctx, db, auditoria);
        })
        .RequireRoles(RolesAprobarCriterios);

        // POST /api/reuniones/{id:int}/criterios/{idCriterio:int}/rechazar (solo Product Owner; exige comentario)
        group.MapPost("/{id:int}/criterios/{idCriterio:int}/rechazar", async (
            int id, int idCriterio, DecidirCriterioRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            if (string.IsNullOrWhiteSpace(req.Comentario))
            {
                return Results.BadRequest(new ApiErrorResponse("Rechazar un criterio exige indicar un comentario."));
            }

            return await DecidirCriterioAsync(id, idCriterio, "Rechazado", req.Comentario, ctx, db, auditoria);
        })
        .RequireRoles(RolesAprobarCriterios);

        // POST /api/reuniones/{id:int}/evidencia-diaria (solo Desarrollador; solo reunión Diaria)
        group.MapPost("/{id:int}/evidencia-diaria", async (
            int id, RegistrarEvidenciaDiariaRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);

            var reunion = await ObtenerReunionPorIdAsync(conexion, id);
            if (reunion is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (reunion.Tipo != "Diaria")
            {
                return Results.BadRequest(new ApiErrorResponse("La evidencia resumida solo se registra en una reunión Diaria."));
            }

            if (reunion.Estado == "Cancelada")
            {
                return Results.BadRequest(new ApiErrorResponse("Esta reunión está Cancelada."));
            }

            if (string.IsNullOrWhiteSpace(req.QueHizoAyer) || string.IsNullOrWhiteSpace(req.QueHaraHoy))
            {
                return Results.BadRequest(new ApiErrorResponse("Debe indicar qué hizo ayer y qué hará hoy."));
            }

            if (req.IdImpedimento is not null)
            {
                var impedimento = await conexion.QueryFirstOrDefaultAsync<(int IdReportadoPor, int IdProyecto)>(@"
                    SELECT i.IdReportadoPor, s.IdProyecto
                    FROM Impedimentos i
                    INNER JOIN Sprints s ON s.IdSprint = i.IdSprint
                    WHERE i.IdImpedimento = @IdImpedimento;",
                    new { req.IdImpedimento });

                if (impedimento.IdReportadoPor != idActor || impedimento.IdProyecto != reunion.IdProyecto)
                {
                    return Results.BadRequest(new ApiErrorResponse("El impedimento indicado no corresponde a este usuario o proyecto."));
                }
            }

            await conexion.ExecuteAsync(@"
                INSERT INTO EvidenciaDiaria (IdReunion, IdUsuario, QueHizoAyer, QueHaraHoy, Bloqueo, IdImpedimento, Fecha)
                VALUES (@IdReunion, @IdUsuario, @QueHizoAyer, @QueHaraHoy, @Bloqueo, @IdImpedimento, NOW())
                ON DUPLICATE KEY UPDATE
                    QueHizoAyer = @QueHizoAyer, QueHaraHoy = @QueHaraHoy, Bloqueo = @Bloqueo,
                    IdImpedimento = @IdImpedimento, Fecha = NOW();",
                new
                {
                    IdReunion = id, IdUsuario = idActor,
                    QueHizoAyer = req.QueHizoAyer.Trim(), QueHaraHoy = req.QueHaraHoy.Trim(),
                    Bloqueo = string.IsNullOrWhiteSpace(req.Bloqueo) ? null : req.Bloqueo.Trim(),
                    req.IdImpedimento
                });

            await auditoria.RegistrarAsync(conexion, idActor, "Registrar", "EvidenciaDiaria", id,
                $"Evidencia del Daily registrada en la reunión #{id}.");

            return Results.Ok(new ApiMessageResponse("Evidencia registrada correctamente.", id));
        })
        .RequireRoles(new[] { RolNombres.Desarrollador });

        // POST /api/reuniones/{id:int}/historias/{idHistoria:int}/retroalimentar (solo PO; solo reunión Revisión)
        group.MapPost("/{id:int}/historias/{idHistoria:int}/retroalimentar", async (
            int id, int idHistoria, RetroalimentarHistoriaRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);

            var reunion = await ObtenerReunionPorIdAsync(conexion, id);
            if (reunion is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (reunion.Tipo != "Revisión")
            {
                return Results.BadRequest(new ApiErrorResponse("La retroalimentación solo se registra en una reunión de Revisión."));
            }

            if (reunion.Estado == "Cancelada")
            {
                return Results.BadRequest(new ApiErrorResponse("Esta reunión está Cancelada."));
            }

            if (reunion.IdSprint is null)
            {
                return Results.BadRequest(new ApiErrorResponse("Esta reunión no tiene un Sprint asociado."));
            }

            if (req.Resultado is not ("Aprobado" or "Rechazado"))
            {
                return Results.BadRequest(new ApiErrorResponse("El resultado debe ser Aprobado o Rechazado."));
            }

            if (req.Resultado == "Rechazado" && string.IsNullOrWhiteSpace(req.Comentario))
            {
                return Results.BadRequest(new ApiErrorResponse("Rechazar una historia exige indicar un comentario de retroalimentación."));
            }

            var pertenece = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM SprintHistorias WHERE IdSprint = @IdSprint AND IdHistoria = @IdHistoria;",
                new { reunion.IdSprint, IdHistoria = idHistoria });
            if (pertenece == 0)
            {
                return Results.BadRequest(new ApiErrorResponse("La historia indicada no pertenece al Sprint de esta reunión."));
            }

            var comentario = string.IsNullOrWhiteSpace(req.Comentario) ? null : req.Comentario.Trim();

            // Entrega final: aceptar/rechazar en la Revisión usa exactamente la misma lógica que la
            // Planificación (HU-06) -- no deja aceptar con tareas sin Finalizar, y actualiza
            // SprintHistorias/HistoriasUsuario/Aprobaciones/Auditoría igual -- en vez de un insert propio.
            try
            {
                if (req.Resultado == "Aprobado")
                {
                    await PlanificacionEndpoints.AceptarHistoriaAsync(conexion, reunion.IdSprint.Value, idHistoria, idActor, auditoria, comentario, id);
                }
                else
                {
                    await PlanificacionEndpoints.RechazarHistoriaAsync(conexion, reunion.IdSprint.Value, idHistoria, comentario!, idActor, auditoria, id);
                }
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new ApiErrorResponse(ex.Message));
            }

            var mensajeResultado = req.Resultado == "Aprobado" ? "aceptada" : "rechazada";
            return Results.Ok(new ApiMessageResponse($"Historia {mensajeResultado} correctamente.", idHistoria));
        })
        .RequireRoles(RolesAprobarCriterios);

        // POST /api/reuniones/{id:int}/acuerdos (PO o SM)
        group.MapPost("/{id:int}/acuerdos", async (
            int id, CrearAcuerdoRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);

            var reunion = await ObtenerReunionPorIdAsync(conexion, id);
            if (reunion is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (reunion.Estado == "Cancelada")
            {
                return Results.BadRequest(new ApiErrorResponse("Esta reunión está Cancelada."));
            }

            if (string.IsNullOrWhiteSpace(req.Descripcion))
            {
                return Results.BadRequest(new ApiErrorResponse("Debe indicar la descripción del acuerdo."));
            }

            if (req.FechaLimite is null)
            {
                return Results.BadRequest(new ApiErrorResponse("Debe indicar la fecha límite del acuerdo."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, req.IdResponsable))
            {
                return Results.BadRequest(new ApiErrorResponse("El responsable debe ser miembro del proyecto."));
            }

            var idAcuerdo = await conexion.ExecuteScalarAsync<int>(@"
                INSERT INTO AcuerdosReunion (IdReunion, Descripcion, IdResponsable, FechaLimite, Cumplido)
                VALUES (@IdReunion, @Descripcion, @IdResponsable, @FechaLimite, FALSE);
                SELECT LAST_INSERT_ID();",
                new { IdReunion = id, Descripcion = req.Descripcion.Trim(), req.IdResponsable, FechaLimite = req.FechaLimite.Value.Date });

            await auditoria.RegistrarAsync(conexion, idActor, "Crear", "AcuerdosReunion", idAcuerdo,
                $"Acuerdo registrado en la reunión #{id}.");

            return Results.Created($"/api/reuniones/{id}", new ApiMessageResponse("Acuerdo registrado correctamente.", idAcuerdo));
        })
        .RequireRoles(RolesGestion);

        // POST /api/reuniones/{id:int}/acuerdos/{idAcuerdo:int}/cumplir (PO o SM)
        group.MapPost("/{id:int}/acuerdos/{idAcuerdo:int}/cumplir", async (
            int id, int idAcuerdo, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);

            var reunion = await ObtenerReunionPorIdAsync(conexion, id);
            if (reunion is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {id}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var filas = await conexion.ExecuteAsync(
                "UPDATE AcuerdosReunion SET Cumplido = TRUE, FechaCumplimiento = NOW() WHERE IdAcuerdo = @IdAcuerdo AND IdReunion = @IdReunion AND Cumplido = FALSE;",
                new { IdAcuerdo = idAcuerdo, IdReunion = id });

            if (filas == 0)
            {
                return Results.BadRequest(new ApiErrorResponse("El acuerdo no existe en esta reunión o ya estaba marcado como cumplido."));
            }

            await auditoria.RegistrarAsync(conexion, idActor, "Cumplir", "AcuerdosReunion", idAcuerdo,
                $"Acuerdo #{idAcuerdo} de la reunión #{id} marcado como cumplido.");

            return Results.Ok(new ApiMessageResponse("Acuerdo marcado como cumplido.", idAcuerdo));
        })
        .RequireRoles(RolesGestion);
    }

    private static async Task<IResult> DecidirCriterioAsync(
        int idReunion, int idCriterio, string resultado, string? comentario,
        HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria)
    {
        using var conexion = await db.CrearConexionAbiertaAsync();
        var (reunion, error) = await ValidarReunionDeRefinamientoAsync(conexion, idReunion, ctx);
        if (error is not null)
        {
            return error;
        }

        var criterio = await conexion.QueryFirstOrDefaultAsync<(int IdCriterio, int IdHistoria, int IdProyecto, string Descripcion, string Estado)>(@"
            SELECT ca.IdCriterio, ca.IdHistoria, h.IdProyecto, ca.Descripcion, ca.Estado
            FROM CriteriosAceptacion ca
            INNER JOIN HistoriasUsuario h ON h.IdHistoria = ca.IdHistoria
            WHERE ca.IdCriterio = @IdCriterio;",
            new { IdCriterio = idCriterio });

        if (criterio.IdCriterio == 0)
        {
            return Results.NotFound(new ApiErrorResponse($"No se encontró el criterio de aceptación con ID {idCriterio}."));
        }

        if (criterio.IdProyecto != reunion!.IdProyecto)
        {
            return Results.BadRequest(new ApiErrorResponse("El criterio no pertenece al proyecto de esta reunión."));
        }

        var comentarioLimpio = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);

        await conexion.ExecuteAsync(@"
            INSERT INTO Aprobaciones (IdHistoria, IdCriterio, IdTarea, IdAprobador, IdReunion, Resultado, Comentario, Fecha)
            VALUES (@IdHistoria, @IdCriterio, NULL, @IdAprobador, @IdReunion, @Resultado, @Comentario, NOW());",
            new { criterio.IdHistoria, IdCriterio = idCriterio, IdAprobador = idActor, IdReunion = idReunion, Resultado = resultado, Comentario = comentarioLimpio });

        await auditoria.RegistrarAsync(conexion, idActor, resultado, "CriteriosAceptacion", idCriterio,
            $"Criterio '{criterio.Descripcion}' de la historia #{criterio.IdHistoria}: {resultado} en la reunión #{idReunion}.");

        return Results.Ok(new ApiMessageResponse($"Criterio {resultado.ToLowerInvariant()} correctamente.", idCriterio));
    }

    private static async Task<(ReunionDto? Reunion, IResult? Error)> ValidarReunionDeRefinamientoAsync(MySqlConnection conexion, int idReunion, HttpContext ctx)
    {
        var reunion = await ObtenerReunionPorIdAsync(conexion, idReunion);
        if (reunion is null)
        {
            return (null, Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {idReunion}.")));
        }

        if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, reunion.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
        {
            return (null, Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden));
        }

        if (reunion.Tipo != "Refinamiento")
        {
            return (null, Results.BadRequest(new ApiErrorResponse("La aprobación de criterios solo aplica dentro de una reunión de tipo Refinamiento.")));
        }

        if (reunion.Estado == "Cancelada")
        {
            return (null, Results.BadRequest(new ApiErrorResponse("Esta reunión está Cancelada.")));
        }

        return (reunion, null);
    }

    private static async Task<IResult?> ValidarReunionAsync(int? idReunionExistente, GuardarReunionRequest req, HttpContext ctx, ConexionDbApi db)
    {
        if (string.IsNullOrWhiteSpace(req.Tipo) || !TiposValidos.Contains(req.Tipo.Trim()))
        {
            return Results.BadRequest(new ApiErrorResponse("El tipo de reunión debe ser Refinamiento, Planificación, Revisión, Retrospectiva o Diaria."));
        }

        if (req.Fecha is null)
        {
            return Results.BadRequest(new ApiErrorResponse("La fecha de la reunión es obligatoria."));
        }

        if (req.HoraInicio is null || req.HoraFin is null)
        {
            return Results.BadRequest(new ApiErrorResponse("La hora de inicio y la hora de fin son obligatorias."));
        }

        if (req.HoraInicio >= req.HoraFin)
        {
            return Results.BadRequest(new ApiErrorResponse("La hora de inicio debe ser anterior a la hora de fin."));
        }

        using var conexion = await db.CrearConexionAbiertaAsync();
        var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);

        if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, req.IdProyecto, idActor))
        {
            return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
        }

        if (idReunionExistente is not null)
        {
            var reunionActual = await ObtenerReunionPorIdAsync(conexion, idReunionExistente.Value);
            if (reunionActual is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la reunión con ID {idReunionExistente}."));
            }

            if (reunionActual.Estado != "Programada")
            {
                return Results.BadRequest(new ApiErrorResponse("Solo se puede editar una reunión que esté Programada."));
            }
        }

        if (req.IdSprint is not null)
        {
            var sprintPerteneceAlProyecto = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Sprints WHERE IdSprint = @IdSprint AND IdProyecto = @IdProyecto;",
                new { req.IdSprint, req.IdProyecto });
            if (sprintPerteneceAlProyecto == 0)
            {
                return Results.BadRequest(new ApiErrorResponse("El Sprint indicado no pertenece a este proyecto."));
            }
        }

        if (req.ParticipantesIds.Count > 0)
        {
            var idsUnicos = req.ParticipantesIds.Distinct().ToList();
            var miembrosValidos = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM ProyectoMiembros WHERE IdProyecto = @IdProyecto AND IdUsuario IN @Ids;",
                new { req.IdProyecto, Ids = idsUnicos });
            if (miembrosValidos != idsUnicos.Count)
            {
                return Results.BadRequest(new ApiErrorResponse("Todos los participantes deben ser miembros del proyecto."));
            }
        }

        return null;
    }

    private static async Task InsertarParticipantesAsync(MySqlConnection conexion, int idReunion, List<int> participantesIds, MySqlTransaction transaccion)
    {
        foreach (var idUsuario in participantesIds.Distinct())
        {
            await conexion.ExecuteAsync(
                "INSERT INTO ReunionParticipantes (IdReunion, IdUsuario, Asistio) VALUES (@IdReunion, @IdUsuario, FALSE);",
                new { IdReunion = idReunion, IdUsuario = idUsuario }, transaccion);
        }
    }

    private static async Task<ReunionDto?> ObtenerReunionPorIdAsync(MySqlConnection conexion, int id) =>
        await conexion.QueryFirstOrDefaultAsync<ReunionDto>(SqlReunionBase + " WHERE r.IdReunion = @Id;", new { Id = id });

    /// <summary>Entrega final: códigos de día usados por los botones de recurrencia (L, K, M, J, V, S, D;
    /// K = martes para no repetir M con miércoles).</summary>
    private static DayOfWeek? MapearDiaSemana(string codigo) => codigo.Trim().ToUpperInvariant() switch
    {
        "L" => DayOfWeek.Monday,
        "K" => DayOfWeek.Tuesday,
        "M" => DayOfWeek.Wednesday,
        "J" => DayOfWeek.Thursday,
        "V" => DayOfWeek.Friday,
        "S" => DayOfWeek.Saturday,
        "D" => DayOfWeek.Sunday,
        _ => null
    };
}
