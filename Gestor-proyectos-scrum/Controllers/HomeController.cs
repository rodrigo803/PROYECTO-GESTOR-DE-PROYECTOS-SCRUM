using Dapper;
using Gestor_proyectos_scrum.Data;
using Gestor_proyectos_scrum.Models;
using Gestor_proyectos_scrum.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Security.Claims;

namespace Gestor_proyectos_scrum.Controllers
{
    public class HomeController : Controller
    {
        private readonly ConexionDb _conexionDb;
        private readonly IWebHostEnvironment _entorno;
        private readonly ScrumApiClient _apiClient;
        private readonly ProyectoActivoService _proyectoActivo;

        public HomeController(
            ConexionDb conexionDb,
            IWebHostEnvironment entorno,
            ScrumApiClient apiClient,
            ProyectoActivoService proyectoActivo)
        {
            _conexionDb = conexionDb;
            _entorno = entorno;
            _apiClient = apiClient;
            _proyectoActivo = proyectoActivo;
        }

        // Entrega final: Desarrollador no gestiona el Dashboard administrativo, pero "/" cae aquí
        // por ser la ruta por defecto; en vez de Acceso denegado, se manda a su propio inicio.
        [Authorize(Roles = Permisos.DashboardAcceso + "," + Permisos.Desarrollador)]
        public async Task<IActionResult> Index(int? idSprint = null)
        {
            if (User.IsInRole(Permisos.Desarrollador))
            {
                return RedirectToAction(nameof(InicioCliente));
            }

            var modelo = await ConstruirSeleccionProyectoActivoAsync();
            modelo.IdSprintSeleccionado = idSprint;

            // Fase 3, Fase 8, HU-09 y HU-10: proyección, alertas, impedimentos asignados e indicadores del Dashboard.
            if (modelo.IdProyectoActivo.HasValue)
            {
                var idProyecto = modelo.IdProyectoActivo.Value;
                var tareaProyeccion = _apiClient.ObtenerProyeccionProyectoAsync(idProyecto);
                var tareaAlertas = _apiClient.ObtenerAlertasAsync(idProyecto);
                var tareaImpedimentos = _apiClient.ObtenerImpedimentosAsignadosAsync(idProyecto);
                var tareaDashboard = _apiClient.ObtenerDashboardProyectoAsync(idProyecto, idSprint);

                await Task.WhenAll(tareaProyeccion, tareaAlertas, tareaImpedimentos, tareaDashboard);

                modelo.Proyeccion = (await tareaProyeccion).Datos;
                modelo.Alertas = (await tareaAlertas).Datos;
                modelo.ImpedimentosAsignados = (await tareaImpedimentos).Datos ?? new List<ImpedimentoItem>();
                modelo.Dashboard = (await tareaDashboard).Datos;

                if (modelo.Dashboard?.SprintActual is not null)
                {
                    modelo.IdSprintSeleccionado = modelo.Dashboard.SprintActual.IdSprint;
                }
            }

            return View(modelo);
        }

        [Authorize(Roles = Permisos.VistaCliente)]
        public async Task<IActionResult> InicioCliente()
        {
            var modelo = await ConstruirSeleccionProyectoActivoAsync();

            // Fase 8: alertas propias del Desarrollador en el proyecto activo.
            if (modelo.IdProyectoActivo.HasValue)
            {
                modelo.Alertas = (await _apiClient.ObtenerAlertasAsync(modelo.IdProyectoActivo.Value)).Datos;
                modelo.ImpedimentosAsignados = (await _apiClient.ObtenerImpedimentosAsignadosAsync(modelo.IdProyectoActivo.Value)).Datos ?? new List<ImpedimentoItem>();
            }

            return View(modelo);
        }

        /// <summary>Fase 8: PO o SM editan los días de anticipación/impedimento sin resolver del proyecto activo.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Permisos.AlertasGestionar)]
        public async Task<IActionResult> EditarParametrosAlerta(EditarParametrosAlertaViewModel model)
        {
            var resultado = await _apiClient.EditarParametrosAlertaAsync(
                model.IdProyecto, model.DiasAnticipacionVencimiento, model.DiasImpedimentoSinResolver);

            TempData[resultado.Exito ? "Mensaje" : "Error"] = resultado.Exito
                ? "Parámetros de alerta actualizados correctamente."
                : resultado.Error ?? "No fue posible actualizar los parámetros de alerta.";

            return RedirectToAction(nameof(Index));
        }

        /// <summary>HU-06: el usuario elige con qué proyecto va a trabajar. Se guarda en la sesión
        /// (ProyectoActivoService) y en Usuarios.IdUltimoProyecto, para recordarlo entre sesiones.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Permisos.ProductOwner + "," + Permisos.ScrumMaster + "," + Permisos.Desarrollador)]
        public async Task<IActionResult> ElegirProyecto(int idProyecto, string? returnUrl)
        {
            var resultado = await _apiClient.EstablecerUltimoProyectoAsync(idProyecto);
            if (!resultado.Exito)
            {
                TempData["Error"] = resultado.Error ?? "No se pudo establecer el proyecto activo.";
            }
            else
            {
                _proyectoActivo.Establecer(idProyecto);
                TempData["Mensaje"] = "Proyecto activo actualizado.";
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            var rol = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
            return Permisos.EsVistaCliente(rol)
                ? RedirectToAction(nameof(InicioCliente))
                : RedirectToAction(nameof(Index));
        }

        private async Task<SeleccionProyectoActivoViewModel> ConstruirSeleccionProyectoActivoAsync()
        {
            var resultado = await _apiClient.ObtenerProyectosClienteAsync();
            return new SeleccionProyectoActivoViewModel
            {
                Proyectos = resultado.Datos ?? new List<ProyectoClienteItem>(),
                IdProyectoActivo = _proyectoActivo.IdProyecto,
                Error = resultado.Exito ? null : resultado.Error
            };
        }

        /// <summary>
        /// Diagnóstico de la conexión a la base de datos. Solo disponible en Development.
        /// </summary>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> EstadoBd()
        {
            if (!_entorno.IsDevelopment())
            {
                return NotFound();
            }

            var modelo = new EstadoBdViewModel();

            try
            {
                using var conexion = await _conexionDb.CrearConexionAbiertaAsync();
                modelo.Conectado = true;

                modelo.Tablas = await conexion.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM information_schema.tables " +
                    "WHERE table_schema = DATABASE() AND table_type = 'BASE TABLE';");

                modelo.Vistas = await conexion.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM information_schema.views WHERE table_schema = DATABASE();");

                modelo.Triggers = await conexion.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM information_schema.triggers WHERE trigger_schema = DATABASE();");

                modelo.RegistrosProyectos = await conexion.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM Proyectos;");
            }
            catch (Exception ex)
            {
                modelo.Conectado = false;
                modelo.Error = ex.Message;
            }

            return View(modelo);
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
