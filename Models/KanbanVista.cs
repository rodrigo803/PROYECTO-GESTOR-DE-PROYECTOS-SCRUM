namespace Gestor_proyectos_scrum.Models;

public class TareaBacklogVista
{
    public int IdTarea { get; set; }
    public int IdHistoria { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int? IdResponsable { get; set; }
    public string? ResponsableNombre { get; set; }
    public int PuntosEstimados { get; set; }
    public string Estado { get; set; } = "Pendiente";
}

public class ResponsableKanbanVista
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class KanbanItemVista : TareaBacklogVista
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

public class KanbanVista
{
    public int ProyectoId { get; set; }
    public int IdUsuarioActual { get; set; }
    public bool PuedeAsignar { get; set; }
    public List<KanbanItemVista> Tareas { get; set; } = new();
    public List<ResponsableKanbanVista> Responsables { get; set; } = new();
}
