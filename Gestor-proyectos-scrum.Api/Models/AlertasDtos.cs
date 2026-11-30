namespace Gestor_proyectos_scrum.Api.Models;

// =========================================================================
// Fase 8: Alertas del Dashboard, calculadas al momento (sin tabla de
// notificaciones). PO y SM ven las del proyecto; el Desarrollador, solo las suyas.
// =========================================================================

public class AlertaTareaDto
{
    public int IdTarea { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public int IdSprint { get; set; }
    public string SprintNombre { get; set; } = string.Empty;
    public string? HistoriaCodigo { get; set; }
    public int? IdResponsable { get; set; }
    public string? ResponsableNombre { get; set; }
    public DateTime FechaEntregaEstimada { get; set; }

    /// <summary>Negativo = vencida hace X días; 0 o positivo = vence en X días.</summary>
    public int DiasDiferencia { get; set; }
}

public class AlertaImpedimentoDto
{
    public int IdImpedimento { get; set; }
    public int? IdTarea { get; set; }
    public string? TareaTitulo { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Severidad { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int DiasAbierto { get; set; }
    public bool SuperaAlerta { get; set; }
}

public class AlertaHistoriaDto
{
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public int IdSprint { get; set; }
    public int TareasAtrasadas { get; set; }
}

public class AlertasProyectoDto
{
    public int DiasAnticipacionVencimiento { get; set; }
    public int DiasImpedimentoSinResolver { get; set; }

    /// <summary>true si el proyecto (o el usuario, si es Desarrollador) no tiene ninguna tarea todavía.</summary>
    public bool SinTareas { get; set; }

    public List<AlertaTareaDto> Tareas { get; set; } = new();
    public List<AlertaImpedimentoDto> Impedimentos { get; set; } = new();
    public List<AlertaHistoriaDto> Historias { get; set; } = new();
}

public class ParametrosAlertaDto
{
    public int DiasAnticipacionVencimiento { get; set; }
    public int DiasImpedimentoSinResolver { get; set; }
}

public class EditarParametrosAlertaRequest
{
    public int DiasAnticipacionVencimiento { get; set; }
    public int DiasImpedimentoSinResolver { get; set; }
}
