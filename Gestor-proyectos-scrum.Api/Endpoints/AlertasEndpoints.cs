using Dapper;
using Gestor_proyectos_scrum.Api.Data;
using Gestor_proyectos_scrum.Api.Models;
using Gestor_proyectos_scrum.Api.Services;

namespace Gestor_proyectos_scrum.Api.Endpoints;

/// <summary>Fase 8: Alertas del Dashboard del proyecto activo, calculadas al abrir la pantalla
/// (sin tabla de notificaciones). PO y SM ven las del proyecto completo; el Desarrollador, solo
/// las de sus propias tareas e impedimentos. Los días de anticipación/sin-resolver vienen de
/// ParametrosAlerta (por proyecto, o el global si no hay fila propia).</summary>
public static class AlertasEndpoints
{
    private static readonly string[] RolesVer = { RolNombres.ProductOwner, RolNombres.ScrumMaster, RolNombres.Desarrollador };
    private static readonly string[] RolesGestionar = { RolNombres.ProductOwner, RolNombres.ScrumMaster };

    public static void MapAlertasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/alertas").WithTags("Fase 8 Alertas");

        // GET /api/alertas/proyectos/{idProyecto}
        group.MapGet("/proyectos/{idProyecto:int}", async (int idProyecto, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var esDesarrollador = RequireRolesFilter.ObtenerRolUsuarioActual(httpContext) == RolNombres.Desarrollador;

            var parametros = await conexion.QueryFirstOrDefaultAsync<ParametrosAlertaDto>(
                @"select coalesce(pa.DiasAnticipacionVencimiento, pag.DiasAnticipacionVencimiento, 2) as DiasAnticipacionVencimiento,
                         coalesce(pa.DiasImpedimentoSinResolver, pag.DiasImpedimentoSinResolver, 3) as DiasImpedimentoSinResolver
                  from (select 1) dummy
                  left join ParametrosAlerta pa on pa.IdProyecto = @IdProyecto
                  left join ParametrosAlerta pag on pag.IdProyecto is null;",
                new { IdProyecto = idProyecto }) ?? new ParametrosAlertaDto { DiasAnticipacionVencimiento = 2, DiasImpedimentoSinResolver = 3 };

            var filtroResponsable = esDesarrollador ? "and t.IdResponsable = @IdActor" : "";

            var totalTareas = await conexion.ExecuteScalarAsync<int>(
                $@"select count(*)
                   from Tareas t
                   join SprintHistorias sh on sh.IdSprintHistoria = t.IdSprintHistoria
                   join Sprints s on s.IdSprint = sh.IdSprint
                   where s.IdProyecto = @IdProyecto {filtroResponsable};",
                new { IdProyecto = idProyecto, IdActor = idActor });

            var resultado = new AlertasProyectoDto
            {
                DiasAnticipacionVencimiento = parametros.DiasAnticipacionVencimiento,
                DiasImpedimentoSinResolver = parametros.DiasImpedimentoSinResolver,
                SinTareas = totalTareas == 0
            };

            if (resultado.SinTareas)
            {
                return Results.Ok(resultado);
            }

            resultado.Tareas = (await conexion.QueryAsync<AlertaTareaDto>(
                $@"select t.IdTarea, t.Titulo, s.IdSprint, s.Nombre as SprintNombre, h.Codigo as HistoriaCodigo,
                          t.IdResponsable, concat(u.Nombre, ' ', u.Apellidos) as ResponsableNombre,
                          t.FechaEntregaEstimada, datediff(t.FechaEntregaEstimada, curdate()) as DiasDiferencia
                   from Tareas t
                   join SprintHistorias sh on sh.IdSprintHistoria = t.IdSprintHistoria
                   join Sprints s on s.IdSprint = sh.IdSprint
                   join HistoriasUsuario h on h.IdHistoria = sh.IdHistoria
                   left join Usuarios u on u.IdUsuario = t.IdResponsable
                   where s.IdProyecto = @IdProyecto
                     and s.Estado in ('Activo', 'Planificado')
                     and t.Estado <> 'Finalizado'
                     and t.FechaEntregaEstimada <= date_add(curdate(), interval @DiasAnticipacion day)
                     {filtroResponsable}
                   order by t.FechaEntregaEstimada asc;",
                new { IdProyecto = idProyecto, IdActor = idActor, DiasAnticipacion = resultado.DiasAnticipacionVencimiento })).ToList();

            var filtroImpedimento = esDesarrollador ? "and (i.IdReportadoPor = @IdActor or t2.IdResponsable = @IdActor)" : "";

            resultado.Impedimentos = (await conexion.QueryAsync<AlertaImpedimentoDto>(
                $@"select i.IdImpedimento, i.IdTarea, t2.Titulo as TareaTitulo, i.Titulo, i.Severidad, i.Estado,
                          datediff(now(), i.FechaReporte) as DiasAbierto,
                          case when datediff(now(), i.FechaReporte) > @DiasImpedimento then 1 else 0 end as SuperaAlerta
                   from Impedimentos i
                   join Sprints s on s.IdSprint = i.IdSprint
                   left join Tareas t2 on t2.IdTarea = i.IdTarea
                   where s.IdProyecto = @IdProyecto
                     and i.Estado <> 'Resuelto'
                     {filtroImpedimento}
                   order by SuperaAlerta desc, i.FechaReporte asc;",
                new { IdProyecto = idProyecto, IdActor = idActor, DiasImpedimento = resultado.DiasImpedimentoSinResolver })).ToList();

            var filtroHistoriaTarea = esDesarrollador ? "and t3.IdResponsable = @IdActor" : "";

            resultado.Historias = (await conexion.QueryAsync<AlertaHistoriaDto>(
                $@"select h.IdHistoria, h.Codigo, h.Quiero, sh.IdSprint, count(t3.IdTarea) as TareasAtrasadas
                   from SprintHistorias sh
                   join HistoriasUsuario h on h.IdHistoria = sh.IdHistoria
                   join Sprints s on s.IdSprint = sh.IdSprint
                   join Tareas t3 on t3.IdSprintHistoria = sh.IdSprintHistoria
                        and t3.Estado <> 'Finalizado' and t3.FechaEntregaEstimada < curdate()
                        {filtroHistoriaTarea}
                   where s.IdProyecto = @IdProyecto and s.Estado = 'Activo' and sh.Resultado = 'Comprometida'
                   group by h.IdHistoria, h.Codigo, h.Quiero, sh.IdSprint
                   having count(t3.IdTarea) > 0;",
                new { IdProyecto = idProyecto, IdActor = idActor })).ToList();

            return Results.Ok(resultado);
        })
        .RequireRoles(RolesVer);

