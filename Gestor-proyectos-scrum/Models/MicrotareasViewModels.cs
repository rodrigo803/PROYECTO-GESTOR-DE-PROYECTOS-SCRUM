namespace Gestor_proyectos_scrum.Models;

// =========================================================================
// Fase 7 (Parte A): MICROTAREAS.
// =========================================================================

public class MicrotareaItem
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

public class MicrotareasTareaItem
{
    public List<MicrotareaItem> Microtareas { get; set; } = new();
    public decimal TotalHorasTarea { get; set; }
    public decimal TotalHorasHoy { get; set; }
}

public class NuevaMicrotareaViewModel
{
    public int IdTarea { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; } = DateTime.Today;
    public decimal Horas { get; set; }
}

public class EditarMicrotareaViewModel
{
    public int IdMicrotarea { get; set; }
    public int IdTarea { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public decimal Horas { get; set; }
}

public class ReportarImpedimentoClienteViewModel
{
    public int IdTarea { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public string Severidad { get; set; } = "Media";
}

/// <summary>Fase 7: detalle de UNA tarea propia para el Desarrollador ("Mis Tareas"),
/// con sus microtareas (crea/edita/elimina/completa) y sus impedimentos reportados.</summary>
public class DetalleTareaClienteViewModel
{
    public TareaItemViewModel Tarea { get; set; } = new();
    public MicrotareasTareaItem Microtareas { get; set; } = new();
    public List<ImpedimentoItem> Impedimentos { get; set; } = new();

    public NuevaMicrotareaViewModel NuevaMicrotarea { get; set; } = new();
    public ReportarImpedimentoClienteViewModel NuevoImpedimento { get; set; } = new();
}
