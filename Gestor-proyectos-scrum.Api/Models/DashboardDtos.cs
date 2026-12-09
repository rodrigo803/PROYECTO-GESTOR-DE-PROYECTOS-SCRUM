namespace Gestor_proyectos_scrum.Api.Models;

// =========================================================================
// HU-10: DASHBOARD E INDICADORES
// =========================================================================

public class DashboardResumenDto
{
    // Contexto del proyecto activo
    public int IdProyecto { get; set; }
    public string ProyectoCodigo { get; set; } = string.Empty;
    public string ProyectoNombre { get; set; } = string.Empty;
    public string ProyectoDescripcion { get; set; } = string.Empty;
    public string ProyectoEstado { get; set; } = string.Empty;
    public DateTime ProyectoFechaInicio { get; set; }
    public DateTime ProyectoFechaFin { get; set; }
    public int DuracionSprintDias { get; set; }
    public string? ProductOwnerNombre { get; set; }
    public string? ScrumMasterNombre { get; set; }

    // Selector de Sprints del proyecto
    public List<DashboardSprintOpcionDto> SprintsProyecto { get; set; } = new();

    // Sprint actualmente analizado en el Dashboard
    public DashboardSprintActualDto? SprintActual { get; set; }

    // KPIs globales de salud del proyecto
    public DashboardSaludProyectoDto SaludProyecto { get; set; } = new();

    // Series para gráficos Chart.js
    public List<BurndownPuntoDto> Burndown { get; set; } = new();
    public List<AvanceSemanalPuntoDto> AvanceSemanal { get; set; } = new();
    public List<VelocidadSprintDto> VelocidadHistorica { get; set; } = new();

    // Tablas y paneles de detalle del Sprint y del Proyecto
    public List<DashboardHistoriaAvanceDto> AvanceHistorias { get; set; } = new();
    public List<AlertaTareaDashboardDto> TareasEnRiesgo { get; set; } = new();
    public List<DashboardCargaDesarrolladorDto> CargaDesarrolladores { get; set; } = new();
    public List<DashboardCheckpointRecienteDto> UltimosCheckpoints { get; set; } = new();
    public List<DashboardReunionResumenDto> ProximasReuniones { get; set; } = new();
}

public class DashboardSprintOpcionDto
{
    public int IdSprint { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
}

public class DashboardSprintActualDto
{
    public int IdSprint { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Objetivo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public int DiasTotales { get; set; }
    public int DiasTranscurridos { get; set; }
    public int DiasRestantes { get; set; }

    public int CapacidadPuntos { get; set; }
    public int PuntosComprometidos { get; set; }
    public int PuntosCompletados { get; set; }

    public int TotalHistorias { get; set; }
    public int HistoriasTerminadas { get; set; }
    public int HistoriasComprometidas { get; set; }

    public int TotalTareas { get; set; }
    public int TareasPendientes { get; set; }
    public int TareasEnProgreso { get; set; }
    public int TareasEnRevision { get; set; }
    public int TareasFinalizadas { get; set; }

    public decimal AvancePonderado { get; set; }
    public decimal AvanceSimple { get; set; }
    public decimal HorasEstimadas { get; set; }
    public decimal HorasReales { get; set; }
}

public class DashboardSaludProyectoDto
{
    public int SprintsTotales { get; set; }
    public int SprintsActivos { get; set; }
    public int SprintsPlanificados { get; set; }
    public int SprintsCerrados { get; set; }
    public decimal VelocidadPromedio { get; set; }

    public int TotalDesarrolladores { get; set; }
    public int CapacidadEquipoSprint { get; set; }

    public int TotalHistoriasBacklog { get; set; }
    public int HistoriasPrioridadAlta { get; set; }
    public int HistoriasTerminadasProyecto { get; set; }
    public int HistoriasEnSprint { get; set; }
    public int HistoriasListas { get; set; }
    public int HistoriasPendientes { get; set; }
    public int HistoriasSinEstimar { get; set; }

    public int CriteriosTotales { get; set; }
    public int CriteriosAprobados { get; set; }
    public int CriteriosPendientes { get; set; }
    public int CriteriosRechazados { get; set; }

    public int ImpedimentosAbiertos { get; set; }
    public int ImpedimentosCriticosOAltos { get; set; }
    public int ImpedimentosLlevarAReunion { get; set; }
    public int ReunionesProgramadas { get; set; }
    public int RetrospectivasRegistradas { get; set; }
    public int SesionesPokerAbiertas { get; set; }
}

public class BurndownPuntoDto
{
    public DateTime Fecha { get; set; }
    public string Etiqueta { get; set; } = string.Empty;
    public decimal IdealRestante { get; set; }
    public decimal? RealRestante { get; set; }
}

public class AvanceSemanalPuntoDto
{
    public int Semana { get; set; }
    public int TotalPuntos { get; set; }
    public decimal PuntosGanadosSemana { get; set; }
    public decimal AvanceAcumulado { get; set; }
}

public class VelocidadSprintDto
{
    public int IdSprint { get; set; }
    public string NombreSprint { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int CapacidadPuntos { get; set; }
    public int PuntosComprometidos { get; set; }
    public int PuntosCompletados { get; set; }
}

public class DashboardHistoriaAvanceDto
{
    public int IdSprintHistoria { get; set; }
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public string Prioridad { get; set; } = string.Empty;
    public int Estimacion { get; set; }
    public string Resultado { get; set; } = string.Empty;
    public int TotalTareas { get; set; }
    public int PuntosTotales { get; set; }
    public decimal AvancePonderado { get; set; }
    public decimal AvanceSimple { get; set; }
    public decimal HorasEstimadas { get; set; }
    public decimal HorasReales { get; set; }
}

public class AlertaTareaDashboardDto
{
    public int IdTarea { get; set; }
    public string HistoriaCodigo { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string? ResponsableNombre { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int PorcentajeAvance { get; set; }
    public DateTime UltimoMovimiento { get; set; }
    public int DiasSinMovimiento { get; set; }
    public bool Bloqueada { get; set; }
    public bool Atrasada { get; set; }
}

public class DashboardCargaDesarrolladorDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public int CapacidadPuntosSprint { get; set; }
    public int TareasAsignadas { get; set; }
    public int TareasEnProgreso { get; set; }
    public int TareasFinalizadas { get; set; }
    public int TareasBloqueadas { get; set; }
    public int PuntosEsfuerzoAsignados { get; set; }
    public decimal HorasEstimadas { get; set; }
    public decimal HorasReales { get; set; }
    public decimal AvancePonderado { get; set; }
}

public class DashboardCheckpointRecienteDto
{
    public int IdAvance { get; set; }
    public int IdTarea { get; set; }
    public string TareaTitulo { get; set; } = string.Empty;
    public string HistoriaCodigo { get; set; } = string.Empty;
    public string UsuarioNombre { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public int PorcentajeAnterior { get; set; }
    public int PorcentajeNuevo { get; set; }
    public decimal HorasTrabajadas { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = string.Empty;
    public string? Justificacion { get; set; }
    public int? IdImpedimento { get; set; }
    public string? ImpedimentoTitulo { get; set; }
}

public class DashboardReunionResumenDto
{
    public int IdReunion { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string? SprintNombre { get; set; }
    public DateTime Fecha { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? Notas { get; set; }
    public int TotalParticipantes { get; set; }
}
