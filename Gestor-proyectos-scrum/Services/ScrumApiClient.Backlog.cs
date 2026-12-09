using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

public partial class ScrumApiClient
{
    // =========================================================================
    // HU-04: ENDPOINTS DE PRODUCT BACKLOG
    // =========================================================================

    public Task<ApiResult<List<HistoriaDto>>> ObtenerHistoriasBacklogAsync(int idProyecto) =>
        EnviarAsync<List<HistoriaDto>>(HttpMethod.Get, $"api/backlog/proyectos/{idProyecto}/historias");

    /// <summary>HU-08 (Jesús): miembros activos del proyecto, para asignar responsable a una tarea.</summary>
    public Task<ApiResult<List<ResponsableKanbanVista>>> ObtenerResponsablesBacklogAsync(int idProyecto) =>
        EnviarAsync<List<ResponsableKanbanVista>>(HttpMethod.Get, $"api/backlog/proyectos/{idProyecto}/responsables");

    public Task<ApiResult<ApiMessageDto>> CrearHistoriaAsync(object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, "api/backlog/historias", payload);

    public Task<ApiResult<ApiMessageDto>> ActualizarHistoriaAsync(int idHistoria, object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Put, $"api/backlog/historias/{idHistoria}", payload);

    public Task<ApiResult<ApiMessageDto>> EliminarHistoriaAsync(int idHistoria) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Delete, $"api/backlog/historias/{idHistoria}");

    /// <summary>Entrega final: ajuste rápido de prioridad desde la agenda de Refinamiento.</summary>
    public Task<ApiResult<ApiMessageDto>> AjustarPrioridadHistoriaAsync(int idHistoria, string prioridad) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Put, $"api/backlog/historias/{idHistoria}/prioridad", new { Prioridad = prioridad });
}
