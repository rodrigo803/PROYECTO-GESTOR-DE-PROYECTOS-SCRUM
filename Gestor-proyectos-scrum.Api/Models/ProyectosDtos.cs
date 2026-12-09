namespace Gestor_proyectos_scrum.Api.Models;

// DTOs de HU-03 (Gestión de Proyectos). Los nombres de propiedades coinciden a propósito
// con los Models/ViewModels del MVC (Gestor_proyectos_scrum.Models) para que
// ScrumApiClient pueda deserializar la respuesta directamente en ellos.

public class MiembroAvatarDto
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string Iniciales { get; set; } = string.Empty;
}

public class ProyectoListaItemDto
{
    public int IdProyecto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? ProductOwner { get; set; }
    public string? ScrumMaster { get; set; }
    public int CantidadMiembros { get; set; }
    public List<MiembroAvatarDto> Miembros { get; set; } = new();
    public decimal? Avance { get; set; }
}

public class ProyectoMetricasDto
{
    public int Total { get; set; }
    public int Activos { get; set; }
    public int Planificados { get; set; }
    public int Cerrados { get; set; }
}

public class UsuarioOpcionDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
}

public class ProyectoMiembroDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string RolProyecto { get; set; } = string.Empty;
    public DateTime FechaIngreso { get; set; }

    /// <summary>v3/fase 3: capacidad habitual por Sprint; solo tiene sentido para Desarrollador.</summary>
    public int CapacidadPuntosSprint { get; set; }
}

public class SprintResumenDto
{
    public int IdSprint { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = string.Empty;
}

public class ProyectoActivoResumenDto
{
    public int IdProyecto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? SprintActivoNombre { get; set; }
    public string? SprintActivoObjetivo { get; set; }
}

public class AuditoriaDto
{
    public string Usuario { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string? Detalle { get; set; }
    public DateTime Fecha { get; set; }
}

public class ProyectoDetalleDto
{
    public int IdProyecto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal? Avance { get; set; }
    public int CantidadSprints { get; set; }
    public int CantidadHistorias { get; set; }
    public int CantidadMiembros { get; set; }

    /// <summary>v3/fase 3: duración habitual de un Sprint de este proyecto (7 a 30 días).</summary>
    public int DuracionSprintDias { get; set; }

    public List<SprintResumenDto> Sprints { get; set; } = new();
    public List<ProyectoMiembroDto> Miembros { get; set; } = new();
    public List<AuditoriaDto> Historial { get; set; } = new();
    public List<UsuarioOpcionDto> UsuariosDisponibles { get; set; } = new();
}

/// <summary>Fase 3: capacidad del proyecto para un Sprint (desglose por desarrollador).</summary>
public class CapacidadDesarrolladorDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public int CapacidadPuntosSprint { get; set; }
}

public class CapacidadProyectoDto
{
    public int DuracionSprintDias { get; set; }
    public int CapacidadTotal { get; set; }
    public List<CapacidadDesarrolladorDto> Desarrolladores { get; set; } = new();
}

public class CapacidadMiembroItem
{
    public int IdUsuario { get; set; }
    public int CapacidadPuntosSprint { get; set; }
}

public class ActualizarCapacidadRequest
{
    public int DuracionSprintDias { get; set; }
    public List<CapacidadMiembroItem> Capacidades { get; set; } = new();
}

/// <summary>Fase 3: proyección de entrega del proyecto a partir del Backlog pendiente y la capacidad.</summary>
public class ProyeccionEntregaDto
{
    public int PuntosPendientes { get; set; }
    public int HistoriasSinEstimar { get; set; }
    public int CapacidadPorSprint { get; set; }
    public bool TieneCapacidad { get; set; }

    /// <summary>Null cuando no hay capacidad definida y todavía quedan puntos pendientes.</summary>
    public int? SprintsNecesarios { get; set; }
    public int? DuracionEstimadaDias { get; set; }
    public DateTime? FechaEstimadaEntrega { get; set; }

    // Fase 6: puntos completados del proyecto vs. total estimado, para la barra de progreso del Dashboard.
    public int PuntosCompletados { get; set; }
    public int PuntosEstimadosTotal { get; set; }
}

public class CrearActualizarProyectoRequest
{
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int? IdProductOwner { get; set; }
    public int? IdScrumMaster { get; set; }
    public List<int> IdsDevelopers { get; set; } = new();
}

public class AgregarMiembroRequest
{
    public int IdUsuario { get; set; }
    public string RolProyecto { get; set; } = string.Empty;
}

public class CambiarRolMiembroRequest
{
    public string NuevoRol { get; set; } = string.Empty;
}

public class ProyectoCierreResumenDto
{
    public int IdProyecto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public int CantidadSprints { get; set; }
    public int SprintsCerrados { get; set; }
    public string? SprintActivoNombre { get; set; }
    public int HistoriasPendientes { get; set; }
    public int ImpedimentosAbiertos { get; set; }
    public int CantidadMiembros { get; set; }
}

public class CerrarProyectoRequest
{
    public string? Motivo { get; set; }
    public string? Observaciones { get; set; }
}

public class ProyectoClienteItemDto
{
    public int IdProyecto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string MiRol { get; set; } = string.Empty;
    public string? ProductOwner { get; set; }
    public string? ScrumMaster { get; set; }
    public decimal? Avance { get; set; }
    public string? SprintActivoNombre { get; set; }
    public List<MiembroAvatarDto> Miembros { get; set; } = new();
}

public class ProyectoClienteDetalleDto
{
    public int IdProyecto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string? ProductOwner { get; set; }
    public string? ScrumMaster { get; set; }
    public decimal? Avance { get; set; }
    public string MiRol { get; set; } = string.Empty;
    public int IdUsuarioActual { get; set; }
    public List<SprintResumenDto> Sprints { get; set; } = new();
    public List<ProyectoMiembroDto> Miembros { get; set; } = new();
}
