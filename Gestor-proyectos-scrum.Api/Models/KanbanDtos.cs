namespace Gestor_proyectos_scrum.Api.Models;

// Tareas planificadas directamente en las historias (antes de vincularlas a un Sprint).
public class TareaBacklogDto
{
    public int IdTarea { get; set; }
    public int IdHistoria { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int? IdResponsable { get; set; }
    public string? ResponsableNombre { get; set; }
    public int PuntosEstimados { get; set; } = 1;
    public string Estado { get; set; } = "Pendiente";
}

public class GuardarTareaBacklogDto
{
    public int IdTarea { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int? IdResponsable { get; set; }
    public int PuntosEstimados { get; set; } = 1;
}

public class ResponsableKanbanDto
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class KanbanItemDto : TareaBacklogDto
{
    public int IdProyecto { get; set; }
    public string CodigoHistoria { get; set; } = string.Empty;
    public string Como { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public string Para { get; set; } = string.Empty;
    public string Prioridad { get; set; } = string.Empty;
    public string EstadoHistoria { get; set; } = string.Empty;
    public int EstimacionHistoria { get; set; }
    public string? CriteriosTexto { get; set; }
    public int TotalTareas { get; set; }
    public int TareasFinalizadas { get; set; }
    public int PuntosRestantes { get; set; }
    public bool EsHistoriaSinTareas { get; set; }
}

public record CambiarEstadoKanbanRequest(string Estado, int IdProyectoActivo);
public record AsignarTareaKanbanRequest(int? IdResponsable, int IdProyectoActivo);
