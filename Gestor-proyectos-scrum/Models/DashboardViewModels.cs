namespace Gestor_proyectos_scrum.Models;

// =========================================================================
// HU-10: VIEWMODELS DEL DASHBOARD E INDICADORES
// =========================================================================

public class DashboardResumenViewModel
{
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

    public List<DashboardSprintOpcionViewModel> SprintsProyecto { get; set; } = new();
    public DashboardSprintActualViewModel? SprintActual { get; set; }
    public DashboardSaludProyectoViewModel SaludProyecto { get; set; } = new();

    public List<BurndownPuntoViewModel> Burndown { get; set; } = new();
    public List<AvanceSemanalPuntoViewModel> AvanceSemanal { get; set; } = new();
    public List<VelocidadSprintViewModel> VelocidadHistorica { get; set; } = new();

    public List<DashboardHistoriaAvanceViewModel> AvanceHistorias { get; set; } = new();
    public List<AlertaTareaDashboardViewModel> TareasEnRiesgo { get; set; } = new();
    public List<DashboardCargaDesarrolladorViewModel> CargaDesarrolladores { get; set; } = new();
    public List<DashboardCheckpointRecienteViewModel> UltimosCheckpoints { get; set; } = new();
    public List<DashboardReunionResumenViewModel> ProximasReuniones { get; set; } = new();

    public bool TieneSprints => SprintsProyecto.Count > 0;
    public bool TieneSprintActual => SprintActual is not null;
    public bool TieneBurndown => Burndown.Count > 0;
    public bool TieneAvanceSemanal => AvanceSemanal.Count > 0;
    public bool TieneVelocidadHistorica => VelocidadHistorica.Count > 0;
    public int TotalTareasConAlertaActiva => TareasEnRiesgo.Count(t => t.Bloqueada || t.Atrasada || t.DiasSinMovimiento >= 3);
    public int TareasBloqueadasCount => TareasEnRiesgo.Count(t => t.Bloqueada);
    public int TareasAtrasadasCount => TareasEnRiesgo.Count(t => t.Atrasada);

    // Diagnóstico ejecutivo automático (Semáforo SCRUM del Sprint)
    public string NivelSemaforoSprint
    {
        get
        {
            if (SprintActual is null) return "Neutro";
            if (SprintActual.Estado == "Cerrado")
            {
                return SprintActual.PorcentajeAvancePonderadoEntero >= 90 ? "Optimo" : "Atencion";
            }
            if (SprintActual.Estado == "Planificado") return "Planificado";

            if (TareasBloqueadasCount > 0 || TareasAtrasadasCount > 0 || SaludProyecto.ImpedimentosCriticosOAltos > 0)
            {
                return "Riesgo";
            }

            var brechaTiempo = SprintActual.PorcentajeDiasTranscurridos - SprintActual.PorcentajeAvancePonderadoEntero;
            if (brechaTiempo >= 25) return "Riesgo";
            if (brechaTiempo >= 12 || TotalTareasConAlertaActiva > 0) return "Atencion";
            return "Optimo";
        }
    }

    public string EtiquetaSemaforoSprint => NivelSemaforoSprint switch
    {
        "Optimo" => "Ritmo saludable",
        "Atencion" => "Requiere seguimiento",
        "Riesgo" => "En riesgo operativo",
        "Planificado" => "Iteración planificada",
        _ => "Sin iteración"
    };

    public string MensajeSemaforoSprint
    {
        get
        {
            if (SprintActual is null) return "Crea un Sprint para iniciar el monitoreo operativo.";
            if (SprintActual.Estado == "Cerrado")
            {
                return $"Iteración cerrada con {SprintActual.AvancePonderado:0.#}% de avance ponderado ({SprintActual.HistoriasTerminadas}/{SprintActual.TotalHistorias} historias terminadas).";
            }
            if (SprintActual.Estado == "Planificado")
            {
                return $"Listo para iniciar el {SprintActual.FechaInicio:dd/MM/yyyy} con {SprintActual.PuntosComprometidos} de {SprintActual.CapacidadPuntos} pts comprometidos.";
            }

            var motivos = new List<string>();
            if (TareasBloqueadasCount > 0) motivos.Add($"{TareasBloqueadasCount} tarea(s) bloqueada(s)");
            if (TareasAtrasadasCount > 0) motivos.Add($"{TareasAtrasadasCount} tarea(s) atrasada(s)");
            if (SaludProyecto.ImpedimentosCriticosOAltos > 0) motivos.Add($"{SaludProyecto.ImpedimentosCriticosOAltos} impedimento(s) crítico(s)/alto(s)");

            if (motivos.Count > 0)
            {
                return "Atención prioritaria: " + string.Join(", ", motivos) + ".";
            }

            var brecha = SprintActual.PorcentajeDiasTranscurridos - SprintActual.PorcentajeAvancePonderadoEntero;
            if (brecha >= 12)
            {
                return $"El tiempo transcurrido ({SprintActual.PorcentajeDiasTranscurridos}%) supera el avance ponderado ({SprintActual.AvancePonderado:0.#}%). Conviene revisar la Daily.";
            }

            return $"El avance ponderado ({SprintActual.AvancePonderado:0.#}%) evoluciona acorde al tiempo transcurrido ({SprintActual.PorcentajeDiasTranscurridos}%).";
        }
    }
}

