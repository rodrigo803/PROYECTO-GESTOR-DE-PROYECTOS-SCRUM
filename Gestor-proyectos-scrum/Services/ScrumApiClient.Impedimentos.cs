using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>HU-09 (Fase 4a, con ampliación en la Entrega final): métodos de ScrumApiClient
/// para consumir /api/impedimentos.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<ImpedimentosListadoViewModel>> ObtenerImpedimentosAsync(int idProyecto, string? estado = null, string? severidad = null, int? idResponsable = null)
    {
        var query = new List<string> { $"idProyecto={idProyecto}" };
        if (!string.IsNullOrWhiteSpace(estado)) query.Add($"estado={Uri.EscapeDataString(estado.Trim())}");
        if (!string.IsNullOrWhiteSpace(severidad)) query.Add($"severidad={Uri.EscapeDataString(severidad.Trim())}");
        if (idResponsable.HasValue && idResponsable > 0) query.Add($"idResponsable={idResponsable}");

        return EnviarAsync<ImpedimentosListadoViewModel>(HttpMethod.Get, "api/impedimentos?" + string.Join("&", query));
    }

    public Task<ApiResult<ImpedimentoDetalleApiDto>> ObtenerImpedimentoDetalleAsync(int id) =>
        EnviarAsync<ImpedimentoDetalleApiDto>(HttpMethod.Get, $"api/impedimentos/{id}");

    /// <summary>Fase 7: impedimentos de una tarea propia, para "Mis Tareas" del Desarrollador.</summary>
    public Task<ApiResult<List<ImpedimentoItem>>> ObtenerImpedimentosPorTareaAsync(int idTarea) =>
        EnviarAsync<List<ImpedimentoItem>>(HttpMethod.Get, $"api/impedimentos/por-tarea/{idTarea}");

    /// <summary>Entrega final: impedimentos donde el usuario actual es el responsable de atención
    /// (para la sección del Dashboard), en cualquier rol.</summary>
    public Task<ApiResult<List<ImpedimentoItem>>> ObtenerImpedimentosAsignadosAsync(int idProyecto) =>
        EnviarAsync<List<ImpedimentoItem>>(HttpMethod.Get, $"api/impedimentos/asignados-a-mi?idProyecto={idProyecto}");

    /// <summary>Entrega final: vista cliente del Desarrollador, lo que reportó y lo que tiene asignado.</summary>
    public Task<ApiResult<List<ImpedimentoItem>>> ObtenerMisImpedimentosAsync(int idProyecto) =>
        EnviarAsync<List<ImpedimentoItem>>(HttpMethod.Get, $"api/impedimentos/mios?idProyecto={idProyecto}");

    public Task<ApiResult<ApiMessageDto>> CrearImpedimentoAsync(object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, "api/impedimentos", payload);

    public Task<ApiResult<ApiMessageDto>> CambiarSeveridadImpedimentoAsync(int id, string severidad) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Patch, $"api/impedimentos/{id}/severidad", new { Severidad = severidad });

    public Task<ApiResult<ApiMessageDto>> AsignarResponsableImpedimentoAsync(int id, int idResponsable) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Patch, $"api/impedimentos/{id}/responsable", new { IdResponsable = idResponsable });

    public Task<ApiResult<ApiMessageDto>> MarcarLlevarAReunionImpedimentoAsync(int id, bool llevarAReunion) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Patch, $"api/impedimentos/{id}/llevar-a-reunion", new { LlevarAReunion = llevarAReunion });

    public Task<ApiResult<ApiMessageDto>> ResolverImpedimentoAsync(int id, object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/impedimentos/{id}/resolver", payload);

    public Task<ApiResult<ApiMessageDto>> ReabrirImpedimentoAsync(int id, string motivo) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/impedimentos/{id}/reabrir", new { Motivo = motivo });

    public Task<ApiResult<ApiMessageDto>> CancelarImpedimentoAsync(int id, string motivo) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/impedimentos/{id}/cancelar", new { Motivo = motivo });

    public Task<ApiResult<ApiMessageDto>> ComentarImpedimentoAsync(int id, string comentario, string? evidencia) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/impedimentos/{id}/comentarios", new { Comentario = comentario, Evidencia = evidencia });
}
