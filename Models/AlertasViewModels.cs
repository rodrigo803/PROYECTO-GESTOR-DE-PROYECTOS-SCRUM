namespace Gestor_proyectos_scrum.Models;

// =========================================================================
// Fase 8: Alertas del Dashboard del proyecto activo.
// =========================================================================

public class AlertaTareaItem
{
    public int IdTarea { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public int IdSprint { get; set; }
    public string SprintNombre { get; set; } = string.Empty;
    public string? HistoriaCodigo { get; set; }
    public int? IdResponsable { get; set; }
    public string? ResponsableNombre { get; set; }
    public DateTime FechaEntregaEstimada { get; set; }
    public int DiasDiferencia { get; set; }
    public bool Vencida => DiasDiferencia < 0;
}

public class AlertaImpedimentoItem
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

public class AlertaHistoriaItem
{
    public int IdHistoria { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Quiero { get; set; } = string.Empty;
    public int IdSprint { get; set; }
    public int TareasAtrasadas { get; set; }
}

public class AlertasViewModel
{
    public int DiasAnticipacionVencimiento { get; set; }
    public int DiasImpedimentoSinResolver { get; set; }
    public bool SinTareas { get; set; }

    public List<AlertaTareaItem> Tareas { get; set; } = new();
    public List<AlertaImpedimentoItem> Impedimentos { get; set; } = new();
    public List<AlertaHistoriaItem> Historias { get; set; } = new();

    public int TotalAlertas => Tareas.Count + Impedimentos.Count + Historias.Count;
}

public class EditarParametrosAlertaViewModel
{
    public int IdProyecto { get; set; }
    public int DiasAnticipacionVencimiento { get; set; } = 2;
    public int DiasImpedimentoSinResolver { get; set; } = 3;
}
