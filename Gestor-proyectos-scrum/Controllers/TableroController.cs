using Gestor_proyectos_scrum.Models;
using Gestor_proyectos_scrum.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gestor_proyectos_scrum.Controllers;

/// <summary>HU-08: vista Kanban conectada a Minimal APIs y aislada por proyecto activo.</summary>
[Authorize(Roles = Permisos.ProductOwner + "," + Permisos.ScrumMaster + "," + Permisos.Desarrollador)]
public class TableroController : Controller
{
    private readonly ScrumApiClient _api;
    private readonly ProyectoActivoService _proyecto;
    private readonly UsuarioActual _usuario;

    public TableroController(ScrumApiClient api, ProyectoActivoService proyecto, UsuarioActual usuario)
    {
        _api = api;
        _proyecto = proyecto;
        _usuario = usuario;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var proyecto = _proyecto.IdProyecto;
        if (proyecto is null)
            return RedirectToAction(_usuario.EsVistaCliente ? "InicioCliente" : "Index", "Home");

        var vm = new KanbanVista { ProyectoId = proyecto.Value, IdUsuarioActual = _usuario.IdUsuario, PuedeAsignar = !_usuario.EsVistaCliente };
        var tareas = await _api.ObtenerKanbanAsync(proyecto.Value);
        if (!tareas.Exito) TempData["Error"] = tareas.Error;
        vm.Tareas = tareas.Datos ?? new();
        var responsables = await _api.ObtenerResponsablesBacklogAsync(proyecto.Value);
        vm.Responsables = responsables.Datos ?? new();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int idTarea, string estado)
    {
        if (_proyecto.IdProyecto is null) return BadRequest("Selecciona un proyecto primero.");
        var resultado = await _api.CambiarEstadoKanbanAsync(idTarea, estado, _proyecto.IdProyecto.Value);
        if (!resultado.Exito) return StatusCode(resultado.StatusCode is >= 400 and <= 599 ? resultado.StatusCode : 400, resultado.Error);
        return Ok(new { mensaje = "Estado guardado" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ProductOwner + "," + Permisos.ScrumMaster)]
    public async Task<IActionResult> Asignar(int idTarea, int? idResponsable)
    {
        if (_proyecto.IdProyecto is null) return BadRequest("Selecciona un proyecto primero.");
        var resultado = await _api.AsignarKanbanAsync(idTarea, idResponsable, _proyecto.IdProyecto.Value);
        if (!resultado.Exito) return StatusCode(resultado.StatusCode is >= 400 and <= 599 ? resultado.StatusCode : 400, resultado.Error);
        return Ok(new { mensaje = "Responsable guardado" });
    }
}
