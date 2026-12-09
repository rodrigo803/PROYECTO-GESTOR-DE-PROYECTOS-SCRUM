namespace Gestor_proyectos_scrum.Models;

/// <summary>Sprint Planificado o Activo de un proyecto, para el select de Planificacion/Index.</summary>
public class SprintOpcion
{
    public int IdSprint { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;

    /// <summary>Entrega final: fechas del Sprint, para que Reuniones/Create proponga por
    /// defecto el rango de la recurrencia cuando se elige un Sprint.</summary>
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
}
