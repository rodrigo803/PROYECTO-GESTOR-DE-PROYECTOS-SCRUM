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

    /// <summary>Entrega final: evidencia resumida del Daily Scrum (solo reuniones Diaria).</summary>
    public List<EvidenciaDiariaDto> EvidenciaDiaria { get; set; } = new();

    /// <summary>Entrega final: historias del Sprint con su retroalimentación (solo reuniones Revisión).</summary>
    public List<HistoriaRevisionDto> HistoriasRevision { get; set; } = new();

    /// <summary>Entrega final: acuerdos de la reunión (responsable, fecha límite, cumplido).</summary>
    public List<AcuerdoReunionDto> Acuerdos { get; set; } = new();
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

    // Entrega final: creación con días recurrentes. Si DiasSemana viene vacío se crea una sola
    // reunión en Fecha; si trae códigos (L, K, M, J, V, S, D) se crea una reunión por cada día
    // marcado entre Fecha y FechaFin (ambas inclusive). Solo se usan al crear (POST), no al editar.
    public DateTime? FechaFin { get; set; }
    public List<string> DiasSemana { get; set; } = new();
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

// =========================================================================
// Entrega final: Daily Scrum (evidencia resumida), Sprint Review (retroalimentación)
// y Acuerdos de cada reunión.
// =========================================================================

public class EvidenciaDiariaDto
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

public class RegistrarEvidenciaDiariaRequest
{
    public string QueHizoAyer { get; set; } = string.Empty;
    public string QueHaraHoy { get; set; } = string.Empty;
    public string? Bloqueo { get; set; }
    public int? IdImpedimento { get; set; }
}

public class HistoriaRevisionDto
{
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public string? Resultado { get; set; }
    public string? Comentario { get; set; }
    public DateTime? Fecha { get; set; }
}

public class RetroalimentarHistoriaRequest
{
    public string Resultado { get; set; } = string.Empty;
    public string? Comentario { get; set; }
}

public class AcuerdoReunionDto
{
    public int IdAcuerdo { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public int IdResponsable { get; set; }
    public string ResponsableNombre { get; set; } = string.Empty;
    public DateTime FechaLimite { get; set; }
    public bool Cumplido { get; set; }
    public DateTime? FechaCumplimiento { get; set; }
}

public class CrearAcuerdoRequest
{
    public string Descripcion { get; set; } = string.Empty;
    public int IdResponsable { get; set; }
    public DateTime? FechaLimite { get; set; }
}
