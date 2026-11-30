using Dapper;
using Gestor_proyectos_scrum.Api.Data;
using Gestor_proyectos_scrum.Api.Models;
using Gestor_proyectos_scrum.Api.Services;
using MySqlConnector;

namespace Gestor_proyectos_scrum.Api.Endpoints;

/// <summary>Fase 5b: Planning Poker, sin tiempo real (cada quien recarga para ver avances).
/// El Product Owner o el Scrum Master abren la sesión y moderan (revelar, nueva ronda, cerrar
/// con la estimación final); votan los Desarrolladores y el Scrum Master (el PO solo modera).
/// El valor "?" de la carta se guarda como el entero 99 (fuera del rango de las cartas numéricas,
/// que van de 0 a 21) para no tocar el check de VotosPlanningPoker.Valor &gt;= 0.</summary>
public static class PlanningPokerEndpoints
{
    private const int ValorDesconocido = 99;
    private static readonly Dictionary<string, int> CartasValidas = new()
    {
        ["0"] = 0, ["1"] = 1, ["2"] = 2, ["3"] = 3, ["5"] = 5, ["8"] = 8, ["13"] = 13, ["21"] = 21, ["?"] = ValorDesconocido
    };
    private static readonly int[] CartasNumericasValidas = { 0, 1, 2, 3, 5, 8, 13, 21 };

    private static readonly string[] RolesVer = { RolNombres.ProductOwner, RolNombres.ScrumMaster, RolNombres.Desarrollador };
    private static readonly string[] RolesModerar = { RolNombres.ProductOwner, RolNombres.ScrumMaster };
    private static readonly string[] RolesVotar = { RolNombres.ScrumMaster, RolNombres.Desarrollador };

    private const string SqlSesionBase = @"
        SELECT sp.IdSesionPoker, sp.IdHistoria, h.Codigo AS HistoriaCodigo, h.Quiero AS HistoriaQuiero,
               h.IdProyecto, p.Codigo AS ProyectoCodigo,
               sp.IdModerador, CONCAT(um.Nombre, ' ', um.Apellidos) AS ModeradorNombre,
               sp.IdReunion, sp.Estado, sp.RondaActual, sp.Revelada, sp.EstimacionFinal, sp.FechaInicio, sp.FechaCierre
        FROM SesionesPlanningPoker sp
        INNER JOIN HistoriasUsuario h ON h.IdHistoria = sp.IdHistoria
        INNER JOIN Proyectos p ON p.IdProyecto = h.IdProyecto
        INNER JOIN Usuarios um ON um.IdUsuario = sp.IdModerador";

    public static void MapPlanningPokerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/planning-poker").WithTags("Fase 5b Planning Poker");

