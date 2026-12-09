using System.ComponentModel.DataAnnotations;

namespace Gestor_proyectos_scrum.Models;

// =========================================================================
// HU-09 (Fase 4a): IMPEDIMENTOS
// =========================================================================

public class ImpedimentoItem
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
    public int DiasAbierto { get; set; }
    public bool SuperaAlerta { get; set; }

    public string VinculoEtiqueta => TareaTitulo is not null
        ? $"Tarea: {TareaTitulo}"
        : (HistoriaCodigo is not null ? $"Historia: {HistoriaCodigo}" : "—");
}

public class SeguimientoImpedimentoItem
{
    public int IdSeguimiento { get; set; }
    public int IdImpedimento { get; set; }
    public int IdUsuario { get; set; }
    public string UsuarioNombre { get; set; } = string.Empty;
    public string Comentario { get; set; } = string.Empty;

    /// <summary>Entrega final: evidencia opcional del comentario (texto o enlace).</summary>
    public string? Evidencia { get; set; }
    public string? EstadoNuevo { get; set; }
    public DateTime Fecha { get; set; }
}

public class ImpedimentoDetalleApiDto
{
    public ImpedimentoItem Impedimento { get; set; } = new();
    public List<SeguimientoImpedimentoItem> Seguimiento { get; set; } = new();
}

/// <summary>Entrega final: indicadores que se muestran arriba del listado de Impedimentos.</summary>
public class ImpedimentosIndicadoresItem
{
    public int Abiertos { get; set; }
    public int EnAtencion { get; set; }
    public int Resueltos { get; set; }
    public int Cancelados { get; set; }
    public double? DiasPromedioResolucion { get; set; }
}

public class ImpedimentosListadoViewModel
{
    public List<ImpedimentoItem> Impedimentos { get; set; } = new();
    public ImpedimentosIndicadoresItem Indicadores { get; set; } = new();
}

public class ImpedimentosIndexViewModel
{
    public List<ImpedimentoItem> Impedimentos { get; set; } = new();
    public ImpedimentosIndicadoresItem Indicadores { get; set; } = new();
    public List<ProyectoMiembroItem> MiembrosProyecto { get; set; } = new();
    public string? EstadoFiltro { get; set; }
    public string? SeveridadFiltro { get; set; }
    public int? ResponsableFiltro { get; set; }
    public PerfilActivoViewModel PerfilActual { get; set; } = new();
}

public class ImpedimentoDetailsViewModel
{
    public ImpedimentoItem Impedimento { get; set; } = new();
    public List<SeguimientoImpedimentoItem> Seguimiento { get; set; } = new();
    public List<ProyectoMiembroItem> MiembrosProyecto { get; set; } = new();
    public PerfilActivoViewModel PerfilActual { get; set; } = new();

    /// <summary>Entrega final: solo quien reportó, su responsable de atención o el Scrum Master.</summary>
    public bool PuedeComentar { get; set; }

    /// <summary>"admin" (pantalla de gestión) o "cliente" (vista cliente); define a dónde redirige el comentario.</summary>
    public string Origen { get; set; } = "admin";
}

/// <summary>Entrega final: vista cliente del Desarrollador en "Mis Impedimentos".</summary>
public class ImpedimentosClienteViewModel
{
    public List<ImpedimentoItem> Reportados { get; set; } = new();
    public List<ImpedimentoItem> Asignados { get; set; } = new();
    public PerfilActivoViewModel PerfilActual { get; set; } = new();
}

/// <summary>Opción elegible en el formulario de Crear: una historia comprometida del Sprint
/// activo (ValorOpcion = "H-{IdHistoria}") o una tarea de esa misma historia (ValorOpcion = "T-{IdTarea}").</summary>
public class VinculoImpedimentoOpcion
{
    public string ValorOpcion { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;
}

public class CrearImpedimentoViewModel
{
    public int IdProyecto { get; set; }
    public string? SprintActivoNombre { get; set; }

    [Required(ErrorMessage = "Debe indicar a qué tarea o historia afecta el impedimento.")]
    [Display(Name = "Afecta a")]
    public string VinculoSeleccionado { get; set; } = string.Empty;

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(150, ErrorMessage = "El título no debe superar los 150 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(500, ErrorMessage = "La descripción no debe superar los 500 caracteres.")]
    public string Descripcion { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe indicar la severidad.")]
    [Display(Name = "Severidad")]
    public string Severidad { get; set; } = "Media";

    public List<VinculoImpedimentoOpcion> VinculosDisponibles { get; set; } = new();
}

public class CambiarSeveridadImpedimentoViewModel
{
    public int IdImpedimento { get; set; }

    [Required(ErrorMessage = "Debe indicar la nueva severidad.")]
    public string Severidad { get; set; } = string.Empty;
}

public class AsignarResponsableImpedimentoViewModel
{
    public int IdImpedimento { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un responsable.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un responsable.")]
    public int IdResponsable { get; set; }
}

public class ResolverImpedimentoViewModel
{
    public int IdImpedimento { get; set; }

    [Required(ErrorMessage = "La causa raíz es obligatoria.")]
    [StringLength(300, ErrorMessage = "La causa raíz no debe superar los 300 caracteres.")]
    [Display(Name = "Causa raíz")]
    public string CausaRaiz { get; set; } = string.Empty;

    [Required(ErrorMessage = "La solución es obligatoria.")]
    [StringLength(500, ErrorMessage = "La solución no debe superar los 500 caracteres.")]
    public string Solucion { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "El comentario no debe superar los 500 caracteres.")]
    public string? Comentario { get; set; }
}

public class ReabrirImpedimentoViewModel
{
    public int IdImpedimento { get; set; }

    [Required(ErrorMessage = "Debe indicar el motivo para reabrir el impedimento.")]
    [StringLength(500, ErrorMessage = "El motivo no debe superar los 500 caracteres.")]
    public string Motivo { get; set; } = string.Empty;
}

public class CancelarImpedimentoViewModel
{
    public int IdImpedimento { get; set; }

    [Required(ErrorMessage = "Debe indicar el motivo para cancelar el impedimento.")]
    [StringLength(500, ErrorMessage = "El motivo no debe superar los 500 caracteres.")]
    public string Motivo { get; set; } = string.Empty;
}

public class ComentarImpedimentoViewModel
{
    public int IdImpedimento { get; set; }

    [Required(ErrorMessage = "El comentario es obligatorio.")]
    [StringLength(500, ErrorMessage = "El comentario no debe superar los 500 caracteres.")]
    public string Comentario { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "La evidencia no debe superar los 300 caracteres.")]
    [Display(Name = "Evidencia (texto o enlace, opcional)")]
    public string? Evidencia { get; set; }

    /// <summary>"admin" o "cliente"; a dónde redirigir después de comentar.</summary>
    public string Origen { get; set; } = "admin";
}
