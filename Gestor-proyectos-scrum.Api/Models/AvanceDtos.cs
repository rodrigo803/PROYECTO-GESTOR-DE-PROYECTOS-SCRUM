namespace Gestor_proyectos_scrum.Api.Models;

// =========================================================================
// Fase 6 (Parte B): AVANCE DEL SPRINT, solo lectura para Product Owner y Scrum Master.
// Usa vw_AvanceSprint / vw_AvanceHistoria para el avance ponderado por esfuerzo de tareas,
// y calcula aparte los puntos comprometidos vs. completados (por Estimacion de la historia).
// =========================================================================

public class AvanceSprintDto
{
    public int IdSprint { get; set; }
    public string NombreSprint { get; set; } = string.Empty;
    public string EstadoSprint { get; set; } = string.Empty;
    public int CapacidadPuntos { get; set; }
    public int PuntosComprometidos { get; set; }
    public int PuntosCompletados { get; set; }
    public int TotalTareas { get; set; }
    public int TareasPendientes { get; set; }
    public int TareasEnProgreso { get; set; }
    public int TareasEnRevision { get; set; }
    public int TareasFinalizadas { get; set; }
    public double AvancePonderado { get; set; }
    public List<AvanceHistoriaDto> Historias { get; set; } = new();
}

public class AvanceHistoriaDto
{
    public int IdSprintHistoria { get; set; }
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public string Resultado { get; set; } = string.Empty;
    public int? Estimacion { get; set; }
    public int TotalTareas { get; set; }
    public double AvancePonderado { get; set; }
    public List<AvanceTareaResumenDto> Tareas { get; set; } = new();
}

public class AvanceTareaResumenDto
{
    public int IdTarea { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int PorcentajeAvance { get; set; }
    public string? ResponsableNombre { get; set; }
}
