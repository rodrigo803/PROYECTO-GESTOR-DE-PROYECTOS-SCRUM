using Gestor_proyectos_scrum.Models;
using Gestor_proyectos_scrum.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gestor_proyectos_scrum.Controllers;

/// <summary>
/// Controlador MVC para HU-04: Product Backlog. Consume la Minimal API
/// (Endpoints/BacklogEndpoints.cs) mediante ScrumApiClient; no accede a MySQL directo.
/// Migrado desde la propuesta de Jesús en feature/jesus (pensada sin Controllers, con
/// Minimal APIs y vistas Razor renderizadas a mano): las validaciones de solo-UI
/// (sesión y permisos) se quedan aquí, las reglas de negocio con datos de la base
/// (prioridad/estado válidos, estimación y criterios, aprobaciones, Sprints) las valida
/// la Api.
/// Admin y PO gestionan; SM solo ve. Cliente es la vista cliente (Desarrollador),
/// por eso cada acción lleva su propio [Authorize] en vez de uno a nivel de clase.
/// </summary>
public class BacklogController : Controller
{
    private readonly ScrumApiClient _apiClient;
    private readonly UsuarioActual _usuarioActual;
    private readonly ProyectoActivoService _proyectoActivo;

    public BacklogController(ScrumApiClient apiClient, UsuarioActual usuarioActual, ProyectoActivoService proyectoActivo)
    {
        _apiClient = apiClient;
        _usuarioActual = usuarioActual;
        _proyectoActivo = proyectoActivo;
    }

    private bool PuedeEditar => _usuarioActual.PuedeGestionarBacklog();

    [HttpGet]
    [Authorize(Roles = Permisos.BacklogVer)]
    public async Task<IActionResult> Index()
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var vm = new BacklogVista { ProyectoId = idProyecto.Value };

        var historiasRes = await _apiClient.ObtenerHistoriasBacklogAsync(vm.ProyectoId);
        if (!historiasRes.Exito)
        {
            TempData["Error"] = historiasRes.Error;
        }

        vm.Historias = historiasRes.Datos ?? new List<HistoriaDto>();

        var responsablesRes = await _apiClient.ObtenerResponsablesBacklogAsync(vm.ProyectoId);
        ViewBag.Responsables = responsablesRes.Datos ?? new List<ResponsableKanbanVista>();
        ViewBag.PuedeEditar = PuedeEditar;
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.BacklogGestionar)]
    public async Task<IActionResult> Guardar(HistoriaDto h, string? tareasJson)
    {
        var redirigir = RedirectToAction(nameof(Index));
        var proyecto = _proyectoActivo.IdProyecto;
        if (proyecto is null || h.IdProyecto != proyecto)
        {
            TempData["Error"] = "La historia debe pertenecer al proyecto activo.";
            return redirigir;
        }

        List<TareaBacklogVista>? tareas;
        try
        {
            tareas = System.Text.Json.JsonSerializer.Deserialize<List<TareaBacklogVista>>(
                tareasJson ?? "[]", new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (System.Text.Json.JsonException)
        {
            TempData["Error"] = "No se pudo leer el listado de tareas.";
            return redirigir;
        }

        var payload = new
        {
            h.IdProyecto,
            h.Codigo,
            h.Como,
            h.Quiero,
            h.Para,
            h.Prioridad,
            h.OrdenPrioridad,
            h.Estimacion,
            h.Estado,
            h.CriteriosTexto,
            Tareas = tareas?.Select(t => new { t.IdTarea, t.Titulo, t.Descripcion, t.IdResponsable, t.PuntosEstimados }).ToList()
        };

        var resultado = h.IdHistoria == 0
            ? await _apiClient.CrearHistoriaAsync(payload)
            : await _apiClient.ActualizarHistoriaAsync(h.IdHistoria, payload);

        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Historia guardada en MySQL."
            : resultado.Error ?? "No fue posible guardar la historia.";

        return redirigir;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.BacklogGestionar)]
    public async Task<IActionResult> Eliminar(int id)
    {
        var resultado = await _apiClient.EliminarHistoriaAsync(id);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Historia eliminada."
            : resultado.Error ?? "No fue posible eliminar la historia.";

        return RedirectToAction(nameof(Index));
    }

    // Entrega final: ajuste rápido de prioridad desde la agenda de Refinamiento de una reunión.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.BacklogGestionar)]
    public async Task<IActionResult> AjustarPrioridad(int id, string prioridad, int idReunion)
    {
        var resultado = await _apiClient.AjustarPrioridadHistoriaAsync(id, prioridad);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Prioridad actualizada."
            : resultado.Error ?? "No fue posible actualizar la prioridad.";

        return RedirectToAction("Details", "Reuniones", new { id = idReunion });
    }

    [HttpGet]
    [Authorize(Roles = Permisos.Desarrollador)]
    public async Task<IActionResult> Cliente()
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("InicioCliente", "Home");
        }

        var vm = new BacklogVista { ProyectoId = idProyecto.Value };

        var historiasRes = await _apiClient.ObtenerHistoriasBacklogAsync(vm.ProyectoId);
        if (!historiasRes.Exito)
        {
            TempData["Error"] = historiasRes.Error;
        }

        vm.Historias = historiasRes.Datos ?? new List<HistoriaDto>();

        return View(vm);
    }
}
