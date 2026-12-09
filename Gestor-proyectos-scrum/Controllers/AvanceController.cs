using Gestor_proyectos_scrum.Models;
using Gestor_proyectos_scrum.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gestor_proyectos_scrum.Controllers;

/// <summary>
/// Controlador MVC para Fase 6 (Parte B): "Avance del Sprint", solo lectura para Product
/// Owner y Scrum Master. Puntos comprometidos vs. completados y, por historia, sus tareas
/// con estado y % de avance.
/// </summary>
[Authorize(Roles = Permisos.AvanceVer)]
public class AvanceController : Controller
{
    private readonly ScrumApiClient _apiClient;
    private readonly ProyectoActivoService _proyectoActivo;

    public AvanceController(ScrumApiClient apiClient, ProyectoActivoService proyectoActivo)
    {
        _apiClient = apiClient;
        _proyectoActivo = proyectoActivo;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? idSprint)
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var vm = new AvanceIndexViewModel { IdProyecto = idProyecto.Value };

        var sprints = (await _apiClient.ObtenerSprintsConAvanceAsync(idProyecto.Value)).Datos ?? new List<SprintOpcion>();
        vm.Sprints = sprints;

        if (idSprint is null || !sprints.Any(s => s.IdSprint == idSprint))
        {
            idSprint = sprints.FirstOrDefault(s => s.Estado == "Activo")?.IdSprint ?? sprints.FirstOrDefault()?.IdSprint;
        }

        vm.IdSprint = idSprint;

        if (idSprint is not null)
        {
            vm.Avance = (await _apiClient.ObtenerAvanceSprintAsync(idSprint.Value)).Datos;
        }

        return View(vm);
    }
}
