using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Gestor_proyectos_scrum.Services;

/// <summary>
/// Usuario autenticado de la sesión actual. Lee IdUsuario, Nombre y Rol de los claims
/// de la cookie de autenticación que abre AccesoController tras validar la contraseña
/// contra la Api (HU-01). Con [Authorize] global en el MVC, cualquier acción que se
/// ejecute (salvo Acceso) ya tiene un usuario autenticado detrás de estos claims.
/// </summary>
public class UsuarioActual
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UsuarioActual(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Usuario => _httpContextAccessor.HttpContext?.User;

    public int IdUsuario =>
        int.TryParse(Usuario?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public string Nombre => Usuario?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    public string Rol => Usuario?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    public bool EsVistaAdministrativa => Permisos.EsVistaAdministrativa(Rol);

    public bool EsVistaCliente => Permisos.EsVistaCliente(Rol);

    public bool PuedeGestionarProyectos() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.ProyectosGestionar);

    /// <summary>Fase 3: capacidad de Sprint y duración; a diferencia de PuedeGestionarProyectos, el SM también puede.</summary>
    public bool PuedeEditarCapacidad() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.ProyectosCapacidad);

    public bool PuedeGestionarBacklog() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.BacklogGestionar);

    public bool PuedeGestionarSprints() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.SprintsGestionar);

    public bool PuedeGestionarTareas() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.TareasGestionar);

    public bool PuedePlanificarSprint() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.PlanificacionPlanificar);

    public bool PuedeAprobarHistorias() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.PlanificacionAprobar);

    /// <summary>Fase 4a: priorizar, asignar responsable, marcar "llevar a reunión" y resolver impedimentos.</summary>
    public bool PuedeGestionarImpedimentos() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.ImpedimentosGestionar);

    /// <summary>Fase 5a: crear, editar, cancelar reuniones y registrar asistencia.</summary>
    public bool PuedeGestionarReuniones() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.ReunionesGestionar);

    /// <summary>Fase 5a: aprobar o rechazar criterios de aceptación en una reunión de Refinamiento.</summary>
    public bool PuedeAprobarCriterios() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.CriteriosAprobar);

    /// <summary>Fase 5b: abrir una sesión de Planning Poker y moderarla (revelar, nueva ronda, cerrar).</summary>
    public bool PuedeModerarPlanningPoker() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.PlanningPokerModerar);

    /// <summary>Fase 5b: votar en una sesión de Planning Poker (SM y Desarrollador; el PO no vota).</summary>
    public bool PuedeVotarPlanningPoker() => Permisos.TieneUnoDeLosRoles(Rol, Permisos.PlanningPokerVotar);
}
