namespace Gestor_proyectos_scrum.Models;

/// <summary>HU-06: pantalla del Dashboard donde el usuario elige con qué proyecto va a trabajar.</summary>
public class SeleccionProyectoActivoViewModel
{
    public List<ProyectoClienteItem> Proyectos { get; set; } = new();
    public int? IdProyectoActivo { get; set; }
    public string? Error { get; set; }

    /// <summary>Fase 3: proyección de entrega del proyecto activo (solo PO/SM; null para Desarrollador).</summary>
    public ProyeccionEntregaViewModel? Proyeccion { get; set; }

    /// <summary>Fase 8: alertas del proyecto activo (del proyecto para PO/SM; solo propias para Desarrollador).</summary>
    public AlertasViewModel? Alertas { get; set; }

    /// <summary>Entrega final (HU-09 punto 3): impedimentos del proyecto activo donde el usuario
    /// actual es el responsable de atención, sea cual sea su rol.</summary>
    public List<ImpedimentoItem> ImpedimentosAsignados { get; set; } = new();

    /// <summary>HU-10: resumen consolidado de indicadores, series de gráficos y tablas del Dashboard.</summary>
    public DashboardResumenViewModel? Dashboard { get; set; }

    /// <summary>HU-10: Sprint elegido opcionalmente en el selector del Dashboard.</summary>
    public int? IdSprintSeleccionado { get; set; }

    public ProyectoClienteItem? ProyectoActivo =>
        IdProyectoActivo.HasValue ? Proyectos.FirstOrDefault(p => p.IdProyecto == IdProyectoActivo.Value) : null;
}

/// <summary>HU-06: resumen del proyecto y Sprint activo para la barra superior (_BarraProyectoActivo).</summary>
public class ProyectoActivoResumenViewModel
{
    public int IdProyecto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? SprintActivoNombre { get; set; }
    public string? SprintActivoObjetivo { get; set; }
}
