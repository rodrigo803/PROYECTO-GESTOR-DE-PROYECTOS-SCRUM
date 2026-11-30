using Gestor_proyectos_scrum.Models;
using Gestor_proyectos_scrum.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gestor_proyectos_scrum.Controllers;

/// <summary>
/// Controlador MVC para HU-09 (Fase 4a): Impedimentos. Cualquier miembro del proyecto activo
/// puede reportar uno; solo el Scrum Master prioriza, asigna responsable, marca "llevar a
/// reunión" y resuelve. El Product Owner solo ve la lista y el detalle.
/// </summary>
[Authorize(Roles = Permisos.ImpedimentosVer)]
public class ImpedimentosController : Controller
{
    private readonly ScrumApiClient _apiClient;
    private readonly ProyectoActivoService _proyectoActivo;

    public ImpedimentosController(ScrumApiClient apiClient, ProyectoActivoService proyectoActivo)
    {
        _apiClient = apiClient;
        _proyectoActivo = proyectoActivo;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? estado, string? severidad)
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var impedimentosTask = _apiClient.ObtenerImpedimentosAsync(idProyecto.Value, estado, severidad);

        await Task.WhenAll(perfilTask, impedimentosTask);

        var impedimentosRes = await impedimentosTask;
        if (!impedimentosRes.Exito)
        {
            TempData["Error"] = impedimentosRes.Error;
        }

