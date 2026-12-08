using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

public partial class ScrumApiClient
{
    // =========================================================================
    // HU-04: ENDPOINTS DE PRODUCT BACKLOG
    // =========================================================================

    public Task<ApiResult<List<ResponsableKanbanVista>>> ObtenerResponsablesBacklogAsync(int idProyecto) =>
        EnviarAsync<List<ResponsableKanbanVista>>(HttpMethod.Get, $"api/backlog/proyectos/{idProyecto}/responsables");

    public Task<ApiResult<List<KanbanItemVista>>> ObtenerKanbanAsync(int idProyecto) =>
        EnviarAsync<List<KanbanItemVista>>(HttpMethod.Get, $"api/kanban/proyectos/{idProyecto}");

    public Task<ApiResult<ApiMessageDto>> CambiarEstadoKanbanAsync(int id, string estado, int idProyectoActivo) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/kanban/tareas/{id}/estado", new { Estado = estado, IdProyectoActivo = idProyectoActivo });

    public Task<ApiResult<ApiMessageDto>> AsignarKanbanAsync(int id, int? idResponsable, int idProyectoActivo) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/kanban/tareas/{id}/responsable", new { IdResponsable = idResponsable, IdProyectoActivo = idProyectoActivo });

    public Task<ApiResult<List<HistoriaDto>>> ObtenerHistoriasBacklogAsync(int idProyecto) =>
        EnviarAsync<List<HistoriaDto>>(HttpMethod.Get, $"api/backlog/proyectos/{idProyecto}/historias");

    public Task<ApiResult<ApiMessageDto>> CrearHistoriaAsync(object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, "api/backlog/historias", payload);

    public Task<ApiResult<ApiMessageDto>> ActualizarHistoriaAsync(int idHistoria, object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Put, $"api/backlog/historias/{idHistoria}", payload);

    public Task<ApiResult<ApiMessageDto>> EliminarHistoriaAsync(int idHistoria) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Delete, $"api/backlog/historias/{idHistoria}");
}
