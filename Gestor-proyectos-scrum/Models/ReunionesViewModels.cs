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

public class EvidenciaDiariaItem
{
    public int IdEvidencia { get; set; }
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string QueHizoAyer { get; set; } = string.Empty;
    public string QueHaraHoy { get; set; } = string.Empty;
    public string? Bloqueo { get; set; }
    public int? IdImpedimento { get; set; }
    public DateTime Fecha { get; set; }
}

public class HistoriaRevisionItem
{
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public string? Resultado { get; set; }
    public string? Comentario { get; set; }
    public DateTime? Fecha { get; set; }
}

public class AcuerdoReunionItem
{
    public int IdAcuerdo { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public int IdResponsable { get; set; }
    public string ResponsableNombre { get; set; } = string.Empty;
    public DateTime FechaLimite { get; set; }
    public bool Cumplido { get; set; }
    public DateTime? FechaCumplimiento { get; set; }
}

public class ReunionDetalleApiDto
{
    public ReunionItem Reunion { get; set; } = new();
    public List<ParticipanteReunionItem> Participantes { get; set; } = new();
    public List<ImpedimentoResumenItem> ImpedimentosLlevarAReunion { get; set; } = new();
    public List<EvidenciaDiariaItem> EvidenciaDiaria { get; set; } = new();
    public List<HistoriaRevisionItem> HistoriasRevision { get; set; } = new();
    public List<AcuerdoReunionItem> Acuerdos { get; set; } = new();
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

    /// <summary>Entrega final: evidencia resumida del Daily Scrum (solo reuniones Diaria).</summary>
    public List<EvidenciaDiariaItem> EvidenciaDiaria { get; set; } = new();

    /// <summary>Entrega final: retroalimentación por historia del Sprint (solo reuniones Revisión).</summary>
    public List<HistoriaRevisionItem> HistoriasRevision { get; set; } = new();

    /// <summary>Entrega final: historias sin estimar, para abrir Planning Poker (solo Refinamiento).</summary>
    public List<HistoriaElegiblePokerItem> HistoriasSinEstimar { get; set; } = new();

    /// <summary>Entrega final: acuerdos de la reunión.</summary>
    public List<AcuerdoReunionItem> Acuerdos { get; set; } = new();

    /// <summary>Entrega final: miembros del proyecto, para elegir Responsable al crear un acuerdo
    /// (la reunión puede no tener participantes registrados).</summary>
    public List<ProyectoMiembroItem> MiembrosProyecto { get; set; } = new();

    /// <summary>Entrega final: tareas propias del Desarrollador actual, para vincular un impedimento desde el Daily.</summary>
    public List<TareaItemViewModel> MisTareas { get; set; } = new();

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

    // Entrega final: creación con días recurrentes (solo se usan al crear, no al editar).
    [DataType(DataType.Date)]
    public DateTime? FechaFin { get; set; }
    public List<string> DiasSemana { get; set; } = new();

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

public class RegistrarEvidenciaDiariaViewModel
{
    public int IdReunion { get; set; }

    [Required(ErrorMessage = "Debe indicar qué hizo ayer.")]
    [StringLength(300, ErrorMessage = "No debe superar los 300 caracteres.")]
    [Display(Name = "Qué hizo ayer")]
    public string QueHizoAyer { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe indicar qué hará hoy.")]
    [StringLength(300, ErrorMessage = "No debe superar los 300 caracteres.")]
    [Display(Name = "Qué hará hoy")]
    public string QueHaraHoy { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "No debe superar los 300 caracteres.")]
    [Display(Name = "Qué lo bloquea")]
    public string? Bloqueo { get; set; }

    public bool CrearImpedimento { get; set; }
    public int? IdTareaImpedimento { get; set; }
    public string? SeveridadImpedimento { get; set; }
}

public class RetroalimentarHistoriaViewModel
{
    public int IdReunion { get; set; }
    public int IdHistoria { get; set; }

    [Required]
    public string Resultado { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "El comentario no debe superar los 500 caracteres.")]
    public string? Comentario { get; set; }
}

public class CrearAcuerdoViewModel
{
    public int IdReunion { get; set; }

    [Required(ErrorMessage = "Debe indicar la descripción del acuerdo.")]
    [StringLength(300, ErrorMessage = "No debe superar los 300 caracteres.")]
    public string Descripcion { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe indicar el responsable.")]
    [Display(Name = "Responsable")]
    public int IdResponsable { get; set; }

    [Required(ErrorMessage = "Debe indicar la fecha límite.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha límite")]
    public DateTime? FechaLimite { get; set; }
}