        // GET /api/alertas/proyectos/{idProyecto}/parametros (valores vigentes, propios o heredados del global)
        group.MapGet("/proyectos/{idProyecto:int}/parametros", async (int idProyecto, HttpContext httpContext, ConexionDbApi db) =>
        {
            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            var parametros = await conexion.QueryFirstOrDefaultAsync<ParametrosAlertaDto>(
                @"select coalesce(pa.DiasAnticipacionVencimiento, pag.DiasAnticipacionVencimiento, 2) as DiasAnticipacionVencimiento,
                         coalesce(pa.DiasImpedimentoSinResolver, pag.DiasImpedimentoSinResolver, 3) as DiasImpedimentoSinResolver
                  from (select 1) dummy
                  left join ParametrosAlerta pa on pa.IdProyecto = @IdProyecto
                  left join ParametrosAlerta pag on pag.IdProyecto is null;",
                new { IdProyecto = idProyecto }) ?? new ParametrosAlertaDto { DiasAnticipacionVencimiento = 2, DiasImpedimentoSinResolver = 3 };

            return Results.Ok(parametros);
        })
        .RequireRoles(RolesVer);

        // PUT /api/alertas/proyectos/{idProyecto}/parametros (PO o SM)
        group.MapPut("/proyectos/{idProyecto:int}/parametros", async (
            int idProyecto, EditarParametrosAlertaRequest req, HttpContext httpContext, ConexionDbApi db, AuditoriaService auditoria) =>
        {
            if (req.DiasAnticipacionVencimiento < 0 || req.DiasImpedimentoSinResolver < 0)
            {
                return Results.BadRequest(new ApiErrorResponse("Los días de anticipación y de impedimento sin resolver deben ser 0 o más."));
            }

            using var conexion = await db.CrearConexionAbiertaAsync();
            var idActor = RequireRolesFilter.ObtenerIdUsuarioActual(httpContext);

            if (!await MembresiaHelper.EsMiembroDeProyectoAsync(conexion, idProyecto, idActor))
            {
                return Results.Json(new ApiErrorResponse("No tienes acceso a ese proyecto."), statusCode: StatusCodes.Status403Forbidden);
            }

            await conexion.ExecuteAsync(
                @"insert into ParametrosAlerta (IdProyecto, DiasAnticipacionVencimiento, DiasImpedimentoSinResolver)
                  values (@IdProyecto, @DiasAnticipacionVencimiento, @DiasImpedimentoSinResolver)
                  on duplicate key update
                      DiasAnticipacionVencimiento = @DiasAnticipacionVencimiento,
                      DiasImpedimentoSinResolver = @DiasImpedimentoSinResolver;",
                new { IdProyecto = idProyecto, req.DiasAnticipacionVencimiento, req.DiasImpedimentoSinResolver });

            await auditoria.RegistrarAsync(conexion, idActor, "Editar", "ParametrosAlerta", idProyecto,
                $"Actualizó los parámetros de alerta del proyecto: {req.DiasAnticipacionVencimiento} día(s) de anticipación, {req.DiasImpedimentoSinResolver} día(s) sin resolver.");

            return Results.Ok(new ApiMessageResponse("Parámetros de alerta actualizados.", idProyecto));
        })
        .RequireRoles(RolesGestionar);
    }
}
