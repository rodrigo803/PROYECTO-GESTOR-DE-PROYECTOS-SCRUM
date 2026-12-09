using Gestor_proyectos_scrum.Models;
using Gestor_proyectos_scrum.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gestor_proyectos_scrum.Controllers;

/// <summary>
/// Controlador MVC para Fase 5b: Planning Poker, sin tiempo real (cada quien recarga la página
/// para ver avances). El Product Owner y el Scrum Master abren la sesión y moderan (revelar,
/// nueva ronda, cerrar con la estimación final); votan el Scrum Master y los Desarrolladores
/// (el Product Owner solo modera, no vota). Una misma pantalla sirve a la vista administrativa
/// y a la vista cliente: los botones se muestran según el rol.
/// </summary>
[Authorize(Roles = Permisos.PlanningPokerVer)]
public class PlanningPokerController : Controller
{
    private static readonly string[] Cartas = { "0", "1", "2", "3", "5", "8", "13", "21", "?" };
    private static readonly int[] CartasNumericas = { 0, 1, 2, 3, 5, 8, 13, 21 };

    private readonly ScrumApiClient _apiClient;
    private readonly ProyectoActivoService _proyectoActivo;

    public PlanningPokerController(ScrumApiClient apiClient, ProyectoActivoService proyectoActivo)
    {
        _apiClient = apiClient;
        _proyectoActivo = proyectoActivo;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? idHistoria, int? idReunion)
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var sesionesTask = _apiClient.ObtenerSesionesPokerAsync(idProyecto.Value, idHistoria: idHistoria, idReunion: idReunion);

        await Task.WhenAll(perfilTask, sesionesTask);

        var sesionesRes = await sesionesTask;
        if (!sesionesRes.Exito)
        {
            TempData["Error"] = sesionesRes.Error;
        }

        var sesiones = sesionesRes.Datos ?? new List<SesionPokerItem>();
        var primera = sesiones.FirstOrDefault();

        var vm = new PlanningPokerIndexViewModel
        {
            Abiertas = sesiones.Where(s => s.Estado == "Abierta").ToList(),
            Cerradas = sesiones.Where(s => s.Estado != "Abierta").OrderByDescending(s => s.FechaInicio).ToList(),
            PerfilActual = await perfilTask,
            IdHistoriaFiltro = idHistoria,
            IdReunionFiltro = idReunion,
            EtiquetaFiltro = idHistoria.HasValue ? primera?.HistoriaCodigo ?? $"historia #{idHistoria}"
                : idReunion.HasValue ? $"reunión #{idReunion}"
                : null
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var detalleTask = _apiClient.ObtenerSesionPokerDetalleAsync(id);

        await Task.WhenAll(perfilTask, detalleTask);

        var detalleRes = await detalleTask;
        if (!detalleRes.Exito || detalleRes.Datos is null)
        {
            TempData["Error"] = detalleRes.Error ?? "No se encontró la sesión de Planning Poker solicitada.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new PlanningPokerDetailsViewModel
        {
            Sesion = detalleRes.Datos.Sesion,
            QuienesVotaron = detalleRes.Datos.QuienesVotaron,
            Votos = detalleRes.Datos.Votos,
            Minimo = detalleRes.Datos.Minimo,
            Maximo = detalleRes.Datos.Maximo,
            Promedio = detalleRes.Datos.Promedio,
            CantidadDesconocidos = detalleRes.Datos.CantidadDesconocidos,
            Consenso = detalleRes.Datos.Consenso,
            SugerirOtraRonda = detalleRes.Datos.SugerirOtraRonda,
            Historial = detalleRes.Datos.Historial,
            Participantes = detalleRes.Datos.Participantes,
            PerfilActual = await perfilTask
        };

        ViewBag.Cartas = Cartas;
        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = Permisos.PlanningPokerModerar)]
    public async Task<IActionResult> Create()
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var vm = await ConstruirFormularioAsync(idProyecto.Value);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.PlanningPokerModerar)]
    public async Task<IActionResult> Create(AbrirSesionPokerViewModel vm)
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        if (vm.IdHistoria <= 0)
        {
            TempData["Error"] = "Debe seleccionar una historia para estimar.";
            return await RecargarFormularioAsync(idProyecto.Value, vm);
        }

        var resultado = await _apiClient.AbrirSesionPokerAsync(vm.IdHistoria, vm.IdReunion);
        if (!resultado.Exito)
        {
            TempData["Error"] = resultado.Error ?? "No fue posible abrir la sesión de Planning Poker.";
            return await RecargarFormularioAsync(idProyecto.Value, vm);
        }

        TempData["Mensaje"] = resultado.Datos?.Mensaje ?? "Sesión de Planning Poker abierta.";
        return RedirectToAction(nameof(Details), new { id = resultado.Datos?.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.PlanningPokerVotar)]
    public async Task<IActionResult> Votar(int id, string valor)
    {
        var resultado = await _apiClient.VotarPokerAsync(id, valor);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Voto registrado."
            : resultado.Error ?? "No fue posible registrar el voto.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.PlanningPokerModerar)]
    public async Task<IActionResult> Revelar(int id)
    {
        var resultado = await _apiClient.RevelarPokerAsync(id);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Votos revelados."
            : resultado.Error ?? "No fue posible revelar los votos.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.PlanningPokerModerar)]
    public async Task<IActionResult> NuevaRonda(int id)
    {
        var resultado = await _apiClient.NuevaRondaPokerAsync(id);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Nueva ronda abierta."
            : resultado.Error ?? "No fue posible abrir una nueva ronda.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.PlanningPokerModerar)]
    public async Task<IActionResult> Cerrar(int id, int estimacionFinal, string nota)
    {
        if (!CartasNumericas.Contains(estimacionFinal))
        {
            TempData["Error"] = "La estimación final debe ser una de las cartas numéricas: 0, 1, 2, 3, 5, 8, 13 o 21.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (string.IsNullOrWhiteSpace(nota))
        {
            TempData["Error"] = "La nota (justificación del acuerdo) es obligatoria para cerrar la sesión.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var resultado = await _apiClient.CerrarSesionPokerAsync(id, estimacionFinal, nota.Trim());
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Sesión cerrada; la historia quedó estimada."
            : resultado.Error ?? "No fue posible cerrar la sesión.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<AbrirSesionPokerViewModel> ConstruirFormularioAsync(int idProyecto)
    {
        var historiasTask = _apiClient.ObtenerHistoriasElegiblesPokerAsync(idProyecto);
        var reunionesTask = _apiClient.ObtenerReunionesAsync(idProyecto, estado: "Programada");

        await Task.WhenAll(historiasTask, reunionesTask);

        var reuniones = (await reunionesTask).Datos ?? new List<ReunionItem>();

        return new AbrirSesionPokerViewModel
        {
            HistoriasElegibles = (await historiasTask).Datos ?? new List<HistoriaElegiblePokerItem>(),
            ReunionesDisponibles = reuniones.Where(r => r.Tipo is "Refinamiento" or "Planificación").ToList()
        };
    }

    private async Task<IActionResult> RecargarFormularioAsync(int idProyecto, AbrirSesionPokerViewModel vm)
    {
        var recargado = await ConstruirFormularioAsync(idProyecto);
        vm.HistoriasElegibles = recargado.HistoriasElegibles;
        vm.ReunionesDisponibles = recargado.ReunionesDisponibles;
        return View("Create", vm);
    }
}
