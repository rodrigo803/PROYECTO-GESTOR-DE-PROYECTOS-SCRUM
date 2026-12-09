using System.ComponentModel.DataAnnotations;

namespace Gestor_proyectos_scrum.Models;

/// <summary>Fase 3: capacidad del proyecto para un Sprint (desglose por desarrollador). Espejo de
/// CapacidadProyectoDto de la Api para que ScrumApiClient deserialice directo.</summary>
public class CapacidadProyectoViewModel
{
    public int DuracionSprintDias { get; set; }
    public int CapacidadTotal { get; set; }
    public List<CapacidadDesarrolladorItem> Desarrolladores { get; set; } = new();
}

public class CapacidadDesarrolladorItem
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public int CapacidadPuntosSprint { get; set; }
}

/// <summary>Formulario de Proyectos/Detalle para editar duración de Sprint y capacidad por desarrollador.</summary>
public class EditarCapacidadViewModel
{
    public int IdProyecto { get; set; }

    [Required(ErrorMessage = "La duración del Sprint es obligatoria.")]
    [Range(7, 30, ErrorMessage = "La duración del Sprint debe estar entre 7 y 30 días.")]
    [Display(Name = "Duración de un Sprint (días)")]
    public int DuracionSprintDias { get; set; } = 14;

    public List<CapacidadMiembroCampo> Capacidades { get; set; } = new();
}

public class CapacidadMiembroCampo
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "La capacidad en puntos no puede ser negativa.")]
    public int CapacidadPuntosSprint { get; set; }
}

/// <summary>Fase 3: proyección de entrega, mostrada en el Dashboard y en Planificación. Espejo de
/// ProyeccionEntregaDto de la Api.</summary>
public class ProyeccionEntregaViewModel
{
    public int PuntosPendientes { get; set; }
    public int HistoriasSinEstimar { get; set; }
    public int CapacidadPorSprint { get; set; }
    public bool TieneCapacidad { get; set; }
    public int? SprintsNecesarios { get; set; }
    public int? DuracionEstimadaDias { get; set; }
    public DateTime? FechaEstimadaEntrega { get; set; }

    // Fase 6: puntos completados del proyecto vs. total estimado, para la barra de progreso del Dashboard.
    public int PuntosCompletados { get; set; }
    public int PuntosEstimadosTotal { get; set; }

    public int PorcentajeCompletado => PuntosEstimadosTotal > 0 ? (int)Math.Round(PuntosCompletados * 100.0 / PuntosEstimadosTotal) : 0;
}