        var vm = new ImpedimentosIndexViewModel
        {
            Impedimentos = impedimentosRes.Datos ?? new List<ImpedimentoItem>(),
            EstadoFiltro = estado,
            SeveridadFiltro = severidad,
            PerfilActual = await perfilTask
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var detalleTask = _apiClient.ObtenerImpedimentoDetalleAsync(id);

        await Task.WhenAll(perfilTask, detalleTask);

        var detalleRes = await detalleTask;
        if (!detalleRes.Exito || detalleRes.Datos is null)
        {
            TempData["Error"] = detalleRes.Error ?? "No se encontró el impedimento solicitado.";
            return RedirectToAction(nameof(Index));
        }

        var impedimento = detalleRes.Datos.Impedimento;
        var miembrosRes = await _apiClient.ObtenerDetalleProyectoAsync(impedimento.IdProyecto);

        var vm = new ImpedimentoDetailsViewModel
        {
            Impedimento = impedimento,
            Seguimiento = detalleRes.Datos.Seguimiento,
            MiembrosProyecto = miembrosRes.Datos?.Miembros ?? new List<ProyectoMiembroItem>(),
            PerfilActual = await perfilTask
        };

        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = Permisos.ImpedimentosReportar)]
    public async Task<IActionResult> Create()
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var vm = await ConstruirCrearViewModelAsync(idProyecto.Value);
        if (vm is null)
        {
            TempData["Error"] = "No hay un Sprint activo en este proyecto; no se puede registrar un impedimento.";
            return RedirectToAction(nameof(Index));
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ImpedimentosReportar)]
    public async Task<IActionResult> Create(CrearImpedimentoViewModel vm)
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        vm.IdProyecto = idProyecto.Value;

        if (!ModelState.IsValid)
        {
            var errores = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = string.IsNullOrWhiteSpace(errores) ? "Verifique los datos del impedimento." : errores;
            return await RecargarCrearViewModelAsync(vm, idProyecto.Value);
        }

        var (idHistoria, idTarea) = InterpretarVinculo(vm.VinculoSeleccionado);
        if (idHistoria is null && idTarea is null)
        {
            TempData["Error"] = "Debe indicar a qué tarea o historia afecta el impedimento.";
            return await RecargarCrearViewModelAsync(vm, idProyecto.Value);
        }

        var resultado = await _apiClient.CrearImpedimentoAsync(new
        {
            vm.IdProyecto,
            IdHistoria = idHistoria,
            IdTarea = idTarea,
            vm.Titulo,
            vm.Descripcion,
            vm.Severidad
        });

        if (!resultado.Exito)
        {
            var msg = resultado.Error ?? "No fue posible registrar el impedimento.";
            ModelState.AddModelError(string.Empty, msg);
            TempData["Error"] = msg;
            return await RecargarCrearViewModelAsync(vm, idProyecto.Value);
        }

        TempData["Mensaje"] = resultado.Datos?.Mensaje ?? "Impedimento reportado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ImpedimentosGestionar)]
    public async Task<IActionResult> CambiarSeveridad(CambiarSeveridadImpedimentoViewModel modelo)
    {
        var resultado = await _apiClient.CambiarSeveridadImpedimentoAsync(modelo.IdImpedimento, modelo.Severidad);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Severidad actualizada correctamente."
            : resultado.Error ?? "No fue posible actualizar la severidad.";

        return RedirectToAction(nameof(Details), new { id = modelo.IdImpedimento });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ImpedimentosGestionar)]
    public async Task<IActionResult> AsignarResponsable(AsignarResponsableImpedimentoViewModel modelo)
    {
        var resultado = await _apiClient.AsignarResponsableImpedimentoAsync(modelo.IdImpedimento, modelo.IdResponsable);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Responsable asignado correctamente."
            : resultado.Error ?? "No fue posible asignar el responsable.";

        return RedirectToAction(nameof(Details), new { id = modelo.IdImpedimento });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ImpedimentosGestionar)]
    public async Task<IActionResult> MarcarLlevarAReunion(int id, bool llevarAReunion)
    {
        var resultado = await _apiClient.MarcarLlevarAReunionImpedimentoAsync(id, llevarAReunion);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Impedimento actualizado correctamente."
            : resultado.Error ?? "No fue posible actualizar el impedimento.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ImpedimentosGestionar)]
    public async Task<IActionResult> Resolver(ResolverImpedimentoViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            var errores = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = string.IsNullOrWhiteSpace(errores) ? "Verifique los datos de la resolución." : errores;
            return RedirectToAction(nameof(Details), new { id = modelo.IdImpedimento });
        }

        var resultado = await _apiClient.ResolverImpedimentoAsync(modelo.IdImpedimento, new
        {
            modelo.CausaRaiz,
            modelo.Solucion,
            modelo.Comentario
        });

        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Impedimento resuelto correctamente."
            : resultado.Error ?? "No fue posible resolver el impedimento.";

        return RedirectToAction(nameof(Details), new { id = modelo.IdImpedimento });
    }

    private async Task<CrearImpedimentoViewModel?> ConstruirCrearViewModelAsync(int idProyecto)
    {
        var catalogosRes = await _apiClient.ObtenerCatalogosTareasAsync(idProyecto);
        var catalogos = catalogosRes.Datos ?? new TareaCatalogosViewModel();

        var sprintActivo = catalogos.Sprints.FirstOrDefault(s => s.Estado == "Activo");
        if (sprintActivo is null)
        {
            return null;
        }

        var tareasRes = await _apiClient.ObtenerTareasAsync(idProyecto: idProyecto, idSprint: sprintActivo.IdSprint);
        var tareas = tareasRes.Datos ?? new List<TareaItemViewModel>();

        var historiasDelSprint = catalogos.SprintHistorias.Where(h => h.IdSprint == sprintActivo.IdSprint).ToList();

        var opciones = new List<VinculoImpedimentoOpcion>();
        foreach (var h in historiasDelSprint)
        {
            opciones.Add(new VinculoImpedimentoOpcion
            {
                ValorOpcion = $"H-{h.IdHistoria}",
                Etiqueta = $"Historia {h.HistoriaCodigo}: {h.HistoriaQuiero}"
            });

            foreach (var t in tareas.Where(t => t.IdHistoria == h.IdHistoria))
            {
                opciones.Add(new VinculoImpedimentoOpcion
                {
                    ValorOpcion = $"T-{t.IdTarea}",
                    Etiqueta = $"— Tarea de {h.HistoriaCodigo}: {t.Titulo}"
                });
            }
        }

        return new CrearImpedimentoViewModel
        {
            IdProyecto = idProyecto,
            SprintActivoNombre = sprintActivo.Nombre,
            Severidad = "Media",
            VinculosDisponibles = opciones
        };
    }

    private async Task<IActionResult> RecargarCrearViewModelAsync(CrearImpedimentoViewModel vm, int idProyecto)
    {
        var recargado = await ConstruirCrearViewModelAsync(idProyecto);
        vm.SprintActivoNombre = recargado?.SprintActivoNombre;
        vm.VinculosDisponibles = recargado?.VinculosDisponibles ?? new List<VinculoImpedimentoOpcion>();
        return View("Create", vm);
    }

    private static (int? IdHistoria, int? IdTarea) InterpretarVinculo(string? vinculoSeleccionado)
    {
        if (string.IsNullOrWhiteSpace(vinculoSeleccionado) || vinculoSeleccionado.Length < 3)
        {
            return (null, null);
        }

        var prefijo = vinculoSeleccionado[0];
        if (!int.TryParse(vinculoSeleccionado[2..], out var id) || id <= 0)
        {
            return (null, null);
        }

        return prefijo switch
        {
            'H' => (id, (int?)null),
            'T' => ((int?)null, id),
            _ => (null, null)
        };
    }
}
