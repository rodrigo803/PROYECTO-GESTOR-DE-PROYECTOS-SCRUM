namespace Gestor_proyectos_scrum.Api.Models;

// =========================================================================
// Fase 7 (Parte A): MICROTAREAS. El Desarrollador divide su propia tarea en
// microtareas con horas; el SM las ve de solo lectura en el detalle administrativo.
// =========================================================================

public class MicrotareaDto
{
    public int IdMicrotarea { get; set; }
    public int IdTarea { get; set; }
    public int IdUsuario { get; set; }
    public string UsuarioNombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public decimal Horas { get; set; }
    public bool Completada { get; set; }
}

public class MicrotareasTareaDto
{
    public List<MicrotareaDto> Microtareas { get; set; } = new();
    public decimal TotalHorasTarea { get; set; }

    /// <summary>Horas registradas HOY por el responsable de la tarea, sumando todas sus tareas.</summary>
    public decimal TotalHorasHoy { get; set; }
}

public class CrearMicrotareaRequest
{
    public string Descripcion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public decimal Horas { get; set; }
}

public class EditarMicrotareaRequest
{
    public string Descripcion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public decimal Horas { get; set; }
}
