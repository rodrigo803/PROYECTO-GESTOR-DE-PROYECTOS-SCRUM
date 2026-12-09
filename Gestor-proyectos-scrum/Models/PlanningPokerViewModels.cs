namespace Gestor_proyectos_scrum.Models;

// =========================================================================
// Fase 5b: PLANNING POKER
// =========================================================================

public class SesionPokerItem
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
    public string? Nota { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaCierre { get; set; }
}

public class RondaPokerItem
{
    public int Ronda { get; set; }
    public List<VotoPokerDetalleItem> Votos { get; set; } = new();
    public double? Minimo { get; set; }
    public double? Maximo { get; set; }
    public double? Promedio { get; set; }
    public int CantidadDesconocidos { get; set; }
    public bool Consenso { get; set; }
    public bool SugerirOtraRonda { get; set; }
}

public class VotoPokerResumenItem
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
}

public class VotoPokerDetalleItem
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
}

public class SesionPokerDetalleApiDto
{
    public SesionPokerItem Sesion { get; set; } = new();
    public List<VotoPokerResumenItem> QuienesVotaron { get; set; } = new();
    public List<VotoPokerDetalleItem> Votos { get; set; } = new();
    public double? Minimo { get; set; }
    public double? Maximo { get; set; }
    public double? Promedio { get; set; }
    public int CantidadDesconocidos { get; set; }
    public bool Consenso { get; set; }
    public bool SugerirOtraRonda { get; set; }
    public List<RondaPokerItem> Historial { get; set; } = new();
    public List<string> Participantes { get; set; } = new();
}

public class HistoriaElegiblePokerItem
{
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public int? EstimacionActual { get; set; }
}

public class PlanningPokerIndexViewModel
{
    public List<SesionPokerItem> Abiertas { get; set; } = new();
    public List<SesionPokerItem> Cerradas { get; set; } = new();
    public PerfilActivoViewModel PerfilActual { get; set; } = new();

    /// <summary>Entrega final: filtrando el acta desde una historia o una reunión vinculada.</summary>
    public int? IdHistoriaFiltro { get; set; }
    public int? IdReunionFiltro { get; set; }
    public string? EtiquetaFiltro { get; set; }
}

public class PlanningPokerDetailsViewModel
{
    public SesionPokerItem Sesion { get; set; } = new();
    public List<VotoPokerResumenItem> QuienesVotaron { get; set; } = new();
    public List<VotoPokerDetalleItem> Votos { get; set; } = new();
    public double? Minimo { get; set; }
    public double? Maximo { get; set; }
    public double? Promedio { get; set; }
    public int CantidadDesconocidos { get; set; }
    public bool Consenso { get; set; }
    public bool SugerirOtraRonda { get; set; }
    public List<RondaPokerItem> Historial { get; set; } = new();
    public List<string> Participantes { get; set; } = new();
    public PerfilActivoViewModel PerfilActual { get; set; } = new();
}

public class AbrirSesionPokerViewModel
{
    public int IdHistoria { get; set; }
    public int? IdReunion { get; set; }
    public List<HistoriaElegiblePokerItem> HistoriasElegibles { get; set; } = new();
    public List<ReunionItem> ReunionesDisponibles { get; set; } = new();
}
