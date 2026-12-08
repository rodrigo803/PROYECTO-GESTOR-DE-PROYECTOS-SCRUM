using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>HU-09 (Fase 4a): métodos de ScrumApiClient para consumir /api/impedimentos.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<List<ImpedimentoItem>>> ObtenerImpedimentosAsync(int idProyecto, string? estado = null, string? severidad = null)
    {
        var query = new List<string> { $"idProyecto={idProyecto}" };
        if (!string.IsNullOrWhiteSpace(estado)) query.Add($"estado={Uri.EscapeDataString(estado.Trim())}");
        if (!string.IsNullOrWhiteSpace(severidad)) query.Add($"severidad={Uri.EscapeDataString(severidad.Trim())}");

        return EnviarAsync<List<ImpedimentoItem>>(HttpMethod.Get, "api/impedimentos?" + string.Join("&", query));
    }

    public Task<ApiResult<ImpedimentoDetalleApiDto>> ObtenerImpedimentoDetalleAsync(int id) =>
        EnviarAsync<ImpedimentoDetalleApiDto>(HttpMethod.Get, $"api/impedimentos/{id}");

    /// <summary>Fase 7: impedimentos de una tarea propia, para "Mis Tareas" del Desarrollador.</summary>
    public Task<ApiResult<List<ImpedimentoItem>>> ObtenerImpedimentosPorTareaAsync(int idTarea) =>
        EnviarAsync<List<ImpedimentoItem>>(HttpMethod.Get, $"api/impedimentos/por-tarea/{idTarea}");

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
}
