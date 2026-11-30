namespace Gestor_proyectos_scrum.Api.Models;

// =========================================================================
// HU-09 (Fase 4a): IMPEDIMENTOS
// =========================================================================

public class ImpedimentoDto
{
    public int IdImpedimento { get; set; }
    public int IdSprint { get; set; }
    public string SprintNombre { get; set; } = string.Empty;
    public int IdProyecto { get; set; }
    public string ProyectoCodigo { get; set; } = string.Empty;
    public int? IdHistoria { get; set; }
    public string? HistoriaCodigo { get; set; }
    public int? IdTarea { get; set; }
    public string? TareaTitulo { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Severidad { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int IdReportadoPor { get; set; }
    public string ReportadoPorNombre { get; set; } = string.Empty;
    public int? IdResponsable { get; set; }
    public string? ResponsableNombre { get; set; }
    public DateTime FechaReporte { get; set; }
    public string? CausaRaiz { get; set; }
    public string? Solucion { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public bool LlevarAReunion { get; set; }

    /// <summary>Días desde que se reportó hasta hoy (o hasta que se resolvió, si ya está Resuelto).</summary>
    public int DiasAbierto { get; set; }

    /// <summary>true si sigue sin resolver y superó DiasImpedimentoSinResolver de ParametrosAlerta.</summary>
    public bool SuperaAlerta { get; set; }
}

public class SeguimientoImpedimentoDto
{
    public int IdSeguimiento { get; set; }
    public int IdImpedimento { get; set; }
    public int IdUsuario { get; set; }
    public string UsuarioNombre { get; set; } = string.Empty;
    public string Comentario { get; set; } = string.Empty;
    public string? EstadoNuevo { get; set; }
    public DateTime Fecha { get; set; }
}

public class ImpedimentoDetalleDto
{
    public ImpedimentoDto Impedimento { get; set; } = new();
    public List<SeguimientoImpedimentoDto> Seguimiento { get; set; } = new();
}

public class CrearImpedimentoRequest
{
    public int IdProyecto { get; set; }
    public int? IdHistoria { get; set; }
    public int? IdTarea { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Severidad { get; set; } = string.Empty;
}

public class CambiarSeveridadImpedimentoRequest
{
    public string Severidad { get; set; } = string.Empty;
}

public class AsignarResponsableImpedimentoRequest
{
    public int IdResponsable { get; set; }
}

public class MarcarLlevarAReunionImpedimentoRequest
{
    public bool LlevarAReunion { get; set; }
}

public class ResolverImpedimentoRequest
{
    public string CausaRaiz { get; set; } = string.Empty;
    public string Solucion { get; set; } = string.Empty;
    public string? Comentario { get; set; }
}
