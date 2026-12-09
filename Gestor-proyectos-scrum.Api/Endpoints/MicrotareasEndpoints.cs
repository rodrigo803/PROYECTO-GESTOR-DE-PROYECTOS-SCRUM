using Dapper;
using Gestor_proyectos_scrum.Api.Data;
using Gestor_proyectos_scrum.Api.Models;
using Gestor_proyectos_scrum.Api.Services;
using MySqlConnector;

namespace Gestor_proyectos_scrum.Api.Endpoints;

/// <summary>Fase 7 (Parte A): Microtareas. El Desarrollador divide su propia tarea en microtareas
/// con horas, las marca completadas y ve el total de horas de la tarea y del día. Solo puede crear,
/// editar o eliminar las suyas, y solo mientras la tarea no esté Finalizada. El Product Owner y el
/// Scrum Master las ven en el detalle de la tarea, de solo lectura.</summary>
public static class MicrotareasEndpoints
{
    private static readonly string[] RolesVer = { RolNombres.ProductOwner, RolNombres.ScrumMaster, RolNombres.Desarrollador };
    private const int DescripcionMaxLength = 300;

    public static void MapMicrotareasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Fase 7 Microtareas");

        group.MapGet("/tareas/{idTarea:int}/microtareas", async (int idTarea, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();

            var tarea = await ObtenerTareaParaMicrotareasAsync(conexion, idTarea);
            if (tarea is null)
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
                return Results.Json(new ApiErrorResponse("Solo puedes ver las microtareas de tus propias tareas."), statusCode: StatusCodes.Status403Forbidden);
            }

            var microtareas = (await conexion.QueryAsync<MicrotareaDto>(
                @"select m.IdMicrotarea, m.IdTarea, m.IdUsuario, concat(u.Nombre, ' ', u.Apellidos) as UsuarioNombre,
                         m.Descripcion, m.Fecha, m.Horas, m.Completada
                  from Microtareas m
                  join Usuarios u on u.IdUsuario = m.IdUsuario
                  where m.IdTarea = @IdTarea
                  order by m.Fecha desc, m.IdMicrotarea desc;",
                new { IdTarea = idTarea })).ToList();

            var totalHorasTarea = await conexion.ExecuteScalarAsync<decimal>(
                "select coalesce(sum(Horas), 0) from Microtareas where IdTarea = @IdTarea;", new { IdTarea = idTarea });

            var totalHorasHoy = await conexion.ExecuteScalarAsync<decimal>(
                "select coalesce(sum(Horas), 0) from Microtareas where IdUsuario = @IdResponsable and Fecha = curdate();",
                new { tarea.IdResponsable });

            return Results.Ok(new MicrotareasTareaDto
            {
                Microtareas = microtareas,
                TotalHorasTarea = totalHorasTarea,
                TotalHorasHoy = totalHorasHoy
            });
        })
        .RequireRoles(RolesVer);

        // POST /api/tareas/{idTarea}/microtareas (solo el Desarrollador responsable de la tarea)
        group.MapPost("/tareas/{idTarea:int}/microtareas", async (
            int idTarea, CrearMicrotareaRequest req, HttpContext httpContext, ConexionDbApi db) =>
        {
            var errorValidacion = ValidarMicrotarea(req.Descripcion, req.Horas);
            if (errorValidacion is not null)
            {
                return Results.BadRequest(new ApiErrorResponse(errorValidacion));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);

            var tarea = await ObtenerTareaParaMicrotareasAsync(conexion, idTarea);
            if (tarea is null)
            {
                return Results.NotFound(new ApiErrorResponse($"No se encontró la tarea con ID {idTarea}."));
            }

            if (tarea.IdResponsable != idActor)
            {
                return Results.Json(new ApiErrorResponse("Solo puedes crear microtareas en tus propias tareas."), statusCode: StatusCodes.Status403Forbidden);
            }

            if (tarea.Estado == "Finalizado")
            {
                return Results.BadRequest(new ApiErrorResponse("La tarea ya está Finalizada; no se pueden agregar microtareas."));
            }

            var idMicrotarea = await conexion.ExecuteScalarAsync<int>(
                @"insert into Microtareas (IdTarea, IdUsuario, Descripcion, Fecha, Horas, Completada)
                  values (@IdTarea, @IdUsuario, @Descripcion, @Fecha, @Horas, false);
                  select last_insert_id();",
                new { IdTarea = idTarea, IdUsuario = idActor, req.Descripcion, Fecha = req.Fecha.Date, req.Horas });

            return Results.Created($"/api/microtareas/{idMicrotarea}", new ApiMessageResponse("Microtarea creada.", idMicrotarea));
        })
        .RequireRoles(RolNombres.Desarrollador);

        // PUT /api/microtareas/{id} (solo su propio autor, mientras la tarea no esté Finalizada)
        group.MapPut("/microtareas/{id:int}", async (int id, EditarMicrotareaRequest req, HttpContext httpContext, ConexionDbApi db) =>
        {
            var errorValidacion = ValidarMicrotarea(req.Descripcion, req.Horas);
            if (errorValidacion is not null)
            {
                return Results.BadRequest(new ApiErrorResponse(errorValidacion));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var validacion = await ValidarPropiaYTareaAbiertaAsync(conexion, id, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext));
            if (validacion.Error is not null)
            {
                return validacion.Error;
            }

            await conexion.ExecuteAsync(
                "update Microtareas set Descripcion = @Descripcion, Fecha = @Fecha, Horas = @Horas where IdMicrotarea = @Id;",
                new { req.Descripcion, Fecha = req.Fecha.Date, req.Horas, Id = id });

            return Results.Ok(new ApiMessageResponse("Microtarea actualizada.", id));
        })
        .RequireRoles(RolNombres.Desarrollador);

        // POST /api/microtareas/{id}/completar (alterna Completada; solo su propio autor)
        group.MapPost("/microtareas/{id:int}/completar", async (int id, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var validacion = await ValidarPropiaYTareaAbiertaAsync(conexion, id, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext));
            if (validacion.Error is not null)
            {
                return validacion.Error;
            }

            await conexion.ExecuteAsync(
                "update Microtareas set Completada = not Completada where IdMicrotarea = @Id;", new { Id = id });

            return Results.Ok(new ApiMessageResponse("Microtarea actualizada.", id));
        })
        .RequireRoles(RolNombres.Desarrollador);

        // DELETE /api/microtareas/{id} (solo su propio autor, mientras la tarea no esté Finalizada)
        group.MapDelete("/microtareas/{id:int}", async (int id, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var validacion = await ValidarPropiaYTareaAbiertaAsync(conexion, id, RequireRolesFilter.ObtenerIdUsuarioActual(httpContext));
            if (validacion.Error is not null)
            {
                return validacion.Error;
            }

            await conexion.ExecuteAsync("delete from Microtareas where IdMicrotarea = @Id;", new { Id = id });

            return Results.Ok(new ApiMessageResponse("Microtarea eliminada.", id));
        })
        .RequireRoles(RolNombres.Desarrollador);
    }

    private static string? ValidarMicrotarea(string? descripcion, decimal horas)
    {
        if (string.IsNullOrWhiteSpace(descripcion) || descripcion.Trim().Length > DescripcionMaxLength)
        {
            return $"La descripción es obligatoria y debe tener máximo {DescripcionMaxLength} caracteres.";
        }

        if (horas <= 0)
        {
            return "Las horas deben ser mayores a 0.";
        }

        return null;
    }

    private static async Task<TareaParaMicrotareasFila?> ObtenerTareaParaMicrotareasAsync(MySqlConnection conexion, int idTarea) =>
        await conexion.QueryFirstOrDefaultAsync<TareaParaMicrotareasFila?>(
            @"select t.IdTarea, t.IdResponsable, t.Estado, s.IdProyecto
              from Tareas t
              join SprintHistorias sh on sh.IdSprintHistoria = t.IdSprintHistoria
              join Sprints s on s.IdSprint = sh.IdSprint
              where t.IdTarea = @IdTarea;",
            new { IdTarea = idTarea });

    private static async Task<(IResult? Error, int IdTarea)> ValidarPropiaYTareaAbiertaAsync(MySqlConnection conexion, int idMicrotarea, int idActor)
    {
        var fila = await conexion.QueryFirstOrDefaultAsync<MicrotareaParaEditarFila>(
            @"select m.IdMicrotarea, m.IdTarea, m.IdUsuario, t.Estado as EstadoTarea
              from Microtareas m
              join Tareas t on t.IdTarea = m.IdTarea
              where m.IdMicrotarea = @Id;",
            new { Id = idMicrotarea });

        if (fila is null)
        {
            return (Results.NotFound(new ApiErrorResponse($"No se encontró la microtarea con ID {idMicrotarea}.")), 0);
        }

        if (fila.IdUsuario != idActor)
        {
            return (Results.Json(new ApiErrorResponse("Solo puedes editar o eliminar tus propias microtareas."), statusCode: StatusCodes.Status403Forbidden), 0);
        }

        if (fila.EstadoTarea == "Finalizado")
        {
            return (Results.BadRequest(new ApiErrorResponse("La tarea ya está Finalizada; sus microtareas no se pueden modificar.")), 0);
        }

        return (null, fila.IdTarea);
    }

    private sealed class TareaParaMicrotareasFila
    {
        public int IdTarea { get; set; }
        public int? IdResponsable { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int IdProyecto { get; set; }
    }

    private sealed class MicrotareaParaEditarFila
    {
        public int IdMicrotarea { get; set; }
        public int IdTarea { get; set; }
        public int IdUsuario { get; set; }
        public string EstadoTarea { get; set; } = string.Empty;
    }
}
