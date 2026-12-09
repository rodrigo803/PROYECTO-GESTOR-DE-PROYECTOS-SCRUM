using System.ComponentModel.DataAnnotations;

namespace Gestor_proyectos_scrum.Models;

// =========================================================================
// Fase 5a: REUNIONES Y APROBACIÓN DE CRITERIOS
// =========================================================================

public class ReunionItem
{
    public int IdReunion { get; set; }
    public int IdProyecto { get; set; }
    public string ProyectoCodigo { get; set; } = string.Empty;
    public int? IdSprint { get; set; }
    public string? SprintNombre { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? Notas { get; set; }
    public int CantidadParticipantes { get; set; }

    public DateTime FechaHoraFin => Fecha.Date + HoraFin;
    public bool EsFutura => Estado == "Programada" && FechaHoraFin >= DateTime.Now;
}

public class ParticipanteReunionItem
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? RolProyecto { get; set; }
    public bool Asistio { get; set; }
}

public class ImpedimentoResumenItem
{
    public int IdImpedimento { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Severidad { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class ReunionDetalleApiDto
{
    public ReunionItem Reunion { get; set; } = new();
    public List<ParticipanteReunionItem> Participantes { get; set; } = new();
    public List<ImpedimentoResumenItem> ImpedimentosLlevarAReunion { get; set; } = new();
}

public class ReunionesIndexViewModel
{
    public List<ReunionItem> Proximas { get; set; } = new();
    public List<ReunionItem> Pasadas { get; set; } = new();
    public PerfilActivoViewModel PerfilActual { get; set; } = new();
}

public class CriterioPendienteItem
{
    public int IdCriterio { get; set; }
    public int IdHistoria { get; set; }
    public string HistoriaCodigo { get; set; } = string.Empty;
    public string HistoriaQuiero { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class ReunionDetailsViewModel
{
    public ReunionItem Reunion { get; set; } = new();
    public List<ParticipanteReunionItem> Participantes { get; set; } = new();
    public List<ImpedimentoResumenItem> ImpedimentosLlevarAReunion { get; set; } = new();
    public List<CriterioPendienteItem> CriteriosPendientes { get; set; } = new();

    /// <summary>Entrega final: sesiones de Planning Poker vinculadas a esta reunión.</summary>
    public List<SesionPokerItem> SesionesPoker { get; set; } = new();
    public PerfilActivoViewModel PerfilActual { get; set; } = new();
}

public class GuardarReunionViewModel
{
    public int? IdReunion { get; set; }
    public int IdProyecto { get; set; }

    [Required(ErrorMessage = "Debe indicar el tipo de reunión.")]
    public string Tipo { get; set; } = "Diaria";

    public int? IdSprint { get; set; }

    [Required(ErrorMessage = "La fecha es obligatoria.")]
    [DataType(DataType.Date)]
    public DateTime? Fecha { get; set; }

    [Required(ErrorMessage = "La hora de inicio es obligatoria.")]
    [Display(Name = "Hora de inicio")]
    public string? HoraInicio { get; set; }

    [Required(ErrorMessage = "La hora de fin es obligatoria.")]
    [Display(Name = "Hora de fin")]
    public string? HoraFin { get; set; }

    [StringLength(500, ErrorMessage = "Las notas no deben superar los 500 caracteres.")]
    public string? Notas { get; set; }

    public List<int> ParticipantesIds { get; set; } = new();

    public List<SprintOpcion> SprintsDisponibles { get; set; } = new();
    public List<ProyectoMiembroItem> MiembrosDisponibles { get; set; } = new();
}

public class AsistenciaItem
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public bool Asistio { get; set; }
}

public class RealizarReunionViewModel
{
    public int IdReunion { get; set; }

    [StringLength(500, ErrorMessage = "Las notas no deben superar los 500 caracteres.")]
    public string? Notas { get; set; }

    public List<AsistenciaItem> Asistencia { get; set; } = new();
}
