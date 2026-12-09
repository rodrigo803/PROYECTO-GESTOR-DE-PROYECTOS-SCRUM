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
public class ImpedimentosController : Controller
{
    private readonly ScrumApiClient _apiClient;
    private readonly ProyectoActivoService _proyectoActivo;
    private readonly UsuarioActual _usuarioActual;

    public ImpedimentosController(ScrumApiClient apiClient, ProyectoActivoService proyectoActivo, UsuarioActual usuarioActual)
    {
        _apiClient = apiClient;
        _proyectoActivo = proyectoActivo;
        _usuarioActual = usuarioActual;
    }

    [HttpGet]
    [Authorize(Roles = Permisos.ImpedimentosVer)]
    public async Task<IActionResult> Index(string? estado, string? severidad, int? idResponsable)
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("Index", "Home");
        }

        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var impedimentosTask = _apiClient.ObtenerImpedimentosAsync(idProyecto.Value, estado, severidad, idResponsable);
        var miembrosTask = _apiClient.ObtenerDetalleProyectoAsync(idProyecto.Value);

        await Task.WhenAll(perfilTask, impedimentosTask, miembrosTask);

        var impedimentosRes = await impedimentosTask;
        if (!impedimentosRes.Exito)
        {
            TempData["Error"] = impedimentosRes.Error;
        }

        var miembrosRes = await miembrosTask;

        var vm = new ImpedimentosIndexViewModel
        {
            Impedimentos = impedimentosRes.Datos?.Impedimentos ?? new List<ImpedimentoItem>(),
            Indicadores = impedimentosRes.Datos?.Indicadores ?? new ImpedimentosIndicadoresItem(),
            MiembrosProyecto = miembrosRes.Datos?.Miembros ?? new List<ProyectoMiembroItem>(),
            EstadoFiltro = estado,
            SeveridadFiltro = severidad,
            ResponsableFiltro = idResponsable,
            PerfilActual = await perfilTask
        };

        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = Permisos.ImpedimentosVer)]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await ConstruirDetailsViewModelAsync(id, "admin");
        if (vm is null)
        {
            return RedirectToAction(nameof(Index));
        }

        return View(vm);
    }

    /// <summary>Entrega final: vista cliente del Desarrollador, lo que reportó y lo que tiene asignado.</summary>
    [HttpGet]
    [Authorize(Roles = Permisos.ImpedimentosVerPropios)]
    public async Task<IActionResult> Cliente()
    {
        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto is null)
        {
            return RedirectToAction("InicioCliente", "Home");
        }

        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var misImpedimentosTask = _apiClient.ObtenerMisImpedimentosAsync(idProyecto.Value);

        await Task.WhenAll(perfilTask, misImpedimentosTask);

        var res = await misImpedimentosTask;
        if (!res.Exito)
        {
            TempData["Error"] = res.Error;
        }

        var idActor = _usuarioActual.IdUsuario;
        var impedimentos = res.Datos ?? new List<ImpedimentoItem>();

        var vm = new ImpedimentosClienteViewModel
        {
            Reportados = impedimentos.Where(i => i.IdReportadoPor == idActor).ToList(),
            Asignados = impedimentos.Where(i => i.IdResponsable == idActor).ToList(),
            PerfilActual = await perfilTask
        };

        return View(vm);
    }

    /// <summary>Entrega final: detalle con comentarios desde la vista cliente del Desarrollador.</summary>
    [HttpGet]
    [Authorize(Roles = Permisos.ImpedimentosVerPropios)]
    public async Task<IActionResult> DetalleCliente(int id)
    {
        var vm = await ConstruirDetailsViewModelAsync(id, "cliente");
        if (vm is null)
        {
            return RedirectToAction(nameof(Cliente));
        }

        return View("DetalleCliente", vm);
    }

    private async Task<ImpedimentoDetailsViewModel?> ConstruirDetailsViewModelAsync(int id, string origen)
    {
        var perfilTask = _apiClient.ObtenerPerfilActivoAsync();
        var detalleTask = _apiClient.ObtenerImpedimentoDetalleAsync(id);

        await Task.WhenAll(perfilTask, detalleTask);

        var detalleRes = await detalleTask;
        if (!detalleRes.Exito || detalleRes.Datos is null)
        {
            TempData["Error"] = detalleRes.Error ?? "No se encontró el impedimento solicitado.";
            return null;
        }

        var impedimento = detalleRes.Datos.Impedimento;
        var miembrosRes = await _apiClient.ObtenerDetalleProyectoAsync(impedimento.IdProyecto);

        var idActor = _usuarioActual.IdUsuario;
        var puedeComentar = _usuarioActual.Rol == Permisos.ScrumMaster
            || impedimento.IdReportadoPor == idActor
            || impedimento.IdResponsable == idActor;

        return new ImpedimentoDetailsViewModel
        {
            Impedimento = impedimento,
            Seguimiento = detalleRes.Datos.Seguimiento,
            MiembrosProyecto = miembrosRes.Datos?.Miembros ?? new List<ProyectoMiembroItem>(),
            PerfilActual = await perfilTask,
            PuedeComentar = puedeComentar,
            Origen = origen
        };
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ImpedimentosGestionar)]
    public async Task<IActionResult> Reabrir(ReabrirImpedimentoViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Debe indicar el motivo para reabrir el impedimento.";
            return RedirectToAction(nameof(Details), new { id = modelo.IdImpedimento });
        }

        var resultado = await _apiClient.ReabrirImpedimentoAsync(modelo.IdImpedimento, modelo.Motivo);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Impedimento reabierto correctamente."
            : resultado.Error ?? "No fue posible reabrir el impedimento.";

        return RedirectToAction(nameof(Details), new { id = modelo.IdImpedimento });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ImpedimentosGestionar)]
    public async Task<IActionResult> Cancelar(CancelarImpedimentoViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Debe indicar el motivo para cancelar el impedimento.";
            return RedirectToAction(nameof(Details), new { id = modelo.IdImpedimento });
        }

        var resultado = await _apiClient.CancelarImpedimentoAsync(modelo.IdImpedimento, modelo.Motivo);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Impedimento cancelado correctamente."
            : resultado.Error ?? "No fue posible cancelar el impedimento.";

        return RedirectToAction(nameof(Details), new { id = modelo.IdImpedimento });
    }

    /// <summary>Entrega final: comentar no es por rol; la API valida que sea quien reportó, el
    /// responsable de atención o el Scrum Master, y devuelve 403 si no corresponde.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Permisos.ImpedimentosReportar)]
    public async Task<IActionResult> Comentar(ComentarImpedimentoViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "El comentario es obligatorio.";
            return RedirectToAction(modelo.Origen == "cliente" ? nameof(DetalleCliente) : nameof(Details), new { id = modelo.IdImpedimento });
        }

        var resultado = await _apiClient.ComentarImpedimentoAsync(modelo.IdImpedimento, modelo.Comentario, modelo.Evidencia);
        TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
            ? resultado.Datos?.Mensaje ?? "Comentario agregado correctamente."
            : resultado.Error ?? "No fue posible agregar el comentario.";

        return RedirectToAction(modelo.Origen == "cliente" ? nameof(DetalleCliente) : nameof(Details), new { id = modelo.IdImpedimento });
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
