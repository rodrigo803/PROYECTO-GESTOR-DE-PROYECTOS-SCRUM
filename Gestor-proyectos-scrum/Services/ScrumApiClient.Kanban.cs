using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>HU-08 (Jesús): tablero Kanban de tareas planificadas de historias de usuario.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<List<KanbanItemVista>>> ObtenerKanbanAsync(int idProyecto) =>
        EnviarAsync<List<KanbanItemVista>>(HttpMethod.Get, $"api/kanban/proyectos/{idProyecto}");

    public Task<ApiResult<ApiMessageDto>> CambiarEstadoKanbanAsync(int id, string estado, int idProyectoActivo) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/kanban/tareas/{id}/estado", new { Estado = estado, IdProyectoActivo = idProyectoActivo });

    public Task<ApiResult<ApiMessageDto>> AsignarKanbanAsync(int id, int? idResponsable, int idProyectoActivo) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/kanban/tareas/{id}/responsable", new { IdResponsable = idResponsable, IdProyectoActivo = idProyectoActivo });
}
