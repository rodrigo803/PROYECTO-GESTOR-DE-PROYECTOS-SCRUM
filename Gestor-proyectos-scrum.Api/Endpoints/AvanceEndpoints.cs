using Dapper;
using Gestor_proyectos_scrum.Api.Data;
using Gestor_proyectos_scrum.Api.Models;
using Gestor_proyectos_scrum.Api.Services;
using MySqlConnector;

namespace Gestor_proyectos_scrum.Api.Endpoints;

/// <summary>Fase 6 (Parte B): "Avance del Sprint", solo lectura para Product Owner y Scrum Master.
/// Puntos comprometidos vs. completados del Sprint, y por historia sus tareas con estado y %.</summary>
public static class AvanceEndpoints
{
    private static readonly string[] RolesAvance = { RolNombres.ProductOwner, RolNombres.ScrumMaster };

    public static void MapAvanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/avance").WithTags("Fase 6 Avance del Sprint");

        group.MapGet("/proyectos/{idProyecto:int}/sprints", async (int idProyecto, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var filas = await conexion.QueryAsync<SprintOpcionDto>(
                @"select IdSprint, Nombre, Estado from Sprints
                  where IdProyecto = @IdProyecto and Estado in ('Activo', 'Cerrado')
                  order by case Estado when 'Activo' then 0 else 1 end, FechaInicio desc;",
                new { IdProyecto = idProyecto });
            return Results.Ok(filas.ToList());
        })
        .RequireRoles(RolesAvance);

        group.MapGet("/sprints/{idSprint:int}", async (int idSprint, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            var idProyectoSprint = await conexion.ExecuteScalarAsync<int?>(
                "select IdProyecto from Sprints where IdSprint = @IdSprint;", new { IdSprint = idSprint });
            if (idProyectoSprint is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró el Sprint con ID {idSprint}."));
            }

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyectoSprint.Value, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext)))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var avance = await ConstruirAvanceSprintAsync(conexion, idSprint);
            return avance is null
                ? Results.NotFound(new ApiErrorResponse($"No se encontró el Sprint con ID {idSprint}."))
                : Results.Ok(avance);
        })
        .RequireRoles(RolesAvance);
    }

    private static async Task<AvanceSprintDto?> ConstruirAvanceSprintAsync(MySqlConnection conexion, int idSprint)
    {
        var resumen = await conexion.QueryFirstOrDefaultAsync<AvanceSprintDto>(
            @"select IdSprint, Nombre as NombreSprint, Estado as EstadoSprint, CapacidadPuntos,
                     TotalTareas, Pendientes as TareasPendientes, EnProgreso as TareasEnProgreso,
                     EnRevision as TareasEnRevision, Finalizadas as TareasFinalizadas, AvancePonderado
              from vw_AvanceSprint where IdSprint = @IdSprint;",
            new { IdSprint = idSprint });

        if (resumen is null)
        {
            return null;
        }

        var puntos = await conexion.QueryFirstOrDefaultAsync<(int PuntosComprometidos, int PuntosCompletados)>(
            @"select
                  coalesce(sum(case when sh.Resultado in ('Comprometida', 'Terminada') then h.Estimacion else 0 end), 0) as PuntosComprometidos,
                  coalesce(sum(case when sh.Resultado = 'Terminada' then h.Estimacion else 0 end), 0) as PuntosCompletados
              from SprintHistorias sh
              join HistoriasUsuario h on h.IdHistoria = sh.IdHistoria
              where sh.IdSprint = @IdSprint;",
            new { IdSprint = idSprint });

        resumen.PuntosComprometidos = puntos.PuntosComprometidos;
        resumen.PuntosCompletados = puntos.PuntosCompletados;

        var historias = (await conexion.QueryAsync<AvanceHistoriaDto>(
            @"select vah.IdSprintHistoria, vah.IdHistoria, vah.Codigo, h.Quiero, sh.Resultado, vah.Estimacion,
                     vah.TotalTareas, vah.AvancePonderado
              from vw_AvanceHistoria vah
              join SprintHistorias sh on sh.IdSprintHistoria = vah.IdSprintHistoria
              join HistoriasUsuario h on h.IdHistoria = vah.IdHistoria
              where vah.IdSprint = @IdSprint and sh.Resultado in ('Comprometida', 'Terminada')
              order by h.OrdenPrioridad;",
            new { IdSprint = idSprint })).ToList();

        resumen.Historias = historias;

        if (historias.Count == 0)
        {
            return resumen;
        }

        var idsSprintHistoria = historias.Select(h => h.IdSprintHistoria).ToList();
        var tareas = await conexion.QueryAsync<(int IdSprintHistoria, int IdTarea, string Titulo, string Estado, int PorcentajeAvance, string? ResponsableNombre)>(
            @"select t.IdSprintHistoria, t.IdTarea, t.Titulo, t.Estado, t.PorcentajeAvance,
                     concat(u.Nombre, ' ', u.Apellidos) as ResponsableNombre
              from Tareas t
              left join Usuarios u on u.IdUsuario = t.IdResponsable
              where t.IdSprintHistoria in @Ids
              order by t.IdTarea;",
            new { Ids = idsSprintHistoria });

        var tareasPorHistoria = tareas.GroupBy(t => t.IdSprintHistoria).ToDictionary(g => g.Key, g => g.ToList());

        foreach (var historia in historias)
        {
            if (tareasPorHistoria.TryGetValue(historia.IdSprintHistoria, out var tareasHistoria))
            {
                historia.Tareas = tareasHistoria.Select(t => new AvanceTareaResumenDto
                {
                    IdTarea = t.IdTarea,
                    Titulo = t.Titulo,
                    Estado = t.Estado,
                    PorcentajeAvance = t.PorcentajeAvance,
                    ResponsableNombre = t.ResponsableNombre
                }).ToList();
            }
        }

        return resumen;
    }
}