        // GET /api/planning-poker?idProyecto=&estado=
        group.MapGet("/", async (int idProyecto, string? estado, HttpContext ctx, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            if (idProyecto <= 0)
            {
                return Results.BadRequest(new ApiErrorResponse("Debe indicar el proyecto para listar sus sesiones de Planning Poker."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var sql = SqlSesionBase + " WHERE h.IdProyecto = @IdProyecto";
            var parametros = new DynamicParameters();
            parametros.Add("IdProyecto", idProyecto);

            if (!string.IsNullOrWhiteSpace(estado))
            {
                sql += " AND sp.Estado = @Estado";
                parametros.Add("Estado", estado.Trim());
            }

            sql += " ORDER BY CASE WHEN sp.Estado = 'Abierta' THEN 0 ELSE 1 END, sp.FechaInicio DESC;";

            var sesiones = await conexion.QueryAsync<SesionPokerDto>(sql, parametros);
            return Results.Ok(sesiones.ToList());
        })
        .RequireRoles(RolesVer);

        // GET /api/planning-poker/historias-elegibles?idProyecto= (con criterios, todos Aprobados, sin sesión Abierta)
        group.MapGet("/historias-elegibles", async (int idProyecto, HttpContext ctx, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var historias = (await conexion.QueryAsync<HistoriaElegiblePokerDto>(@"
                SELECT h.IdHistoria, h.Codigo, h.Quiero,
                       CASE WHEN h.Estimacion = 0 THEN NULL ELSE h.Estimacion END AS EstimacionActual
                FROM HistoriasUsuario h
                WHERE h.IdProyecto = @IdProyecto
                  AND h.Estado <> 'Terminada'
                  AND (SELECT COUNT(*) FROM CriteriosAceptacion ca WHERE ca.IdHistoria = h.IdHistoria) > 0
                  AND (SELECT COUNT(*) FROM CriteriosAceptacion ca WHERE ca.IdHistoria = h.IdHistoria AND ca.Estado <> 'Aprobado') = 0
                  AND NOT EXISTS (SELECT 1 FROM SesionesPlanningPoker sp WHERE sp.IdHistoria = h.IdHistoria AND sp.Estado = 'Abierta')
                ORDER BY h.OrdenPrioridad;",
                new { IdProyecto = idProyecto })).ToList();

            return Results.Ok(historias);
        })
        .RequireRoles(RolesModerar);

        // GET /api/planning-poker/{id:int}
        group.MapGet("/{id:int}", async (int id, HttpContext ctx, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var detalle = await ConstruirDetalleAsync(conexion, id, ctx);
            if (detalle is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la sesión de Planning Poker con ID {id}."));
            }

            return Results.Ok(detalle);
        })
        .RequireRoles(RolesVer);

        // POST /api/planning-poker (PO o SM abren la sesión; solo historias con criterios Aprobados)
        group.MapPost("/", async (AbrirSesionPokerRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);

            var historia = await conexion.QueryFirstOrDefaultAsync<(int IdHistoria, int IdProyecto, string Codigo)>(
                "SELECT IdHistoria, IdProyecto, Codigo FROM HistoriasUsuario WHERE IdHistoria = @IdHistoria;",
                new { req.IdHistoria });

            if (historia.IdHistoria == 0)
            {
                return Results.BadRequest(new ApiErrorResponse("La historia indicada no existe."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, historia.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var totalCriterios = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM CriteriosAceptacion WHERE IdHistoria = @IdHistoria;", new { req.IdHistoria });
            var criteriosSinAprobar = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM CriteriosAceptacion WHERE IdHistoria = @IdHistoria AND Estado <> 'Aprobado';", new { req.IdHistoria });

            if (totalCriterios == 0 || criteriosSinAprobar > 0)
            {
                return Results.BadRequest(new ApiErrorResponse(
                    "Solo se pueden abrir sesiones de Planning Poker para historias cuyos criterios de aceptación estén todos Aprobados."));
            }

            var yaAbierta = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM SesionesPlanningPoker WHERE IdHistoria = @IdHistoria AND Estado = 'Abierta';", new { req.IdHistoria });
            if (yaAbierta > 0)
            {
                return Results.BadRequest(new ApiErrorResponse("Ya hay una sesión de Planning Poker Abierta para esta historia."));
            }

            if (req.IdReunion is not null)
            {
                var reunion = await conexion.QueryFirstOrDefaultAsync<(int IdProyecto, string Tipo)>(
                    "SELECT IdProyecto, Tipo FROM Reuniones WHERE IdReunion = @IdReunion;", new { req.IdReunion });

                if (reunion.IdProyecto == 0)
                {
                    return Results.BadRequest(new ApiErrorResponse("La reunión indicada no existe."));
                }

                if (reunion.IdProyecto != historia.IdProyecto)
                {
                    return Results.BadRequest(new ApiErrorResponse("La reunión indicada no pertenece al proyecto de la historia."));
                }

                if (reunion.Tipo is not ("Refinamiento" or "Planificación"))
                {
                    return Results.BadRequest(new ApiErrorResponse("La sesión solo se puede vincular a una reunión de Refinamiento o Planificación."));
                }
            }

            var idSesion = await conexion.ExecuteScalarAsync<int>(@"
                INSERT INTO SesionesPlanningPoker (IdHistoria, IdModerador, IdReunion, Estado, RondaActual, Revelada)
                VALUES (@IdHistoria, @IdModerador, @IdReunion, 'Abierta', 1, FALSE);
                SELECT LAST_INSERT_ID();",
                new { req.IdHistoria, IdModerador = idActor, req.IdReunion });

            await auditoria.RegistrarAsync(conexion, idActor, "Abrir", "SesionesPlanningPoker", idSesion,
                $"Sesión de Planning Poker abierta para la historia {historia.Codigo}.");

            return Results.Created($"/api/planning-poker/{idSesion}", new ApiMessageResponse("Sesión de Planning Poker abierta.", idSesion));
        })
        .RequireRoles(RolesModerar);

        // POST /api/planning-poker/{id:int}/votar (SM o Desarrollador; un voto por usuario por ronda)
        group.MapPost("/{id:int}/votar", async (int id, VotarPokerRequest req, HttpContext ctx, ConexionDbApi db) =>
        {
            if (string.IsNullOrWhiteSpace(req.Valor) || !CartasValidas.TryGetValue(req.Valor.Trim(), out var valorNumerico))
            {
                return Results.BadRequest(new ApiErrorResponse("La carta debe ser 0, 1, 2, 3, 5, 8, 13, 21 o \"?\"."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var sesion = await conexion.QueryFirstOrDefaultAsync<(int IdSesionPoker, int IdProyecto, string Estado, int RondaActual, bool Revelada)>(@"
                SELECT sp.IdSesionPoker, h.IdProyecto, sp.Estado, sp.RondaActual, sp.Revelada
                FROM SesionesPlanningPoker sp
                INNER JOIN HistoriasUsuario h ON h.IdHistoria = sp.IdHistoria
                WHERE sp.IdSesionPoker = @Id;",
                new { Id = id });

            if (sesion.IdSesionPoker == 0)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la sesión de Planning Poker con ID {id}."));
            }

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, sesion.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (sesion.Estado != "Abierta")
            {
                return Results.BadRequest(new ApiErrorResponse("Esta sesión de Planning Poker ya no está Abierta."));
            }

            if (sesion.Revelada)
            {
                return Results.BadRequest(new ApiErrorResponse("La ronda actual ya fue revelada; espera a que el moderador abra una nueva ronda."));
            }

            await conexion.ExecuteAsync(@"
                INSERT INTO VotosPlanningPoker (IdSesionPoker, IdUsuario, Ronda, Valor, Fecha)
                VALUES (@IdSesionPoker, @IdUsuario, @Ronda, @Valor, NOW())
                ON DUPLICATE KEY UPDATE Valor = @Valor, Fecha = NOW();",
                new { IdSesionPoker = id, IdUsuario = idActor, Ronda = sesion.RondaActual, Valor = valorNumerico });

            return Results.Ok(new ApiMessageResponse("Voto registrado.", id));
        })
        .RequireRoles(RolesVotar);

        // POST /api/planning-poker/{id:int}/revelar (PO o SM)
        group.MapPost("/{id:int}/revelar", async (int id, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var sesion = await ObtenerSesionParaModerarAsync(conexion, id, ctx);
            if (sesion.Error is not null)
            {
                return sesion.Error;
            }

            if (sesion.Revelada)
            {
                return Results.BadRequest(new ApiErrorResponse("La ronda actual ya está revelada."));
            }

            await conexion.ExecuteAsync("UPDATE SesionesPlanningPoker SET Revelada = TRUE WHERE IdSesionPoker = @Id;", new { Id = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
            await auditoria.RegistrarAsync(conexion, idActor, "Revelar", "SesionesPlanningPoker", id,
                $"Se reveló la ronda {sesion.RondaActual} de la sesión #{id}.");

            return Results.Ok(new ApiMessageResponse("Votos revelados.", id));
        })
        .RequireRoles(RolesModerar);

        // POST /api/planning-poker/{id:int}/nueva-ronda (PO o SM; requiere haber revelado la ronda actual)
        group.MapPost("/{id:int}/nueva-ronda", async (int id, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var sesion = await ObtenerSesionParaModerarAsync(conexion, id, ctx);
            if (sesion.Error is not null)
            {
                return sesion.Error;
            }

            if (!sesion.Revelada)
            {
                return Results.BadRequest(new ApiErrorResponse("Debes revelar la ronda actual antes de abrir una nueva."));
            }

            await conexion.ExecuteAsync(
                "UPDATE SesionesPlanningPoker SET RondaActual = RondaActual + 1, Revelada = FALSE WHERE IdSesionPoker = @Id;",
                new { Id = id });

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
            await auditoria.RegistrarAsync(conexion, idActor, "Nueva Ronda", "SesionesPlanningPoker", id,
                $"Se abrió la ronda {sesion.RondaActual + 1} de la sesión #{id}.");

            return Results.Ok(new ApiMessageResponse("Nueva ronda abierta.", id));
        })
        .RequireRoles(RolesModerar);

        // POST /api/planning-poker/{id:int}/cerrar (PO o SM; requiere haber revelado; actualiza HistoriasUsuario.Estimacion)
        group.MapPost("/{id:int}/cerrar", async (int id, CerrarSesionPokerRequest req, HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            if (!CartasNumericasValidas.Contains(req.EstimacionFinal))
            {
                return Results.BadRequest(new ApiErrorResponse("La estimación final debe ser una de las cartas numéricas: 0, 1, 2, 3, 5, 8, 13 o 21."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var sesionInfo = await conexion.QueryFirstOrDefaultAsync<(int IdSesionPoker, int IdHistoria, string HistoriaCodigo, int IdProyecto, string Estado, bool Revelada)>(@"
                SELECT sp.IdSesionPoker, sp.IdHistoria, h.Codigo AS HistoriaCodigo, h.IdProyecto, sp.Estado, sp.Revelada
                FROM SesionesPlanningPoker sp
                INNER JOIN HistoriasUsuario h ON h.IdHistoria = sp.IdHistoria
                WHERE sp.IdSesionPoker = @Id;",
                new { Id = id });

            if (sesionInfo.IdSesionPoker == 0)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la sesión de Planning Poker con ID {id}."));
            }

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, sesionInfo.IdProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (sesionInfo.Estado != "Abierta")
            {
                return Results.BadRequest(new ApiErrorResponse("Esta sesión de Planning Poker ya no está Abierta."));
            }

            if (!sesionInfo.Revelada)
            {
                return Results.BadRequest(new ApiErrorResponse("Debes revelar los votos antes de cerrar la sesión."));
            }

            using var transaccion = await conexion.BeginTransactionAsync();
            try
            {
                await conexion.ExecuteAsync(@"
                    UPDATE SesionesPlanningPoker SET Estado = 'Cerrada', EstimacionFinal = @EstimacionFinal, FechaCierre = NOW()
                    WHERE IdSesionPoker = @Id;",
                    new { req.EstimacionFinal, Id = id }, transaccion);

                await conexion.ExecuteAsync(
                    "UPDATE HistoriasUsuario SET Estimacion = @EstimacionFinal WHERE IdHistoria = @IdHistoria;",
                    new { req.EstimacionFinal, sesionInfo.IdHistoria }, transaccion);

                await auditoria.RegistrarAsync(conexion, idActor, "Cerrar", "SesionesPlanningPoker", id,
                    $"Sesión cerrada: historia {sesionInfo.HistoriaCodigo} estimada en {req.EstimacionFinal} puntos.", transaccion);

                await transaccion.CommitAsync();
                return Results.Ok(new ApiMessageResponse("Sesión cerrada; la historia quedó estimada.", id));
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        })
        .RequireRoles(RolesModerar);
    }

    private static async Task<(int RondaActual, bool Revelada, IResult? Error)> ObtenerSesionParaModerarAsync(MySqlConnection conexion, int id, HttpContext ctx)
    {
        var sesion = await conexion.QueryFirstOrDefaultAsync<(int IdSesionPoker, int IdProyecto, string Estado, int RondaActual, bool Revelada)>(@"
            SELECT sp.IdSesionPoker, h.IdProyecto, sp.Estado, sp.RondaActual, sp.Revelada
            FROM SesionesPlanningPoker sp
            INNER JOIN HistoriasUsuario h ON h.IdHistoria = sp.IdHistoria
            WHERE sp.IdSesionPoker = @Id;",
            new { Id = id });

        if (sesion.IdSesionPoker == 0)
        {
            return (0, false, Results.NotFound(new ApiErrorResponse($"No se encontró la sesión de Planning Poker con ID {id}.")));
        }

        if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, sesion.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
        {
            return (0, false, Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden));
        }

        if (sesion.Estado != "Abierta")
        {
            return (0, false, Results.BadRequest(new ApiErrorResponse("Esta sesión de Planning Poker ya no está Abierta.")));
        }

        return (sesion.RondaActual, sesion.Revelada, null);
    }

    private static async Task<SesionPokerDetalleDto?> ConstruirDetalleAsync(MySqlConnection conexion, int id, HttpContext ctx)
    {
        var sesion = await conexion.QueryFirstOrDefaultAsync<SesionPokerDto>(SqlSesionBase + " WHERE sp.IdSesionPoker = @Id;", new { Id = id });
        if (sesion is null)
        {
            return null;
        }

        if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, sesion.IdProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(ctx)))
        {
            return null;
        }

        var detalle = new SesionPokerDetalleDto { Sesion = sesion };

        if (sesion.Revelada || sesion.Estado != "Abierta")
        {
            var votos = (await conexion.QueryAsync<(int IdUsuario, string NombreCompleto, int Valor)>(@"
                SELECT vp.IdUsuario, CONCAT(u.Nombre, ' ', u.Apellidos) AS NombreCompleto, vp.Valor
                FROM VotosPlanningPoker vp
                INNER JOIN Usuarios u ON u.IdUsuario = vp.IdUsuario
                WHERE vp.IdSesionPoker = @Id AND vp.Ronda = @Ronda
                ORDER BY NombreCompleto;",
                new { Id = id, Ronda = sesion.RondaActual })).ToList();

            detalle.Votos = votos.Select(v => new VotoPokerDetalleDto
            {
                IdUsuario = v.IdUsuario,
                NombreCompleto = v.NombreCompleto,
                Valor = v.Valor == ValorDesconocido ? "?" : v.Valor.ToString()
            }).ToList();

            var numericos = votos.Where(v => v.Valor != ValorDesconocido).Select(v => (double)v.Valor).ToList();
            detalle.CantidadDesconocidos = votos.Count(v => v.Valor == ValorDesconocido);
            if (numericos.Count > 0)
            {
                detalle.Minimo = numericos.Min();
                detalle.Maximo = numericos.Max();
                detalle.Promedio = Math.Round(numericos.Average(), 1);
            }
        }
        else
        {
            detalle.QuienesVotaron = (await conexion.QueryAsync<VotoPokerResumenDto>(@"
                SELECT vp.IdUsuario, CONCAT(u.Nombre, ' ', u.Apellidos) AS NombreCompleto
                FROM VotosPlanningPoker vp
                INNER JOIN Usuarios u ON u.IdUsuario = vp.IdUsuario
                WHERE vp.IdSesionPoker = @Id AND vp.Ronda = @Ronda
                ORDER BY NombreCompleto;",
                new { Id = id, Ronda = sesion.RondaActual })).ToList();
        }

        return detalle;
    }
}
