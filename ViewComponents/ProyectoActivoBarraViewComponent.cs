using System.Security.Claims;
using Gestor_proyectos_scrum.Models;
using Gestor_proyectos_scrum.Services;
using Microsoft.AspNetCore.Mvc;

namespace Gestor_proyectos_scrum.ViewComponents;

/// <summary>HU-06: barra superior con el proyecto activo, su Sprint activo (con meta) y el enlace
/// para cambiar de proyecto. Se invoca desde _Layout y _LayoutCliente en cada pantalla.</summary>
public class ProyectoActivoBarraViewComponent : ViewComponent
{
    private readonly ScrumApiClient _apiClient;
    private readonly ProyectoActivoService _proyectoActivo;

    public ProyectoActivoBarraViewComponent(ScrumApiClient apiClient, ProyectoActivoService proyectoActivo)
    {
        _apiClient = apiClient;
        _proyectoActivo = proyectoActivo;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var rol = HttpContext.User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        if (rol == Permisos.Administrador)
        {
            // El Administrador no tiene proyectos propios (solo gestiona Usuarios): no hay nada que mostrar.
            return Content(string.Empty);
        }

        var modelo = new ProyectoActivoBarraViewModel
        {
            AccionElegirProyecto = Permisos.EsVistaCliente(rol) ? "InicioCliente" : "Index"
        };

        var idProyecto = _proyectoActivo.IdProyecto;
        if (idProyecto.HasValue)
        {
            var resultado = await _apiClient.ObtenerResumenProyectoActivoAsync(idProyecto.Value);
            if (resultado.Exito)
            {
                modelo.Resumen = resultado.Datos;
            }
            else
            {
                // El proyecto ya no existe o el usuario dejó de ser miembro: se limpia para que
                // las pantallas que lo exigen vuelvan a mandar al Dashboard a elegir uno válido.
                _proyectoActivo.Limpiar();
            }
        }

        return View(modelo);
    }
}

public class ProyectoActivoBarraViewModel
{
    public ProyectoActivoResumenViewModel? Resumen { get; set; }
    public string AccionElegirProyecto { get; set; } = "Index";
}
