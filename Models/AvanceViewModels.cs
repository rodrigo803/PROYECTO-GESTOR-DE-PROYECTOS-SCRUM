namespace Gestor_proyectos_scrum.Models;

// =========================================================================
// Fase 6 (Parte B): AVANCE DEL SPRINT, solo lectura para Product Owner y Scrum Master.
// =========================================================================

public class AvanceSprintItem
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
    public List<AvanceHistoriaItem> Historias { get; set; } = new();

    public int PorcentajePuntos => PuntosComprometidos > 0 ? (int)Math.Round(PuntosCompletados * 100.0 / PuntosComprometidos) : 0;
}

public class AvanceHistoriaItem
{
    public int IdSprintHistoria { get; set; }
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public string Resultado { get; set; } = string.Empty;
    public int? Estimacion { get; set; }
    public int TotalTareas { get; set; }
    public double AvancePonderado { get; set; }
    public List<AvanceTareaItem> Tareas { get; set; } = new();
}

public class AvanceTareaItem
{
    public int IdTarea { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int PorcentajeAvance { get; set; }
    public string? ResponsableNombre { get; set; }
}

public class AvanceIndexViewModel
{
    public int IdProyecto { get; set; }
    public List<SprintOpcion> Sprints { get; set; } = new();
    public int? IdSprint { get; set; }
    public AvanceSprintItem? Avance { get; set; }
}
