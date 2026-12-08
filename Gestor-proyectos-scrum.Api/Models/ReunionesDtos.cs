namespace Gestor_proyectos_scrum.Api.Models;

// =========================================================================
// Fase 5a: REUNIONES Y APROBACIÓN DE CRITERIOS
// =========================================================================

public class ReunionDto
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
}

public class ParticipanteReunionDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? RolProyecto { get; set; }
    public bool Asistio { get; set; }
}

public class ReunionImpedimentoResumenDto
{
    public int IdImpedimento { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Severidad { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class ReunionDetalleDto
{
    public ReunionDto Reunion { get; set; } = new();
    public List<ParticipanteReunionDto> Participantes { get; set; } = new();
    public List<ReunionImpedimentoResumenDto> ImpedimentosLlevarAReunion { get; set; } = new();
}

public class GuardarReunionRequest
{
    public int IdProyecto { get; set; }
    public int? IdSprint { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public DateTime? Fecha { get; set; }
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
    public string? Notas { get; set; }
    public List<int> ParticipantesIds { get; set; } = new();
}

public class AsistenciaRequest
{
    public int IdUsuario { get; set; }
    public bool Asistio { get; set; }
}

public class RealizarReunionRequest
{
    public string? Notas { get; set; }
    public List<AsistenciaRequest> Asistencia { get; set; } = new();
}

public class CriterioPendienteDto
{
    public int IdCriterio { get; set; }
    public int IdHistoria { get; set; }
    public string HistoriaCodigo { get; set; } = string.Empty;
    public string HistoriaQuiero { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class DecidirCriterioRequest
{
    public string? Comentario { get; set; }
}
