using Dapper;
using Gestor_proyectos_scrum.Api.Data;
using Gestor_proyectos_scrum.Api.Models;
using Gestor_proyectos_scrum.Api.Services;

namespace Gestor_proyectos_scrum.Api.Endpoints;

/// <summary>HU-08: tablero de tareas planificadas de historias de usuario.
/// Las tareas aún no comprometidas en un Sprint viven en TareasBacklog;
/// Tareas (HU-07) se conserva íntegra y no se altera.</summary>
public static class KanbanEndpoints
{
    private static readonly string[] RolesLectura = [RolNombres.ProductOwner, RolNombres.ScrumMaster, RolNombres.Desarrollador];
    private static readonly string[] Estados = ["Pendiente", "En progreso", "En revisión", "Finalizado"];

    public static void MapKanbanEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/kanban").WithTags("HU-08 Tablero Kanban");
        group.MapGet("/proyectos/{idProyecto:int}", async (int idProyecto, HttpContext ctx, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, idActor))
                return Results.Json(new ApiErrorResponse("No perteneces a este proyecto."), statusCode: 403);

            var lista = await conexion.QueryAsync<KanbanItemDto>(@"
                SELECT COALESCE(t.IdTarea, -h.IdHistoria) AS IdTarea, h.IdHistoria,
                       COALESCE(t.Titulo, CONCAT('Historia ', h.Codigo, ' (sin tareas)')) AS Titulo,
                       t.Descripcion, t.IdResponsable,
                       CONCAT(u.Nombre, ' ', u.Apellidos) AS ResponsableNombre,
                       COALESCE(t.PuntosEstimados, 0) AS PuntosEstimados,
                       COALESCE(t.Estado, CASE WHEN h.Estado='Terminada' THEN 'Finalizado' ELSE 'Pendiente' END) AS Estado,
                       (t.IdTarea IS NULL) AS EsHistoriaSinTareas,
                       h.IdProyecto,
                       h.Codigo AS CodigoHistoria, h.Como, h.Quiero, h.Para,
                       h.Prioridad, h.Estado AS EstadoHistoria, h.Estimacion AS EstimacionHistoria,
                       (SELECT GROUP_CONCAT(ca.Descripcion SEPARATOR '\n') FROM CriteriosAceptacion ca WHERE ca.IdHistoria = h.IdHistoria) AS CriteriosTexto,
                       coalesce(c.TotalTareas,0) AS TotalTareas,
                       coalesce(c.TareasFinalizadas,0) AS TareasFinalizadas,
                       coalesce(c.PuntosRestantes,0) AS PuntosRestantes
                FROM HistoriasUsuario h
                LEFT JOIN TareasBacklog t ON t.IdHistoria=h.IdHistoria
                LEFT JOIN Usuarios u ON u.IdUsuario=t.IdResponsable
                LEFT JOIN (
                    SELECT IdHistoria, COUNT(*) AS TotalTareas,
                           SUM(CASE WHEN Estado='Finalizado' THEN 1 ELSE 0 END) AS TareasFinalizadas,
                           SUM(CASE WHEN Estado <> 'Finalizado' THEN PuntosEstimados ELSE 0 END) AS PuntosRestantes
                    FROM TareasBacklog GROUP BY IdHistoria
                ) c ON c.IdHistoria=t.IdHistoria
                WHERE h.IdProyecto=@IdProyecto
                ORDER BY h.OrdenPrioridad, h.IdHistoria, t.IdTarea;", new { IdProyecto = idProyecto });
            return Results.Ok(lista);
        }).RequireRoles(RolesLectura);

        group.MapPost("/tareas/{id:int}/estado", async (int id, CambiarEstadoKanbanRequest req,
            HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            if (!Estados.Contains(req.Estado))
                return Results.BadRequest(new ApiErrorResponse("Estado inválido."));

            using var conexion = await db.CrearConexionAbiertaAsync();
            using var tx = await conexion.BeginTransactionAsync();
            var tarea = await conexion.QueryFirstOrDefaultAsync<TareaCambioFila>(@"
                SELECT t.IdTarea, t.IdResponsable, t.Estado, h.IdProyecto
                FROM TareasBacklog t JOIN HistoriasUsuario h ON h.IdHistoria=t.IdHistoria
                WHERE t.IdTarea=@Id FOR UPDATE;", new { Id = id }, tx);
            if (tarea is null) return Results.NotFound(new ApiErrorResponse("Tarea no encontrada."));

            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
            if (req.IdProyectoActivo != tarea.IdProyecto)
                return Results.Json(new ApiErrorResponse("La tarea no pertenece al proyecto activo."), statusCode: 403);
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, tarea.IdProyecto, idActor, tx))
                return Results.Json(new ApiErrorResponse("No perteneces al proyecto de esa tarea."), statusCode: 403);
            var rol = RequireRolesFilter.ObtenerRolUsuarioActual(ctx);
            if (rol == RolNombres.Desarrollador && tarea.IdResponsable != idActor)
                return Results.Json(new ApiErrorResponse("Solo puedes mover tus tareas asignadas."), statusCode: 403);

            if (tarea.Estado != req.Estado)
            {
                await conexion.ExecuteAsync(@"
                    UPDATE TareasBacklog SET Estado=@Estado,
                        FechaFinalizacion=CASE WHEN @Estado='Finalizado' THEN NOW() ELSE NULL END
                    WHERE IdTarea=@Id;", new { req.Estado, Id = id }, tx);
                await auditoria.RegistrarAsync(conexion, idActor, "CambioEstado", "TareasBacklog", id,
                    $"{tarea.Estado} → {req.Estado}", tx);
            }
            await tx.CommitAsync();
            return Results.Ok(new ApiMessageResponse("Estado guardado en MySQL.", id));
        }).RequireRoles(RolesLectura);

        group.MapPost("/tareas/{id:int}/responsable", async (int id, AsignarTareaKanbanRequest req,
            HttpContext ctx, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            using var tx = await conexion.BeginTransactionAsync();
            var tarea = await conexion.QueryFirstOrDefaultAsync<TareaCambioFila>(@"
                SELECT t.IdTarea, t.IdResponsable, t.Estado, h.IdProyecto
                FROM TareasBacklog t JOIN HistoriasUsuario h ON h.IdHistoria=t.IdHistoria
                WHERE t.IdTarea=@Id FOR UPDATE;", new { Id = id }, tx);
            if (tarea is null) return Results.NotFound(new ApiErrorResponse("Tarea no encontrada."));
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(ctx);
            if (req.IdProyectoActivo != tarea.IdProyecto)
                return Results.Json(new ApiErrorResponse("La tarea no pertenece al proyecto activo."), statusCode: 403);
            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, tarea.IdProyecto, idActor, tx))
                return Results.Json(new ApiErrorResponse("No perteneces al proyecto de esa tarea."), statusCode: 403);

            if (req.IdResponsable is > 0)
            {
                var valido = await conexion.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(*) FROM ProyectoMiembros pm
                    JOIN Usuarios u ON u.IdUsuario=pm.IdUsuario AND u.Activo=1
                    WHERE pm.IdProyecto=@IdProyecto AND pm.IdUsuario=@IdResponsable;",
                    new { tarea.IdProyecto, req.IdResponsable }, tx);
                if (valido == 0)
                    return Results.BadRequest(new ApiErrorResponse("El responsable debe pertenecer a este proyecto."));
            }
            await conexion.ExecuteAsync("UPDATE TareasBacklog SET IdResponsable=@IdResponsable WHERE IdTarea=@Id;",
                new { IdResponsable = req.IdResponsable is > 0 ? req.IdResponsable : null, Id = id }, tx);
            await auditoria.RegistrarAsync(conexion, idActor, "Asignar", "TareasBacklog", id,
                $"Responsable: {req.IdResponsable?.ToString() ?? "Sin asignar"}", tx);
            await tx.CommitAsync();
            return Results.Ok(new ApiMessageResponse("Responsable actualizado.", id));
        }).RequireRoles(RolNombres.ProductOwner, RolNombres.ScrumMaster);
    }

    private sealed class TareaCambioFila
    {
        public int IdTarea { get; set; }
        public int? IdResponsable { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int IdProyecto { get; set; }
    }
}
