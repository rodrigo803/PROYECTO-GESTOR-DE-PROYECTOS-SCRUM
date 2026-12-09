using Gestor_proyectos_scrum.Models;
using Gestor_proyectos_scrum.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gestor_proyectos_scrum.Controllers;

/// <summary>
/// Controlador MVC para Fase 5a: Reuniones y, dentro de una de Refinamiento, la aprobación de
/// criterios de aceptación. El Product Owner y el Scrum Master crean, editan, cancelan y marcan
/// como Realizada una reunión; el Desarrollador solo las ve (vista cliente). Solo el Product
/// Owner aprueba o rechaza criterios.
/// </summary>
[Authorize(Roles = Permisos.ReunionesVer)]
public class ReunionesController : Controller
{
    private readonly ScrumApiClient _apiClient;
    private readonly ProyectoActivoService _proyectoActivo;

    public ReunionesController(ScrumApiClient apiClient, ProyectoActivoService proyectoActivo)
    {
        _apiClient = apiClient;
        _proyectoActivo = proyectoActivo;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var reunionesTask = _apiClient.ObtenerReunionesAsync(idProyecto.Value);

        await Task.WhenAll(perfilTask, reunionesTask);

        var reunionesRes = await reunionesTask;
        if (!reunionesRes.Exito)
        {
            TempData["Error"] = reunionesRes.Error;
        }

        var reuniones = reunionesRes.Datos ?? new List<ReunionItem>();

        var vm = new ReunionesIndexViewModel
        {
            Proximas = reuniones.Where(r => r.EsFutura).OrderBy(r => r.Fecha).ThenBy(r => r.HoraInicio).ToList(),
            Pasadas = reuniones.Where(r => !r.EsFutura).OrderByDescending(r => r.Fecha).ThenByDescending(r => r.HoraInicio).ToList(),
            PerfilActual = await perfilTask
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var detalleTask = _apiClient.ObtenerReunionDetalleAsync(id);

        await Task.WhenAll(perfilTask, detalleTask);

        var detalleRes = await detalleTask;
        if (!detalleRes.Exito || detalleRes.Datos is null)
        {
            TempData["Error"] = detalleRes.Error ?? "No se encontró la reunión solicitada.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new ReunionDetailsViewModel
        {
            Reunion = detalleRes.Datos.Reunion,
            Participantes = detalleRes.Datos.Participantes,
            ImpedimentosLlevarAReunion = detalleRes.Datos.ImpedimentosLlevarAReunion,
            PerfilActual = await perfilTask
        };

        if (vm.Reunion.Tipo == "Refinamiento" && vm.Reunion.Estado != "Cancelada")
        {
            var criteriosRes = await _apiClient.ObtenerCriteriosPendientesAsync(id);
            vm.CriteriosPendientes = criteriosRes.Datos ?? new List<CriterioPendienteItem>();
        }

        if (vm.Reunion.Tipo is "Refinamiento" or "Planificación")
        {
            var pokerRes = await _apiClient.ObtenerSesionesPokerAsync(vm.Reunion.IdProyecto, idReunion: id);
            vm.SesionesPoker = pokerRes.Datos ?? new List<SesionPokerItem>();
        }

        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = Permisos.ReunionesGestionar)]
    public async Task<IActionResult> Create()
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var vm = await ConstruirFormularioAsync(idProyecto.Value);
        vm.Tipo = "Diaria";
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ReunionesGestionar)]
    public async Task<IActionResult> Create(GuardarReunionViewModel vm)
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        vm.IdProyecto = idProyecto.Value;

        if (!ValidarHoras(vm, out var horaInicio, out var horaFin))
        {
            return await RecargarFormularioAsync(vm);
        }

        var resultado = await _apiClient.CrearReunionAsync(new
        {
            vm.IdProyecto,
            vm.IdSprint,
            vm.Tipo,
            vm.Fecha,
            HoraInicio = horaInicio,
            HoraFin = horaFin,
            vm.Notas,
            vm.ParticipantesIds
        });

        if (!resultado.Exito)
        {
            TempData["Error"] = resultado.Error ?? "No fue posible programar la reunión.";
            return await RecargarFormularioAsync(vm);
        }

        TempData["Mensaje"] = resultado.Datos?.Mensaje ?? "Reunión programada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = Permisos.ReunionesGestionar)]
    public async Task<IActionResult> Edit(int id)
    {
        var detalleRes = await _apiClient.ObtenerReunionDetalleAsync(id);
        if (!detalleRes.Exito || detalleRes.Datos is null)
        {
            TempData["Error"] = detalleRes.Error ?? "No se encontró la reunión solicitada.";
            return RedirectToAction(nameof(Index));
        }

        var r = detalleRes.Datos.Reunion;
        if (r.Estado != "Programada")
        {
            TempData["Error"] = "Solo se puede editar una reunión que esté Programada.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = await ConstruirFormularioAsync(r.IdProyecto);
        vm.IdReunion = id;
        vm.Tipo = r.Tipo;
        vm.IdSprint = r.IdSprint;
        vm.Fecha = r.Fecha;
        vm.HoraInicio = r.HoraInicio.ToString(@"hh\:mm");
        vm.HoraFin = r.HoraFin.ToString(@"hh\:mm");
        vm.Notas = r.Notas;
        vm.ParticipantesIds = detalleRes.Datos.Participantes.Select(p => p.IdUsuario).ToList();

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ReunionesGestionar)]
    public async Task<IActionResult> Edit(GuardarReunionViewModel vm)
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null || vm.IdReunion is null)
        {
            return RedirectToAction("Index", "Home");
        }

        vm.IdProyecto = idProyecto.Value;

        if (!ValidarHoras(vm, out var horaInicio, out var horaFin))
        {
            return await RecargarFormularioAsync(vm);
        }

        var resultado = await _apiClient.EditarReunionAsync(vm.IdReunion.Value, new
        {
            vm.IdProyecto,
            vm.IdSprint,
            vm.Tipo,
            vm.Fecha,
            HoraInicio = horaInicio,
            HoraFin = horaFin,
            vm.Notas,
            vm.ParticipantesIds
        });

        if (!resultado.Exito)
        {
            TempData["Error"] = resultado.Error ?? "No fue posible actualizar la reunión.";
            return await RecargarFormularioAsync(vm);
        }

        TempData["Mensaje"] = resultado.Datos?.Mensaje ?? "Reunión actualizada correctamente.";
        return RedirectToAction(nameof(Details), new { id = vm.IdReunion });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ReunionesGestionar)]
    public async Task<IActionResult> Cancelar(int id)
    {
        var resultado = await _apiClient.CancelarReunionAsync(id);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Reunión cancelada."
            : resultado.Error ?? "No fue posible cancelar la reunión.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ReunionesGestionar)]
    public async Task<IActionResult> Realizar(RealizarReunionViewModel modelo)
    {
        var resultado = await _apiClient.RealizarReunionAsync(modelo.IdReunion, new
        {
            modelo.Notas,
            Asistencia = modelo.Asistencia.Select(a => new { a.IdUsuario, a.Asistio })
        });

        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Reunión marcada como Realizada."
            : resultado.Error ?? "No fue posible marcar la reunión como Realizada.";

        return RedirectToAction(nameof(Details), new { id = modelo.IdReunion });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.CriteriosAprobar)]
    public async Task<IActionResult> AprobarCriterio(int idReunion, int idCriterio, string? comentario)
    {
        var resultado = await _apiClient.AprobarCriterioAsync(idReunion, idCriterio, comentario);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Criterio aprobado correctamente."
            : resultado.Error ?? "No fue posible aprobar el criterio.";

        return RedirectToAction(nameof(Details), new { id = idReunion });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.CriteriosAprobar)]
    public async Task<IActionResult> RechazarCriterio(int idReunion, int idCriterio, string comentario)
    {
        if (string.IsNullOrWhiteSpace(comentario))
        {
            TempData["Error"] = "Rechazar un criterio exige indicar un comentario.";
            return RedirectToAction(nameof(Details), new { id = idReunion });
        }

        var resultado = await _apiClient.RechazarCriterioAsync(idReunion, idCriterio, comentario);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Criterio rechazado correctamente."
            : resultado.Error ?? "No fue posible rechazar el criterio.";

        return RedirectToAction(nameof(Details), new { id = idReunion });
    }

    private async Task<GuardarReunionViewModel> ConstruirFormularioAsync(int idProyecto)
    {
        var sprintsTask = _apiClient.ObtenerSprintsPlanificablesAsync(idProyecto);
        var miembrosTask = _apiClient.ObtenerDetalleProyectoAsync(idProyecto);

        await Task.WhenAll(sprintsTask, miembrosTask);

        var miembrosRes = await miembrosTask;

        return new GuardarReunionViewModel
        {
            IdProyecto = idProyecto,
            SprintsDisponibles = (await sprintsTask).Datos ?? new List<SprintOpcion>(),
            MiembrosDisponibles = miembrosRes.Datos?.Miembros ?? new List<ProyectoMiembroItem>()
        };
    }

    private async Task<IActionResult> RecargarFormularioAsync(GuardarReunionViewModel vm)
    {
        var recargado = await ConstruirFormularioAsync(vm.IdProyecto);
        vm.SprintsDisponibles = recargado.SprintsDisponibles;
        vm.MiembrosDisponibles = recargado.MiembrosDisponibles;
        return View(vm.IdReunion is null ? "Create" : "Edit", vm);
    }

    private bool ValidarHoras(GuardarReunionViewModel vm, out TimeSpan? horaInicio, out TimeSpan? horaFin)
    {
        horaInicio = null;
        horaFin = null;

        if (!ModelState.IsValid)
        {
            var errores = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = string.IsNullOrWhiteSpace(errores) ? "Verifique los datos de la reunión." : errores;
            return false;
        }

        if (!TimeSpan.TryParse(vm.HoraInicio, out var hi))
        {
            TempData["Error"] = "La hora de inicio no es válida.";
            return false;
        }

        if (!TimeSpan.TryParse(vm.HoraFin, out var hf))
        {
            TempData["Error"] = "La hora de fin no es válida.";
            return false;
        }

        if (hi >= hf)
        {
            TempData["Error"] = "La hora de inicio debe ser anterior a la hora de fin.";
            return false;
        }

        horaInicio = hi;
        horaFin = hf;
        return true;
    }
}
