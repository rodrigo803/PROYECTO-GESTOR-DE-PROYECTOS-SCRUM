namespace Gestor_proyectos_scrum.Api.Models;

// =========================================================================
// Fase 5b: PLANNING POKER
// =========================================================================

public class SesionPokerDto
{
    public int IdSesionPoker { get; set; }
    public int IdHistoria { get; set; }
    public string HistoriaCodigo { get; set; } = string.Empty;
    public string HistoriaQuiero { get; set; } = string.Empty;
    public int IdProyecto { get; set; }
    public string ProyectoCodigo { get; set; } = string.Empty;
    public int IdModerador { get; set; }
    public string ModeradorNombre { get; set; } = string.Empty;
    public int? IdReunion { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int RondaActual { get; set; }
    public bool Revelada { get; set; }
    public int? EstimacionFinal { get; set; }

    /// <summary>Entrega final: justificación obligatoria al cerrar con la estimación final.</summary>
    public string? Nota { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaCierre { get; set; }
}

/// <summary>Entrega final: resumen de una ronda ya cerrada (revelada), para el historial del acta.</summary>
public class RondaPokerDto
{
    public int Ronda { get; set; }
    public List<VotoPokerDetalleDto> Votos { get; set; } = new();
    public double? Minimo { get; set; }
    public double? Maximo { get; set; }
    public double? Promedio { get; set; }
    public int CantidadDesconocidos { get; set; }
    public bool Consenso { get; set; }
    public bool SugerirOtraRonda { get; set; }
}

public class VotoPokerResumenDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
}

public class VotoPokerDetalleDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
}

public class SesionPokerDetalleDto
{
    public SesionPokerDto Sesion { get; set; } = new();
    public List<VotoPokerResumenDto> QuienesVotaron { get; set; } = new();
    public List<VotoPokerDetalleDto> Votos { get; set; } = new();
    public double? Minimo { get; set; }
    public double? Maximo { get; set; }
    public double? Promedio { get; set; }
    public int CantidadDesconocidos { get; set; }
    public bool Consenso { get; set; }
    public bool SugerirOtraRonda { get; set; }

    /// <summary>Entrega final: rondas anteriores ya reveladas, para el acta de la sesión.</summary>
    public List<RondaPokerDto> Historial { get; set; } = new();

    /// <summary>Entrega final: nombres de quienes votaron en al menos una ronda.</summary>
    public List<string> Participantes { get; set; } = new();
}

public class HistoriaElegiblePokerDto
{
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public int? EstimacionActual { get; set; }
}

public class AbrirSesionPokerRequest
{
    public int IdHistoria { get; set; }
    public int? IdReunion { get; set; }
}

public class VotarPokerRequest
{
    public string Valor { get; set; } = string.Empty;
}

public class CerrarSesionPokerRequest
{
    public int EstimacionFinal { get; set; }
    public string Nota { get; set; } = string.Empty;
}