public class DashboardSprintOpcionViewModel
{
    public int IdSprint { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
}

public class DashboardSprintActualViewModel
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

    // Propiedades calculadas seguras contra división por cero
    public int PorcentajeHistoriasTerminadas =>
        TotalHistorias <= 0 ? 0 : (int)Math.Clamp(Math.Round(HistoriasTerminadas * 100.0 / TotalHistorias), 0, 100);

    public int PorcentajePuntosCompletados =>
        PuntosComprometidos <= 0 ? 0 : (int)Math.Clamp(Math.Round(PuntosCompletados * 100.0 / PuntosComprometidos), 0, 100);

    public int PorcentajeCapacidadComprometida =>
        CapacidadPuntos <= 0 ? 0 : (int)Math.Clamp(Math.Round(PuntosComprometidos * 100.0 / CapacidadPuntos), 0, 100);

    public bool SobrepasaCapacidad => CapacidadPuntos > 0 && PuntosComprometidos > CapacidadPuntos;

    public int PorcentajeAvancePonderadoEntero => (int)Math.Clamp(Math.Round(AvancePonderado), 0, 100);
    public int PorcentajeAvanceSimpleEntero => (int)Math.Clamp(Math.Round(AvanceSimple), 0, 100);

    public int PorcentajeDiasTranscurridos =>
        DiasTotales <= 0 ? 0 : (int)Math.Clamp(Math.Round(DiasTranscurridos * 100.0 / DiasTotales), 0, 100);

    public decimal DesviacionHoras => HorasReales - HorasEstimadas;

    public int PorcentajeHorasConsumidas =>
        HorasEstimadas <= 0 ? 0 : (int)Math.Clamp(Math.Round(HorasReales * 100m / HorasEstimadas), 0, 100);
}

public class DashboardSaludProyectoViewModel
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

    public int PorcentajeHistoriasTerminadasProyecto =>
        TotalHistoriasBacklog <= 0 ? 0 : (int)Math.Clamp(Math.Round(HistoriasTerminadasProyecto * 100.0 / TotalHistoriasBacklog), 0, 100);

    public int PorcentajeCriteriosAprobados =>
        CriteriosTotales <= 0 ? 0 : (int)Math.Clamp(Math.Round(CriteriosAprobados * 100.0 / CriteriosTotales), 0, 100);
}

public class BurndownPuntoViewModel
{
    public DateTime Fecha { get; set; }
    public string Etiqueta { get; set; } = string.Empty;
    public decimal IdealRestante { get; set; }
    public decimal? RealRestante { get; set; }
}

public class AvanceSemanalPuntoViewModel
{
    public int Semana { get; set; }
    public int TotalPuntos { get; set; }
    public decimal PuntosGanadosSemana { get; set; }
    public decimal AvanceAcumulado { get; set; }
}

public class VelocidadSprintViewModel
{
    public int IdSprint { get; set; }
    public string NombreSprint { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int CapacidadPuntos { get; set; }
    public int PuntosComprometidos { get; set; }
    public int PuntosCompletados { get; set; }
}

public class DashboardHistoriaAvanceViewModel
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

    public int PorcentajeBarra => (int)Math.Clamp(Math.Round(AvancePonderado), 0, 100);
    public decimal DesviacionHoras => HorasReales - HorasEstimadas;
}

public class AlertaTareaDashboardViewModel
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

    public bool RequiereAtencion => Bloqueada || Atrasada || DiasSinMovimiento >= 3;
}

public class DashboardCargaDesarrolladorViewModel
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

    public string Iniciales
    {
        get
        {
            var partes = NombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length == 0) return "DV";
            if (partes.Length == 1) return char.ToUpperInvariant(partes[0][0]).ToString();
            return $"{char.ToUpperInvariant(partes[0][0])}{char.ToUpperInvariant(partes[^1][0])}";
        }
    }

    public int PorcentajeCargaCapacidad =>
        CapacidadPuntosSprint <= 0
            ? (PuntosEsfuerzoAsignados > 0 ? 100 : 0)
            : (int)Math.Clamp(Math.Round(PuntosEsfuerzoAsignados * 100.0 / CapacidadPuntosSprint), 0, 100);

    public bool Sobrecargado => CapacidadPuntosSprint > 0 && PuntosEsfuerzoAsignados > CapacidadPuntosSprint;

    public int PorcentajeAvanceEntero => (int)Math.Clamp(Math.Round(AvancePonderado), 0, 100);
}

public class DashboardCheckpointRecienteViewModel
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

    public int DiferenciaPorcentaje => PorcentajeNuevo - PorcentajeAnterior;
    public bool EsRetroceso => PorcentajeNuevo < PorcentajeAnterior;
    public bool EsCompletado => PorcentajeNuevo == 100;
}

public class DashboardReunionResumenViewModel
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

    public string HorarioTexto => $"{HoraInicio:hh\\:mm} - {HoraFin:hh\\:mm}";
}
